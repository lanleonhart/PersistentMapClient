using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using PersistentMapAPI.Domain;

namespace PersistentMapClient
{
    /// <summary>
    /// War mission results waiting for the server. A result is written here before it is sent and removed only when
    /// the server gives a final answer, so a crash, a timeout or an evening of server downtime loses nothing.
    /// Every result carries a MissionId the server applies at most once, which is what makes re-sending safe.
    /// </summary>
    public static class MissionOutbox
    {
        const int MaxPerFlush = 5; // sending blocks the game's main thread, so catch up a few at a time

        public class Entry
        {
            public MissionResultDTO Mission;
            public string CompanyName;
            public DateTime QueuedUtc;
            public int Attempts;
        }

        static string folder;

        /// <summary>Made once: Count is read with every map download and every result, and it created three folders each time.</summary>
        static string Folder
        {
            get
            {
                if (folder != null) return folder;
                DirectoryInfo battletech = Directory.GetParent(PersistentMapClient.ModDirectory).Parent;
                return folder = battletech.CreateSubdirectory("ModSaves").CreateSubdirectory("PersistentMapClient").CreateSubdirectory("Outbox").FullName;
            }
        }

        static string PathFor(string missionId) { return Path.Combine(Folder, missionId + ".json"); }

        public static int Count
        {
            get { try { return Directory.GetFiles(Folder, "*.json").Length; } catch (Exception) { return 0; } }
        }

        /// <summary>Saves the result before anything is sent. Gives it a MissionId if it has none.</summary>
        public static Entry Add(MissionResultDTO mission, string companyName)
        {
            if (string.IsNullOrEmpty(mission.MissionId))
                mission.MissionId = Guid.NewGuid().ToString();
            // Stamped once, here, so a result waiting in the outbox keeps the verdict of the session it was flown in
            InstallCheck.Stamp(mission);
            var entry = new Entry { Mission = mission, CompanyName = companyName, QueuedUtc = DateTime.UtcNow };
            Write(entry);
            return entry;
        }

        public static void Remove(string missionId)
        {
            try { File.Delete(PathFor(missionId)); }
            catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
        }

        static void Write(Entry entry)
        {
            // temp + move, so a crash mid-write cannot leave half a result
            string path = PathFor(entry.Mission.MissionId), temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(entry));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        static List<Entry> Waiting()
        {
            var entries = new List<Entry>();
            foreach (string file in Directory.GetFiles(Folder, "*.json"))
            {
                try
                {
                    var entry = JsonConvert.DeserializeObject<Entry>(File.ReadAllText(file));
                    if (entry?.Mission?.MissionId != null) entries.Add(entry);
                }
                catch (Exception e)
                {
                    PersistentMapClient.Logger.Log($"Outbox: could not read {Path.GetFileName(file)}: {e.Message}");
                }
            }
            return entries.OrderBy(e => e.QueuedUtc).ToList();
        }

        /// <summary>
        /// Sends what is waiting, oldest first, except <paramref name="skipMissionId"/>. Stops at the first result the
        /// server could not take, so results always reach the war in the order they were fought. Returns the receipts
        /// of the results that were delivered.
        /// </summary>
        public static List<MissionReceipt> Flush(string skipMissionId = null)
        {
            var delivered = new List<MissionReceipt>();
            try
            {
                foreach (Entry entry in Waiting().Where(e => e.Mission.MissionId != skipMissionId).Take(MaxPerFlush))
                {
                    MissionReceipt receipt = Web.SendMissionResult(entry.Mission, entry.CompanyName);
                    if (receipt == null || (!receipt.Accepted && receipt.Retry))
                    {
                        entry.Attempts++;
                        Write(entry);
                        break;
                    }

                    // Accepted, or refused for good: either way the server has given its final answer
                    Remove(entry.Mission.MissionId);
                    if (receipt.Accepted) delivered.Add(receipt);
                    else PersistentMapClient.Logger.Log($"Outbox: the server refused {entry.Mission.MissionId}: {receipt.Reason}");
                }
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
            return delivered;
        }
    }
}

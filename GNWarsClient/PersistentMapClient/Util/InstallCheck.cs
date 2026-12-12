using System;
using System.IO;
using Newtonsoft.Json;

namespace PersistentMapClient
{
    /// <summary>
    /// What the launcher found when it checked this install, read from Mods\.gnwars\verdict.json and sent with each
    /// mission. The server uses it to decide whether a result may move planetary control: a game started some other
    /// way has no verdict, and counts the same as one whose files do not match.
    ///
    /// Read once: the file does not change while the game is running, and this must never touch the disk mid-mission.
    /// </summary>
    public static class InstallCheck
    {
        static bool _read;
        static string _verdict = "";
        static string _packVersion = "";
        static DateTime _checkedUtc;
        static DateTime _startedUtc;

        class VerdictFile
        {
            public string packVersion = "";
            public string checkedUtc = "";
            public bool clean;
        }

        /// <summary>
        /// How long after the launcher's check the game may start and still count. Must match
        /// WarRules.VerdictWindow on the server, which is what actually decides; this copy only exists so the
        /// player can be told at the start of a session instead of working it out from a map that never moves.
        /// </summary>
        static readonly TimeSpan VerdictWindow = TimeSpan.FromMinutes(20);

        /// <summary>
        /// Why nothing flown this session will move planetary control, in words for the player, or null when it
        /// will. The server decides for real and may refuse for reasons only it knows; these are the three the
        /// client can see for itself, and they cover every ordinary case.
        /// </summary>
        public static string WhyThisSessionWillNotCount()
        {
            string why = Reason();
            if (why == null) return null;
            // an install the server lists in InstallCheckExempt counts anyway: don't warn (owner, 2026-12-11)
            if (Web.InstallCheckWaived())
            {
                if (!_waivedLogged) { _waivedLogged = true; PersistentMapClient.Logger.Log($"Install check waived by the server; not warning. ({why})"); }
                return null;
            }
            return why;
        }

        static bool _waivedLogged;

        static string Reason()
        {
            Read();

            if (string.IsNullOrEmpty(_verdict))
                return "This game was not started through the GN Wars launcher, so its files were never checked.";

            if (!string.Equals(_verdict, "clean", StringComparison.OrdinalIgnoreCase))
                return "The launcher found files on this install that do not match the mod pack.";

            if (_checkedUtc == default(DateTime) || _startedUtc == default(DateTime))
                return "This session has no record of when the install was last checked.";

            TimeSpan beforeStart = _startedUtc - _checkedUtc;
            if (beforeStart < TimeSpan.FromMinutes(-2) || beforeStart > VerdictWindow)
                return "The install was checked well before this game started, which usually means the game was "
                     + "restarted without the launcher.";

            return null;
        }

        public static void Stamp(PersistentMapAPI.Domain.MissionResultDTO mission)
        {
            Read();
            mission.InstallVerdict = _verdict;
            mission.InstallPackVersion = _packVersion;
            mission.InstallCheckedUtc = _checkedUtc;
            mission.GameStartedUtc = _startedUtc;
        }

        static void Read()
        {
            if (_read) return;
            _read = true;

            try
            {
                _startedUtc = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime();
            }
            catch (Exception)
            {
                _startedUtc = DateTime.UtcNow;
            }

            try
            {
                // ModDirectory is <game>\Mods\PersistentMapClient
                DirectoryInfo mods = Directory.GetParent(PersistentMapClient.ModDirectory);
                string path = Path.Combine(mods.FullName, ".gnwars" + Path.DirectorySeparatorChar + "verdict.json");
                if (!File.Exists(path))
                {
                    PersistentMapClient.Logger.Log("No install check found: this game was not started through the launcher.");
                    return;
                }

                VerdictFile verdict = JsonConvert.DeserializeObject<VerdictFile>(File.ReadAllText(path));
                if (verdict == null) return;

                _verdict = verdict.clean ? "clean" : "modified";
                _packVersion = verdict.packVersion ?? "";
                DateTime when;
                if (DateTime.TryParse(verdict.checkedUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out when))
                    _checkedUtc = when.ToUniversalTime();

                PersistentMapClient.Logger.Log($"Install check: {_verdict}, pack {_packVersion}, checked {_checkedUtc:u}, game started {_startedUtc:u}");
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
        }
    }
}

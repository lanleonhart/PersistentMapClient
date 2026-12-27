using BattleTech;
using BattleTech.Data;
using BattleTech.Framework;
using Harmony;
using HBS.Collections;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using PersistentMapAPI;
using JetBrains.Annotations;

namespace PersistentMapClient
{

      public static class Holder
    {
        public static List<string> HPGStations { get; set; } = new List<string>();
        public static List<string> RegionalCapitals { get; set; } = new List<string>();
        public static List<string> MinorCapirals { get; set; } = new List<string>();
    }

    public class SaveFields
    {

    }

    public class Helper
    {
        public const string GeneratedSettingsFile = "generatedSettings.json";

        public static Settings LoadSettings()
        {
            string _settingsPath = $"{PersistentMapClient.ModDirectory}/settings.json";
            try
            {
                if (File.Exists(_settingsPath))
                {
                    // Load the settings file
                    Settings settings = null;
                    using (StreamReader r = new StreamReader(_settingsPath))
                    {
                        string json = r.ReadToEnd();
                        settings = JsonConvert.DeserializeObject<Settings>(json);
                    }
                    return settings;
                }

                if (PersistentMapClient.Logger != null)
                    PersistentMapClient.Logger.Log($"No settings.json found, using defaults...");


                return new Settings();
            }
            catch (Exception ex)
            {
                if (PersistentMapClient.Logger != null)
                    PersistentMapClient.Logger.LogError(ex);

                return new Settings();
            }
        }

        public static double GetDistanceInLY(float x1, float y1, float x2, float y2)
        {
            return Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2));
        }

        public static FactionValue getfaction(string faction)
        {
            return FactionEnumeration.GetFactionByName(faction);
        }

        public static bool MeetsNewReqs(BattleTech.StarSystem instance, TagSet reqTags, TagSet exTags, TagSet curTags)
        {
            try
            {
                if (!curTags.ContainsAny(exTags, false))
                {
                    //Check exclution for time and rep
                    foreach (string item in exTags)
                    {
                        if (item.StartsWith("time"))
                        {
                            string[] times = item.Split('_');
                            if ((instance.Sim.DaysPassed >= int.Parse(times[1])))
                            {
                                return false;
                            }
                        }
                        else if (item.StartsWith("rep"))
                        {
                            string[] reps = item.Split('_');
                            int test = instance.Sim.GetRawReputation(Helper.getfaction(reps[1]));
                            if ((test >= int.Parse(reps[2])))
                            {
                                return false;
                            }
                        }
                    }

                    //Check requirements for time and rep
                    foreach (string item in reqTags)
                    {
                        if (!curTags.Contains(item))
                        {
                            if (item.StartsWith("time"))
                            {
                                string[] times = item.Split('_');
                                if (!(instance.Sim.DaysPassed >= int.Parse(times[1])))
                                {
                                    return false;
                                }
                            }
                            else if (item.StartsWith("rep"))
                            {
                                string[] reps = item.Split('_');
                                int test = instance.Sim.GetRawReputation(Helper.getfaction(reps[1]));
                                if (!(test >= int.Parse(reps[2])))
                                {
                                    return false;
                                }
                            }
                            else
                            {
                                return false;
                            }
                        }
                    }
                    return true;
                }
                return false;
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
                return false;
            }
        }

        // Why this result counted as unregistered. For a career nobody has registered, the Career ID goes to the
        // clipboard so the player can paste it straight into /register.
        static string UnregisteredNotice(PersistentMapAPI.Domain.MissionReceipt receipt)
        {
            if (!string.IsNullOrEmpty(receipt.RegistrationNote))
                return receipt.RegistrationNote;

            string careerId = PersistentMapClient.companyStats != null && PersistentMapClient.companyStats.ContainsStatistic(PersistentMapClient.CAREER_ID_STAT)
                ? PersistentMapClient.companyStats.GetValue<string>(PersistentMapClient.CAREER_ID_STAT) : "";
            if (string.IsNullOrEmpty(careerId))
                return "This career is not registered, so its influence is capped. Register it in Discord to count in full.";
            return "This career is not registered, so its influence is capped. Its Career ID is " + careerId
                + (CopyToClipboard(careerId) ? " and has been copied to your clipboard: paste it into /register in Discord." : ". Give it to /register in Discord.");
        }

        // GUIUtility lives in a Unity module this mod does not reference, so it is reached by name
        static bool CopyToClipboard(string text)
        {
            try
            {
                Type utility = Type.GetType("UnityEngine.GUIUtility, UnityEngine.IMGUIModule") ?? Type.GetType("UnityEngine.GUIUtility, UnityEngine");
                var buffer = utility?.GetProperty("systemCopyBuffer", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                if (buffer == null) return false;
                buffer.SetValue(null, text, null);
                return true;
            }
            catch { return false; }
        }

        // What the player's mission did to the war, from the server's receipt
        public static string DescribeReceipt(PersistentMapAPI.Domain.MissionReceipt receipt)
        {
            var lines = new List<string>();
            if (!receipt.Verified)
            {
                lines.Add("This install does not match the mod pack, so the mission did not move the war map.");
                if (!string.IsNullOrEmpty(receipt.NonWarReason))
                    lines.Add(receipt.NonWarReason);
                lines.Add("Start the game through the GNWars launcher and use Repair install to put the original files back.");
                if (receipt.Currency > 0)
                    lines.Add($"War account: +{receipt.Currency:N0}.");
                return string.Join("\n\n", lines);
            }
            if (receipt.Notes != null)
                lines.AddRange(receipt.Notes.Where(n => !string.IsNullOrEmpty(n)));
            if (!receipt.WarMission)
            {
                if (receipt.Notes == null || receipt.Notes.Count == 0)
                    lines.Add("Contract work, not a war mission: the map did not move.");
                if (!string.IsNullOrEmpty(receipt.NonWarReason))
                    lines.Add(receipt.NonWarReason);
                if (receipt.Currency > 0)
                    lines.Add($"War account: +{receipt.Currency:N0}, at the reduced rate for work outside the war. This is your GNWars balance in Discord (/balance), not your company funds.");
                if (!receipt.Registered)
                    lines.Add(UnregisteredNotice(receipt));
                if (receipt.Duplicate)
                    lines.Add("(The server already had this result; it was not counted twice.)");
                lines.AddRange(receipt.RankNews ?? new List<string>());
                return string.Join("\n\n", lines);
            }
            if (receipt.Flipped)
                lines.Add($"PLANET CAPTURED: {receipt.System} passes from {receipt.OldOwner} to {receipt.NewOwner}.");
            if (receipt.FortificationLost > 0)
                lines.Add($"You tore down {receipt.FortificationLost} points of {receipt.Target} fortification.");
            if (receipt.PointsTraded > 0)
                lines.Add($"{receipt.Employer} control: {receipt.EmployerBefore} -> {receipt.EmployerAfter} (+{receipt.PointsTraded}).  {receipt.Target}: {receipt.TargetBefore} -> {receipt.TargetAfter}.");
            else if (receipt.FortificationLost == 0)
                lines.Add(receipt.Gain > 0 ? "The front did not move this time." : "A defeat moves nothing on the map.");
            if (receipt.Control != null && receipt.Control.Count > 0)
                lines.Add("Control now: " + string.Join(", ", receipt.Control.Select(c => $"{c.faction} {c.percentage}")) + ".");
            if (receipt.Currency > 0)
                lines.Add($"War account: +{receipt.Currency:N0}. This is your GNWars balance in Discord (/balance), not your company funds.");
            if (!receipt.Registered)
                lines.Add(UnregisteredNotice(receipt));
            if (receipt.Duplicate)
                lines.Add("(The server already had this result; it was not counted twice.)");
            lines.AddRange(receipt.RankNews ?? new List<string>());
            return string.Join("\n\n", lines);
        }

        public static void SaveMissionResult(string modDirectoryPath, PersistentMapAPI.Domain.MissionResultDTO mission, bool isWarMisison)
        {
            DirectoryInfo modsDir = Directory.GetParent(modDirectoryPath);
            DirectoryInfo battletechDir = modsDir.Parent;

            // We want to write to Battletech/ModSaves/PersistentMapClient directory
            DirectoryInfo modSavesDir = battletechDir.CreateSubdirectory("ModSaves");
            DirectoryInfo clientDir = modSavesDir.CreateSubdirectory("PersistentMapClient");
            DirectoryInfo missionResults = clientDir.CreateSubdirectory("Missions");

            string filename = Path.Combine(missionResults.FullName,
                string.Format("{0}-{1}.json",
                (isWarMisison ? "War" : "NonWar"),
                DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss")));

            PersistentMapClient.Logger.Log(filename);

            string json = JsonConvert.SerializeObject(mission);
            try { File.WriteAllText(filename, json); }
            catch (System.Exception ex) { PersistentMapClient.Logger.LogError(ex); }
        }

        // Read the clientID (a GUID) from a place that should persist across installs.
        public static void FetchClientID(string modDirectoryPath)
        {
            // Starting path should be battletech\mods\PersistMapClient
            string[] directories = modDirectoryPath.Split(Path.DirectorySeparatorChar);
            DirectoryInfo modsDir = Directory.GetParent(modDirectoryPath);
            DirectoryInfo battletechDir = modsDir.Parent;

            // We want to write to Battletech/ModSaves/PersistentMapClient directory
            DirectoryInfo modSavesDir = battletechDir.CreateSubdirectory("ModSaves");
            DirectoryInfo clientDir = modSavesDir.CreateSubdirectory("PersistentMapClient");

            // Finally see if the file exists
            FileInfo GeneratedSettingsFile = new FileInfo(Path.Combine(clientDir.FullName, Helper.GeneratedSettingsFile));
            if (GeneratedSettingsFile.Exists)
            {
                // Attempt to read the file                
                try
                {
                    GeneratedSettings generatedSettings = null;
                    using (StreamReader r = new StreamReader(GeneratedSettingsFile.FullName))
                    {
                        string json = r.ReadToEnd();
                        generatedSettings = JsonConvert.DeserializeObject<GeneratedSettings>(json);
                    }
                    Fields.settings.ClientID = generatedSettings.ClientID;
                    PersistentMapClient.Logger.Log($"Fetched clientID:({Short(Fields.settings.ClientID)}…).");
                }
                catch (Exception e)
                {
                    PersistentMapClient.Logger.Log($"Failed to read clientID from {GeneratedSettingsFile}, will overwrite!");
                    PersistentMapClient.Logger.LogError(e);
                }
            }
            else
            {
                PersistentMapClient.Logger.Log($"GeneratedSettings file at path:{GeneratedSettingsFile.FullName} does not exist, will be created.");
            }

            // If the clientID hasn't been written at this point, something went wrong. Generate a new one.
            if (Fields.settings.ClientID == null || Fields.settings.ClientID.Equals(""))
            {
                Guid clientID = Guid.NewGuid();
                try
                {
                    GeneratedSettings newSettings = new GeneratedSettings
                    {
                        ClientID = clientID.ToString()
                    };
                    using (StreamWriter writer = new StreamWriter(GeneratedSettingsFile.FullName, false))
                    {
                        string json = JsonConvert.SerializeObject(newSettings);
                        writer.Write(json);
                    }
                    Fields.settings.ClientID = clientID.ToString();
                    PersistentMapClient.Logger.Log($"Wrote new clientID ({Short(Fields.settings.ClientID)}…) to generatedSettings at:{GeneratedSettingsFile.FullName}.");
                }
                catch (Exception e)
                {
                    PersistentMapClient.Logger.Log("FATAL ERROR: Failed to write clientID, cannot continue!");
                    PersistentMapClient.Logger.LogError(e);
                    // TODO: Figure out a failure strategy...
                }
            }
        }

        static readonly System.Reflection.FieldInfo alliedFactionsField = AccessTools.Field(typeof(SimGameState), "AlliedFactions");

        /// <summary>The factions the company is allied with right now, by name. Empty when there are none.</summary>
        public static List<string> AlliedFactionNames(SimGameState sim)
        {
            var allies = sim == null ? null : alliedFactionsField?.GetValue(sim) as List<string>;
            return allies == null ? new List<string>() : new List<string>(allies);
        }

        /// <summary>The first 8 characters of an id: enough to tell two apart in a log, never the id itself (finding C-F20).</summary>
        public static string Short(string id) { return id == null || id.Length <= 8 ? id : id.Substring(0, 8); }

        static readonly Dictionary<string, System.Reflection.MethodInfo> simMethods = new Dictionary<string, System.Reflection.MethodInfo>();

        /// <summary>A private SimGameState method by name, looked up once (contract generation asked for each one per contract).</summary>
        public static System.Reflection.MethodInfo SimMethod(string name)
        {
            System.Reflection.MethodInfo m;
            if (!simMethods.TryGetValue(name, out m)) simMethods[name] = m = AccessTools.Method(typeof(SimGameState), name);
            return m;
        }

        public static string GetFactionTag(FactionValue faction)
        {
            try
            {
                // The star system data tags Restoration worlds planet_faction_restoration (finding C-F15).
                return "planet_faction_" + (faction.Name == "AuriganRestoration" ? "restoration" : faction.Name.ToLower());
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
                return null;
            }
        }

        public static bool IsBorder(StarSystem system, SimGameState Sim)
        {
            try
            {
                bool result = false;
                if (Sim.Starmap != null)
                {
                    if (system.OwnerValue != FactionEnumeration.GetNoFactionValue())
                    {
                        foreach (StarSystem neigbourSystem in Sim.Starmap.GetAvailableNeighborSystem(system))
                        {
                            if (system.OwnerValue != neigbourSystem.OwnerValue && neigbourSystem.OwnerValue != FactionEnumeration.GetNoFactionValue())
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
                if (!result && capitalsBySystemName.Contains(system.Name))
                {
                    result = true;
                }
                return result;
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return false;
            }
        }

        public static bool IsWarBorder(StarSystem system, SimGameState Sim)
        {
            try
            {
                bool result = false;
                if (Sim.Starmap != null)
                {
                    if (system.OwnerValue.Name != FactionEnumeration.GetNoFactionValue().Name)
                    {
                        foreach (StarSystem neigbourSystem in Sim.Starmap.GetAvailableNeighborSystem(system))
                        {
                            if (system.OwnerDef.Enemies.Contains(neigbourSystem.OwnerValue.Name) && neigbourSystem.OwnerValue.Name != FactionEnumeration.GetNoFactionValue().Name)
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return false;
            }
        }

        public static bool IsRandomTravelBorder(StarSystem system, SimGameState Sim)
        {
            try
            {
                bool result = false;
                if (Sim.Starmap != null)
                {
                    foreach (StarSystem neigbourSystem in Sim.Starmap.GetAvailableNeighborSystem(system))
                    {
                        if (system.OwnerDef.ID != neigbourSystem.OwnerDef.ID)
                        {
                            result = true;
                            break;
                        }
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return false;
            }
        }

        public static double GetDistanceInLY(BattleTech.StarSystem currPosition, PersistentMapAPI.Domain.StarSystem target, List<BattleTech.StarSystem> allSystems)
        {
            try
            {
                StarSystem targetSystem = allSystems.FirstOrDefault(x => x.Name.Equals(target.name));
                return Math.Sqrt(Math.Pow(targetSystem.Position.x - currPosition.Position.x, 2) + Math.Pow(targetSystem.Position.y - currPosition.Position.y, 2));
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return 0;
            }
        }

        public static double GetDistanceInLY(StarSystem currPosition, StarSystem targetSystem)
        {
            try
            {
                return Math.Sqrt(Math.Pow(targetSystem.Position.x - currPosition.Position.x, 2) + Math.Pow(targetSystem.Position.y - currPosition.Position.y, 2));
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return 0;
            }
        }

        public static List<string> GetEmployees(StarSystem system, SimGameState Sim, PersistentMapAPI.Domain.StarSystem warsystem)
        {
            try
            {
                List<string> employees = new List<string>();
                if (Sim.Starmap != null)
                {
                    // If a faction owns the planet, add the owning faction (Locals are never an employer)
                    if (system.OwnerValue != FactionEnumeration.GetNoFactionValue()
                        && system.OwnerValue != FactionEnumeration.GetFactionByName("Locals"))
                    {
                        employees.Add(system.OwnerValue.Name);
                    }

                    // Look across neighboring systems, and add employees of factions that border this system
                    List<FactionValue> distinctNeighbors = Sim.Starmap.GetAvailableNeighborSystem(system)
                        .Select(s => s.OwnerValue)
                        .Where(f => f != FactionEnumeration.GetNoFactionValue() && f != system.OwnerValue && f != FactionEnumeration.GetFactionByName("Locals"))
                        .Distinct()
                        .ToList();
                    foreach (FactionValue neighbour in distinctNeighbors)
                    {
                        if (!Fields.settings.cannotBeTarget.Contains(neighbour.Name))
                        {
                            if (Web.isEventFaction(neighbour.Name))
                            {
                                if (warsystem != null && warsystem.hasInfluence(neighbour.Name))
                                {
                                    employees.Add(neighbour.Name);
                                }
                            }
                            else
                            {
                                employees.Add(neighbour.Name);
                            }

                        }
                    }

                    // If a capital is occupied, add the faction that originally owned the capital to the employer list
                    if (Helper.capitalsBySystemName.Contains(system.Name))
                    {
                        foreach (string originalCapitalFaction in Helper.capitalsBySystemName[system.Name])
                        {
                            if (!employees.Contains(FactionEnumeration.GetFactionByName(originalCapitalFaction).Name))
                            {
                                employees.Add(FactionEnumeration.GetFactionByName(originalCapitalFaction).Name);
                            }
                        }
                    }

                    if (OffersPirateContracts(system, warsystem))
                    {
                        employees.Add(FactionEnumeration.GetAuriganPiratesFactionValue().Name);
                    }
                }
                return employees;
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return null;
            }
        }

        /// <summary>
        /// Stub: always false. Pirates own no planet, so they are never an employer on the war map today.
        /// Planned: offer pirate contracts on systems that carry a specific flag. Those are always non-war missions -
        /// pirates can never hold control (the server's WarRules.CannotHoldControl).
        /// </summary>
        public static bool OffersPirateContracts(StarSystem system, PersistentMapAPI.Domain.StarSystem warsystem)
        {
            return false;
        }

        public static List<string> GetTargets(StarSystem system, SimGameState Sim, PersistentMapAPI.Domain.StarSystem warSystem)
        {
            try
            {
                List<string> targets = new List<string>();
                if (Sim.Starmap != null)
                {
                    targets.Add(FactionEnumeration.GetAuriganPiratesFactionValue().Name);
                    if (system.OwnerValue != FactionEnumeration.GetNoFactionValue())
                    {
                        if (system.OwnerValue != FactionEnumeration.GetFactionByName("Locals"))
                        {
                            targets.Add(system.OwnerValue.Name);
                        }
                        targets.Add(FactionEnumeration.GetFactionByName("Locals").Name);
                    }
                    foreach (StarSystem neigbourSystem in Sim.Starmap.GetAvailableNeighborSystem(system))
                    {
                        if (system.OwnerValue != neigbourSystem.OwnerValue && !targets.Contains(neigbourSystem.OwnerValue.Name) && neigbourSystem.OwnerValue != FactionEnumeration.GetNoFactionValue() && !Fields.settings.cannotBeTarget.Contains(neigbourSystem.OwnerValue.Name))
                        {
                            if (Web.isEventFaction(neigbourSystem.OwnerValue.Name))
                            {
                                if (warSystem != null && warSystem.hasInfluence(neigbourSystem.OwnerValue.Name))
                                {
                                    targets.Add(neigbourSystem.OwnerValue.Name);
                                }
                            }
                            else
                            {
                                targets.Add(neigbourSystem.OwnerValue.Name);
                            }
                        }
                    }

                }
                else
                {
                    foreach (FactionValue faction in FactionEnumeration.FactionList)
                    {
                        targets.Add(faction.Name);
                    }
                }
                return targets;
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
                return null;
            }
        }

        public static void updateCaptials(List<PersistentMapAPI.Domain.CapitalInfo> capitals)
        {
            if (capitals == null || capitals.Count == 0)
                return;
            capitalsByFaction = capitals.ToDictionary(x => x.Key, y => y.Value);
            capitalsBySystemName = capitalsByFaction.ToLookup(pair => pair.Value, pair => pair.Key);
        }

        // Capitals by faction
        private static Dictionary<string, string> capitalsByFaction = new Dictionary<string, string> {
            { "Kurita", "Luthien" },
            { "Davion", "New Avalon" },
            { "Liao", "Sian" },
            { "Marik", "Atreus (FWL)" },
            { "Rasalhague", "Rasalhague" },
            { "Ives", "St. Ives" },
            { "Oberon", "Oberon" },
            { "TaurianConcordat", "Taurus" },
            { "MagistracyOfCanopus", "Canopus" },
            { "Outworld", "Alpheratz" },
            { "Circinus", "Circinus" },
            { "Marian", "Alphard (MH)" },
            { "Lothian", "Lothario" },
            { "AuriganRestoration", "Coromodir" },
            { "Steiner", "Tharkad" },
            { "ComStar", "Terra" },
            { "Castile", "Asturias" },
            { "Chainelane", "Far Reach" },
            { "ClanBurrock", "Albion (Clan)" },
            { "ClanCloudCobra", "Zara (Homer 2850+)" },
            { "ClanCoyote", "Tamaron" },
            { "ClanDiamondShark", "Strato Domingo" },
            { "ClanFireMandrill", "Shadow" },
            { "ClanGhostBear", "Arcadia (Clan)" },
            { "ClanGoliathScorpion", "Dagda (Clan)" },
            { "ClanHellsHorses", "Kirin" },
            { "ClanIceHellion", "Hector" },
            { "ClanJadeFalcon", "Ironhold" },
            { "ClanNovaCat", "Barcella" },
            { "ClansGeneric", "Strana Mechty" },
            { "ClanSmokeJaguar", "Huntress" },
            { "ClanSnowRaven", "Lum" },
            { "ClanStarAdder", "Sheridan (Clan)" },
            { "ClanSteelViper", "New Kent" },
            { "ClanWolf", "Tiber (Clan)" },
            { "Delphi", "New Delphi" },
            { "Elysia", "Blackbone (Nyserta 3025+)" },
            { "Hanse", "Bremen (HL)" },
            { "JarnFolk", "Trondheim (JF)" },
            { "Tortuga", "Tortuga Prime" },
            { "Valkyrate", "Gotterdammerung" },
            { "Axumite", "Thala" },
            { "Illyrian", "Illyria" }
        };

        private static ILookup<string, string> capitalsBySystemName = capitalsByFaction.ToLookup(pair => pair.Value, pair => pair.Key);
        public static bool IsCapital(StarSystem system, string faction)
        {
            bool isCapital = false;
            try
            {
                if (capitalsBySystemName.Contains(system.Name))
                {
                    foreach (string systemFaction in capitalsBySystemName[system.Name])
                    {
                        isCapital = (systemFaction == faction);
                        if (isCapital)
                        {
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
            }
            return isCapital;
        }

        /// <summary>
        /// Planetary support exactly as the server works it out (WarRules.ComputeSupport), so the number a player
        /// sees is the number that is applied: every planet held above 50% by the attacker or the defender counts
        /// +1 or -1 when it lies within 25 LY of the target, and the target counts for whoever holds it. Clamped to +/-20.
        /// Read from the war map, not the game's own ownership, because the war map is what the server reads.
        /// </summary>
        public static int CalculatePlanetSupport(SimGameState Sim, StarSystem attackSystem, FactionValue attacker, FactionValue defender)
        {
            const int MaxPlanetSupport = 20; // the server's MaxPlanetSupport
            var systems = Fields.currentMap?.systems;
            var target = systems?.FirstOrDefault(s => s.name == attackSystem.Name);
            if (target == null || attacker == null || defender == null) return 0;
            int net = 0;
            foreach (var other in systems)
            {
                var holder = other.factions?.FirstOrDefault(f => f.percentage > 50);
                if (holder == null) continue;
                string held = holder.faction.ToString();
                bool forAttacker = held == attacker.Name, forDefender = held == defender.Name;
                if (!forAttacker && !forDefender) continue;
                if (other != target)
                {
                    if (other.Position == null || target.Position == null) continue;
                    double dx = other.Position.x - target.Position.x, dy = other.Position.y - target.Position.y;
                    if (Math.Sqrt(dx * dx + dy * dy) > 25) continue;   // the server's WarRules.SupportRadiusLY
                }
                net += forAttacker ? 1 : -1;
            }
            return Math.Max(-MaxPlanetSupport, Math.Min(MaxPlanetSupport, net));
        }

        /// <summary>
        /// Copies every company stat named GNWars_Ext_&lt;key&gt; into the result as an extension. Other mods use this to
        /// tell the server something about a mission; this mod attaches no meaning to any of it.
        /// </summary>
        /// <summary>
        /// Mechs destroyed in the fight just finished, by side, for the HPG Frontline Report: the player's side (every
        /// friendly team) and the enemy's. A neutral third party counts for neither. Left null when the combat is gone.
        /// </summary>
        public static void CountMechsLost(PersistentMapAPI.Domain.MissionResultDTO mresult)
        {
            try
            {
                var combat = UnityGameInstance.BattleTechGame?.Combat;
                if (mresult == null || combat?.AllMechs == null || combat.LocalPlayerTeam == null) return;
                int ours = 0, theirs = 0;
                foreach (Mech mech in combat.AllMechs)
                {
                    if (mech == null || !mech.IsDead || mech.team == null) continue;
                    if (combat.HostilityMatrix.IsEnemy(combat.LocalPlayerTeam, mech.team)) theirs++;
                    else if (combat.HostilityMatrix.IsFriendly(combat.LocalPlayerTeam, mech.team)) ours++;
                }
                mresult.MechsLostEmployer = ours;
                mresult.MechsLostTarget = theirs;
                PersistentMapClient.Logger.Log($"Mechs destroyed: {ours} on our side, {theirs} on theirs");
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
        }

        public static void AddExtensions(PersistentMapAPI.Domain.MissionResultDTO mresult)
        {
            const string Prefix = "GNWars_Ext_";
            try
            {
                var stats = PersistentMapClient.companyStats;
                if (mresult == null || stats == null) return;
                if (mresult.Extensions == null) mresult.Extensions = new List<PersistentMapAPI.Domain.MissionExtension>();
                foreach (KeyValuePair<string, Statistic> stat in stats)
                {
                    if (stat.Key == null || !stat.Key.StartsWith(Prefix) || stat.Key.Length == Prefix.Length || stat.Value == null) continue;
                    string value = stat.Value.CurrentValue?.ToString() ?? "";
                    mresult.Extensions.Add(new PersistentMapAPI.Domain.MissionExtension { Key = stat.Key.Substring(Prefix.Length), Value = value });
                }
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
        }

        private static readonly ContractType[] prioTypes = new ContractType[]
        {
            ContractType.AmbushConvoy,
            ContractType.Assassinate,
            ContractType.CaptureBase,
            ContractType.CaptureEscort,
            ContractType.DefendBase,
            ContractType.DestroyBase,
            ContractType.Rescue,
            ContractType.SimpleBattle,
            ContractType.FireMission,
            ContractType.AttackDefend,
            ContractType.ThreeWayBattle
        };

        public static float GetCareerModifier(SimGameDifficulty simGameDifficulty)
        {
            float ret = 0.0f;
            foreach (SimGameDifficulty.DifficultySetting difficultySetting in simGameDifficulty.GetSettings())
            {
                if (difficultySetting.Enabled)
                {
                    int idx = simGameDifficulty.GetCurSettingIndex(difficultySetting.ID);
                    ret += difficultySetting.Options[idx].CareerScoreModifier;
                }
            }

            PersistentMapClient.Logger.Log($"Unclamped Career Modifier is: {ret}");
            ret = Mathf.Clamp(ret, 0.01f, 1.5f);
            PersistentMapClient.Logger.Log($"Clamped Career Modifier is: {ret}");
            return ret;
        }

        public static Contract GetNewWarContract(SimGameState Sim, int Difficulty, FactionValue emp, FactionValue targ, FactionValue third, StarSystem system)
        {
            Fields.prioGen = true;
            Fields.prioEmployer = emp;
            Fields.prioTarget = targ;
            Fields.prioThird = third;

            if (Difficulty <= 1)
            {
                Difficulty = 2;
            }
            else if (Difficulty > 9)
            {
                Difficulty = 9;
            }

            var difficultyRange = Helper.SimMethod("GetContractRangeDifficultyRange").Invoke(Sim, new object[] { system, Sim.SimGameMode, Sim.GlobalDifficulty });
            Dictionary<int, List<ContractOverride>> potentialContracts = (Dictionary<int, List<ContractOverride>>)Helper.SimMethod("GetContractOverrides").Invoke(Sim, new object[] { difficultyRange, prioTypes });
            WeightedList<MapAndEncounters> playableMaps =
                //MetadataDatabase.Instance.GetReleasedMapsAndEncountersByContractTypeAndTagsAndOwnership(potentialContracts.Keys.ToArray<ContractType>(), 
                //      system.Def.MapRequiredTags, system.Def.MapExcludedTags, system.Def.SupportedBiomes).ToWeightedList(WeightedListType.SimpleRandom);
                // TODO: MORPH - please review!
                MetadataDatabase.Instance.GetReleasedMapsAndEncountersBySinglePlayerProceduralContractTypeAndTags(
                    system.Def.MapRequiredTags, system.Def.MapExcludedTags, system.Def.SupportedBiomes, true)
                    .ToWeightedList(WeightedListType.SimpleRandom);
            var validParticipants = Helper.SimMethod("GetValidParticipants").Invoke(Sim, new object[] { system });
            if (!(bool)Helper.SimMethod("HasValidMaps").Invoke(Sim, new object[] { system, playableMaps })
                || !(bool)Helper.SimMethod("HasValidContracts").Invoke(Sim, new object[] { difficultyRange, potentialContracts })
                || !(bool)Helper.SimMethod("HasValidParticipants").Invoke(Sim, new object[] { system, validParticipants }))
            {
                return null;
            }
            Helper.SimMethod("ClearUsedBiomeFromDiscardPile").Invoke(Sim, new object[] { playableMaps });
            IEnumerable<int> mapWeights = from map in playableMaps
                                          select map.Map.Weight;
            WeightedList<MapAndEncounters> activeMaps = new WeightedList<MapAndEncounters>(WeightedListType.WeightedRandom, playableMaps.ToList(), mapWeights.ToList<int>(), 0);
            Helper.SimMethod("FilterActiveMaps").Invoke(Sim, new object[] { activeMaps, Sim.GlobalContracts });
            activeMaps.Reset(false);
            MapAndEncounters level = activeMaps.GetNext(false);
            var MapEncounterContractData = Helper.SimMethod("FillMapEncounterContractData").Invoke(Sim, new object[] { system, difficultyRange, potentialContracts, validParticipants, level });
            bool HasContracts = Traverse.Create(MapEncounterContractData).Property("HasContracts").GetValue<bool>();
            while (!HasContracts && activeMaps.ActiveListCount > 0)
            {
                level = activeMaps.GetNext(false);
                MapEncounterContractData = Helper.SimMethod("FillMapEncounterContractData").Invoke(Sim, new object[] { system, difficultyRange, potentialContracts, validParticipants, level });
            }
            system.SetCurrentContractFactions(FactionEnumeration.GetInvalidUnsetFactionValue(), FactionEnumeration.GetInvalidUnsetFactionValue());
            HashSet<int> Contracts = Traverse.Create(MapEncounterContractData).Field("Contracts").GetValue<HashSet<int>>();

            if (MapEncounterContractData == null || Contracts.Count == 0)
            {
                List<string> mapDiscardPile = Traverse.Create(Sim).Field("mapDiscardPile").GetValue<List<string>>();
                if (mapDiscardPile.Count > 0)
                {
                    mapDiscardPile.Clear();
                }
                else
                {
                    PersistentMapClient.Logger.Log(string.Format("[CONTRACT] Unable to find any valid contracts for available map pool. Alert designers.", new object[0]));
                }
            }
            GameContext gameContext = new GameContext(Sim.Context);
            gameContext.SetObject(GameContextObjectTagEnum.TargetStarSystem, system);


            Contract contract = (Contract)Helper.SimMethod("CreateProceduralContract").Invoke(Sim, new object[] { system, true, level, MapEncounterContractData, gameContext });
            Fields.prioGen = false;
            return contract;
        }

        // Add this method to load current.json
        public static void LoadCurrentJson(string jsonFilePath)
        {
            try
            {
                if (File.Exists(jsonFilePath))
                {
                    string json = File.ReadAllText(jsonFilePath);
                    var currentData = JsonConvert.DeserializeObject<CurrentJson>(json);

                    foreach (var system in currentData.Systems)
                    {
                        if (system.hasHPGStation)
                        {
                            Holder.HPGStations.Add(system.name);
                        }
                    }
                }
                else
                {
                    PersistentMapClient.Logger.Log($"File {jsonFilePath} does not exist.");
                }
            }
            catch (Exception ex)
            {
                PersistentMapClient.Logger.LogError(ex);
            }
        }

        public class CurrentJson
        {
            public List<SystemData> Systems { get; set; }
        }

        public class SystemData
        {
            public string name { get; set; }
            public bool hasHPGStation { get; set; }
        }

        // Call this method in your initialization code
        public static void Initialize(string modDirectoryPath)
        {
            // Your existing initialization code...

            // Load current.json to populate HPG stations
            string currentJsonPath = Path.Combine(modDirectoryPath, "current.json");
            LoadCurrentJson(currentJsonPath);
        }

        // Your other existing methods...

        private class SessionData
        {
            public string Token { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime ExpiresAt { get; set; }
        }
    }

    // Extension methods for string padding used in matrix display
    public static class StringExtensions
    {
        public static string PadCenter(this string str, int totalWidth)
        {
            if (str.Length >= totalWidth)
                return str;
            
            int padding = totalWidth - str.Length;
            int padLeft = padding / 2 + str.Length;
            return str.PadLeft(padLeft).PadRight(totalWidth);
        }
    }
}

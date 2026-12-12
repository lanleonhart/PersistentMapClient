using BattleTech;
using BattleTech.Data;
using Harmony;
using HBS.Collections;
using System;
using System.Collections.Generic;

namespace PersistentMapClient
{
    /// <summary>
    /// A contract's third party (the "hostile to all" team of a three-way battle) comes from the map, like
    /// its employer and target: a faction that owns this system or a neighbouring one, or a mercenary
    /// company or pirate faction from anywhere, if it has Mechs (owner, 2026-12-09; Mechs check 2026-12-11). The game picked it from every faction
    /// marked possible-hostile-to-all, Clans included, with no regard to where the contract is; a Clan
    /// lance turned up as the third party far from any Clan world.
    ///
    /// Runs after the war's own PrepContract prefix (low priority), so it sees the final employer and
    /// target. A priority contract's third party is named by the war server and left alone. The
    /// replacement is drawn with the contract's own seed, so the same contract always gets the same one.
    /// </summary>
    [HarmonyPatch(typeof(SimGameState), "PrepContract")]
    [HarmonyPriority(Priority.Low)]
    public static class SimGameState_PrepContract_ThirdParty
    {
        static void Prefix(SimGameState __instance, Contract contract, FactionValue employer, FactionValue target,
                           ref FactionValue HostileToAll, int presetSeed, StarSystem system)
        {
            try
            {
                if (Fields.prioGen) return;
                if (HostileToAll == null || HostileToAll.IsInvalidUnset || HostileToAll == FactionEnumeration.GetNoFactionValue()) return;

                List<FactionValue> allowed = Allowed(__instance, system, employer, target);
                if (allowed.Count == 0 || allowed.Contains(HostileToAll)) return;

                FactionValue was = HostileToAll;
                var random = new Random(presetSeed != 0 ? presetSeed : Environment.TickCount);
                HostileToAll = allowed[random.Next(allowed.Count)];
                PersistentMapClient.Logger.Log($"Third party: {was.Name} does not border {system?.Name}; using {HostileToAll.Name} "
                                             + $"(one of {allowed.Count}: bordering factions, mercenaries and pirates).");
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
        }

        /// <summary>The factions that may be this contract's third party.</summary>
        internal static List<FactionValue> Allowed(SimGameState sim, StarSystem system, FactionValue employer, FactionValue target)
        {
            var border = new HashSet<string>();
            if (system?.OwnerValue != null) border.Add(system.OwnerValue.Name);
            if (sim?.Starmap != null && system != null)
                foreach (StarSystem neighbour in sim.Starmap.GetAvailableNeighborSystem(system))
                    if (neighbour?.OwnerValue != null) border.Add(neighbour.OwnerValue.Name);

            var allowed = new List<FactionValue>();
            foreach (FactionValue f in FactionEnumeration.FactionList)
            {
                if (f == null || f.IsInvalidUnset || f == FactionEnumeration.GetNoFactionValue()) continue;
                // a mercenary or pirate from anywhere only if it has Mechs of its own: RazorbackMercs, MasonsMarauders,
                // RedHareRegiment and FlakJackals have none, so their lances dropped random Mechs (owner, 2026-12-11)
                bool anywhere = (f.IsMercenary || f.IsPirate) && HasMechs(sim, f.Name);
                bool bordering = border.Contains(f.Name) && f.IsPossibleHostileToAllFaction;
                if (!anywhere && !bordering) continue;
                if (f.Equals(employer) || f.Equals(target)) continue;
                if (f.IsMercenaryReviewBoard) continue;
                if (sim != null && sim.IgnoredContractTargets.Contains(f.Name)) continue;
                if (Fields.settings?.cannotBeTarget != null && Fields.settings.cannotBeTarget.Contains(f.Name)) continue;
                allowed.Add(f);
            }
            return allowed;
        }

        static readonly Dictionary<string, bool> mechs = new Dictionary<string, bool>();

        /// <summary>Whether the unit database holds a Mech the game may field for this faction (asked once per faction).</summary>
        static bool HasMechs(SimGameState sim, string faction)
        {
            if (mechs.TryGetValue(faction, out bool has)) return has;
            MetadataDatabase mdd = MetadataDatabase.Instance;
            if (mdd == null) return true;       // no database yet: don't judge, the old rule stands
            List<UnitDef_MDD> found = mdd.GetMatchingUnitDefs(new TagSet(new[] { faction, "unit_mech" }), new TagSet(), false,
                                                              sim?.CurrentDate, sim?.CompanyTags ?? new TagSet());
            has = found != null && found.Count > 0;
            mechs[faction] = has;
            if (!has) PersistentMapClient.Logger.Log($"Third party: {faction} has no Mechs; it is never picked from afar.");
            return has;
        }
    }
}

using BattleTech;
using BattleTech.Data;
using BattleTech.UI;
using Harmony;
using HBS;
using HBS.Collections;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PersistentMapClient
{
    // Opening the Command Center in a new system showed "Connecting to ComStar/Merc Net" for about 25 seconds (2026-10-13):
    // the game makes a system's contracts only when its contract screen first opens, and every contract ran a slow search
    // of the map database. Three changes: the search's answer is remembered, contracts are made in the background as soon
    // as the ship is in a system, and a Command Center opened while that is still running waits for it.

    /// <summary>
    /// The map database search every contract runs. Its answer depends only on the system's map tags and biomes, and the
    /// released maps do not change while the game runs, so it is kept for the session; each caller gets its own copy of the list.
    /// </summary>
    [HarmonyPatch(typeof(MapsAndEncounters_MDDExtensions), "GetReleasedMapsAndEncountersBySinglePlayerProceduralContractTypeAndTags")]
    public static class MapSearchCache
    {
        static readonly Dictionary<string, List<MapAndEncounters>> Cache = new Dictionary<string, List<MapAndEncounters>>();

        static string Key(TagSet required, TagSet excluded, List<Biome.BIOMESKIN> biomes, bool ownership)
        {
            Func<TagSet, string> tags = t => t == null ? "" : string.Join(",", t.OrderBy(x => x).ToArray());
            string b = biomes == null ? "" : string.Join(",", biomes.Select(x => x.ToString()).OrderBy(x => x).ToArray());
            return tags(required) + "|" + tags(excluded) + "|" + b + "|" + ownership;
        }

        static bool Prefix(TagSet mapRequiredTags, TagSet mapExcludedTags, List<Biome.BIOMESKIN> supportedBiomeList, bool includeOwnershipCheck,
                           ref List<MapAndEncounters> __result, ref string __state)
        {
            try
            {
                __state = Key(mapRequiredTags, mapExcludedTags, supportedBiomeList, includeOwnershipCheck);
                List<MapAndEncounters> known;
                if (Cache.TryGetValue(__state, out known))
                {
                    __result = new List<MapAndEncounters>(known);
                    __state = null;   // nothing for the postfix to store
                    return false;
                }
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
                __state = null;
            }
            return true;
        }

        static void Postfix(ref List<MapAndEncounters> __result, string __state)
        {
            if (__state == null || __result == null) return;
            Cache[__state] = new List<MapAndEncounters>(__result);
        }
    }

    /// <summary>A system's contracts being made in the background, before anyone opened the Command Center.</summary>
    public static class ContractPrefetch
    {
        /// <summary>The system whose contracts are being made, or null.</summary>
        public static string Running;
        public static float Since;

        /// <summary>A run counts as live for a minute; one that broke off never holds the Command Center longer than that.</summary>
        public static bool IsRunning(string systemId) => Running != null && Running == systemId && Time.realtimeSinceStartup - Since < 60f;

        /// <summary>Waits until the ship has settled in the system, then makes its contracts if nobody has yet.</summary>
        public static IEnumerator Start(SimGameState sim, BattleTech.StarSystem system)
        {
            yield return new WaitForSecondsRealtime(2f);
            try
            {
                // Only where the ship stays: not at every jump point it passes on a longer trip
                if (sim == null || sim.CurSystem != system || sim.TravelState != SimGameTravelStatus.IN_SYSTEM) yield break;
                if (system.InitialContractsFetched || IsRunning(Running)) yield break;
                Running = system.ID; Since = Time.realtimeSinceStartup;
                PersistentMapClient.Logger.Log($"Making {system.Name}'s contracts in the background");
                system.GenerateInitialContracts(null);
            }
            catch (Exception e)
            {
                Running = null;
                PersistentMapClient.Logger.LogError(e);
            }
        }
    }

    [HarmonyPatch(typeof(SimGameState), "SetCurrentSystem")]
    public static class SimGameState_SetCurrentSystem_Prefetch
    {
        static void Postfix(SimGameState __instance, BattleTech.StarSystem system)
        {
            try
            {
                if (system != null && __instance.UXAttached)
                    LazySingletonBehavior<UnityGameInstance>.Instance.StartCoroutine(ContractPrefetch.Start(__instance, system));
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
        }
    }

    /// <summary>
    /// The Command Center opened while the contracts are still being made: it waits for that run (the game's loading screen,
    /// then the list when it finishes) instead of starting a second one.
    /// </summary>
    [HarmonyPatch(typeof(SGRoomController_CmdCenter), "StartContractScreen")]
    public static class SGRoomController_CmdCenter_StartContractScreen_Wait
    {
        static readonly MethodInfo OnFetched = AccessTools.Method(typeof(SGRoomController_CmdCenter), "OnContractsFetched");

        static bool Prefix(SGRoomController_CmdCenter __instance, SimGameState ___simState, SGContractsWidget ___contractsWidget)
        {
            try
            {
                BattleTech.StarSystem system = ___simState?.CurSystem;
                if (system == null || system.InitialContractsFetched || !ContractPrefetch.IsRunning(system.ID) || OnFetched == null) return true;
                ___contractsWidget.SetLoadingVisible();
                ReflectionHelper.SetPrivateField(system, "contractRetrievalCallback", (Action)Delegate.CreateDelegate(typeof(Action), __instance, OnFetched));
                PersistentMapClient.Logger.Log($"Command Center opened while {system.Name}'s contracts are still being made; waiting for them");
                return false;
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
                return true;
            }
        }
    }

    /// <summary>
    /// The end of a contract generation. The list is only handed over once the priority contracts are built (they are made
    /// one a frame), so they are never missing from it; and a background run is marked finished.
    /// </summary>
    [HarmonyPatch(typeof(BattleTech.StarSystem), "OnInitialContractFetched")]
    public static class StarSystem_OnInitialContractFetched_Patch
    {
        static readonly MethodInfo Original = AccessTools.Method(typeof(BattleTech.StarSystem), "OnInitialContractFetched");
        static bool _again;

        static bool Prefix(BattleTech.StarSystem __instance, ref bool __state)
        {
            __state = false;
            if (!_again && PriorityContracts.Running > 0 && Original != null)
            {
                LazySingletonBehavior<UnityGameInstance>.Instance.StartCoroutine(WhenPriorityDone(__instance));
                return false;
            }
            __state = true;
            return true;
        }

        static void Postfix(bool __state)
        {
            if (__state) ContractPrefetch.Running = null;
        }

        static IEnumerator WhenPriorityDone(BattleTech.StarSystem system)
        {
            float giveUp = Time.realtimeSinceStartup + 30f;
            while (PriorityContracts.Running > 0 && Time.realtimeSinceStartup < giveUp) yield return null;
            try
            {
                _again = true;
                Original.Invoke(system, null);
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
            }
            finally
            {
                _again = false;
            }
        }
    }
}

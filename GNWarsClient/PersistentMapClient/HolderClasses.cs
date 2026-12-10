using BattleTech;
using BattleTech.Framework;
using System;
using System.Collections.Generic;
using ColourfulFlashPoints.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using PersistentMapAPI;

namespace PersistentMapClient {

    public class EventMarker
    {
        [JsonConverter(typeof(StringEnumConverter))]
        public PersistentMapAPI.EMarkerTypes type;
        public FpMarker marker = new FpMarker();
    }

    public class Settings {
        public string ServerURL = "https://gnwars.net/";
        public bool debug = true;
        public float priorityContactPayPercentage = 2f;
        public int priorityContractsPerAlly = 2;
        public string ClientID = "";
        public float activePlayerMarkerSize = 3.5f;
        public string Season = "Debug01";
        public bool SortByRealDifficulty = false;
        public float percentageOfTravelOnBorder = 0.5f;
        public bool warBorders = false;
        public List<string> immuneSystemEnemies = new List<string> {"Locals", "AuriganPirates" };
        public List<string> cannotBeTarget = new List<string>() { "Solaris7" };
        public List<EventMarker> eventMarkers = new List<EventMarker>();
        public FpMarker eventMarker = new FpMarker();
        public FpMarker InsurrectMarker = new FpMarker();
        public FpMarker holdTheLineMarker = new FpMarker();
        public int chanceToFlipEmployer = 0;
        public bool enableAltContractGen = false;
        public override string ToString() {
            return $"ServerURL:({ServerURL}) ClientID:({ClientID}) Debug:({debug}) PriorityContractPay%:({priorityContactPayPercentage}) PriorityContractsPerAlly:{priorityContractsPerAlly} ActivePlayerMarkerSize:({activePlayerMarkerSize})";
        }
    }

    public class GeneratedSettings {
        public string ClientID = "";
    }

    public static class Fields {
        public static Settings settings;
        public static bool cheater = false;
        public static bool skipmission = false;
        public static bool firstpass = true;
        public static bool warmission = false;
        public static string ShopFileTag = "rt_economy";
        public static bool canPostSalvage = false;
        public static bool testReward = false;
        public static int currBorderCons = 0;
        public static bool needsToReloadEnemies = false;
        public static List<string> immuneFromWar = new List<string>();
        public static List<string> enemyHolder = new List<string>();
        public static List<string> excludedFactions = new List<string>() { "AuriganMercenaries", "Betrayers", "MagistracyCentrella",
            "MajestyMetals", "MercenaryReviewBoard", "Nautilus", "NoFaction", "FlakJackals", "LocalsBrockwayRefugees",
            "SelfEmployed", "MasonsMarauders", "SteelBeast", "KellHounds", "RazorbackMercs", "HostileMercenaries",
            // Allowed as allies by the game's faction data, but not factions of the war (finding C-F14): no priority
            // contracts for them, and GN Core says so instead of showing an empty War Room.
            "WordOfBlake", "Rim" };
        public static PersistentMapAPI.Domain.StarMap currentMap;
        /// <summary>When currentMap was downloaded (UTC); GN Core shows it as "War Map as of".</summary>
        public static DateTime currentMapAt;

        public static FactionValue currentShopOwner;
        public static Dictionary<string, PersistentMapAPI.Domain.PurchasedItem> shopItemsSold = new Dictionary<string, PersistentMapAPI.Domain.PurchasedItem>();
        public static Dictionary<string, ShopDefItem> shopItemsPosted = new Dictionary<string, ShopDefItem>();
        public static string lastFactionMsg = "";
        public static List<int> usedEvents = new List<int>();
        public static List<int> usedNews = new List<int>();
        public static List<PersistentMapAPI.Domain.ClientReward> rewards = new List<PersistentMapAPI.Domain.ClientReward>();


        //prioFields
        public static bool prioGen = false;
        public static FactionValue prioEmployer = FactionEnumeration.GetInvalidUnsetFactionValue();
        public static FactionValue prioTarget = FactionEnumeration.GetInvalidUnsetFactionValue();
        public static FactionValue prioThird = FactionEnumeration.GetInvalidUnsetFactionValue();

        public struct PotentialContract {
            public ContractOverride contractOverride;
            public PersistentMapAPI.Faction employer;
            public PersistentMapAPI.Faction target;
            public int difficulty;
        }
    }

}
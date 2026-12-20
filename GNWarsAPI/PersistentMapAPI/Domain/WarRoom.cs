using System;
using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    // What the in-game War Room (the F9 menu) reads. Everything here is public to whoever can reach the server, so
    // nothing in it identifies a player beyond their company name: no client ids, no Discord names, no addresses.

    /// <summary>A company active for a faction: where it was last seen fighting, and how long ago.</summary>
    public class WarRoomCompany
    {
        /// <summary>The company's id (Decision 9): the same through renames, different for namesakes, and not its ClientID. Empty for the war's own companies.</summary>
        public string CompanyId;
        public string CompanyName;
        public string SystemName;
        public string Faction;
        /// <summary>Minutes since the company's last result. Companies drop off the list after Settings.MinutesForActive.</summary>
        public int MinutesAgo;
        /// <summary>A company the war itself runs, placed on a planet by the AutoWar tick.</summary>
        public bool IsNpc;
    }

    /// <summary>A world a player administers, as the map describes it.</summary>
    public class WarRoomWorld
    {
        public string Name;
        public string Climate;
        public string Owner;
        /// <summary>The holder's control percentage.</summary>
        public int Control;
        public int Rating;
        public int Battles;
    }

    /// <summary>A company's record in the war, from the server's own journal.</summary>
    public class WarRoomStats
    {
        /// <summary>False when nothing is known about that company; the other fields are then empty.</summary>
        public bool Found;
        /// <summary>The company's id (Decision 9): the same through renames, different for namesakes, and not its ClientID. Empty for the war's own companies.</summary>
        public string CompanyId;
        public string CompanyName;
        public string Faction;
        public int Missions;
        public int Victories;
        /// <summary>Control points the company's wins were worth.</summary>
        public int ControlWon;
        public int WorldsCaptured;
        public int CoopMissions;
        public int WorldsAdministered;
        public DateTime Since;
        /// <summary>War account balance. Only given to the player asking about their own company; -1 otherwise.</summary>
        public int Balance = -1;
    }

    /// <summary>How control on a world moved over the last day, per faction, from the journal.</summary>
    public class WarRoomTrend
    {
        public string System;
        public int Hours;
        public List<WarRoomTrendRow> Factions = new List<WarRoomTrendRow>();
    }

    public class WarRoomTrendRow
    {
        public string Faction;
        /// <summary>Points gained (positive) or lost (negative) on this world in the window.</summary>
        public int Change;
        public int Battles;
    }

    /// <summary>
    /// Whether the war server counts this installation and career as registered: "registered", "pending",
    /// "other-career", "other-install", "unregistered" or "no-career". Nothing personal comes back.
    /// </summary>
    public class WarRoomRegistration
    {
        public string Status;
    }

    /// <summary>A blueprint a player holds.</summary>
    public class WarRoomBlueprint
    {
        public string BlueprintID;
        public string DisplayName;
        public string ItemID;
        public string RequiredFactory;
        public int ProductionTimeHours;
        public int PurchaseCost;
        public DateTime PurchaseDate;
        /// <summary>A world the player administers has the factory this blueprint needs.</summary>
        public bool CanRun;
    }

    /// <summary>A blueprint in the Blueprint Shop. Type: Weapons, Ammunition, Engine Cores, Heat Sinks, Upgrades or Jump Jets.</summary>
    public class BlueprintOffer
    {
        public string Id, ItemID, Name, Tier, Type;
        public int Cost, Hours;
    }

    /// <summary>Buy one blueprint. Nonce: a new id per click, so a retried request pays once.</summary>
    public class BlueprintBuyDTO
    {
        public string ClientID, BlueprintID, Nonce;
    }

    /// <summary>Error is null when the blueprint was bought; Balance is the War Account after the call either way.</summary>
    public class BlueprintBuyResult
    {
        public string Error, BlueprintID;
        public int Balance;
    }
}

using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    // Player bases (docs/active/PLAYER_BASES_DESIGN.md). The war server keeps the base and its upgrades; the save keeps
    // what is stored there. Times are game days (SimGameState.DaysPassed), sent by the game with every call (A1).

    /// <summary>One upgrade of the base tree, as BaseUpgrades.json beside the server describes it.</summary>
    public class BaseUpgradeDef
    {
        public string Key;
        public string Name;
        /// <summary>Command, Military, Logistics, Industry, Provisions or Faction.</summary>
        public string Category;
        /// <summary>C-Bills, paid from the save.</summary>
        public int Cost;
        public int Upkeep;
        /// <summary>Game days to build.</summary>
        public int Days;
        public int Max = 1;
        /// <summary>Storage each one built adds, in tons (the Warehouse).</summary>
        public double Tons;
        /// <summary>Allied companies only, on their own faction's planets (F6).</summary>
        public bool Allied;
        /// <summary>Never built: open to every allied company on its own faction's planet (W2, Planetary Administration).</summary>
        public bool Auto;
        public string Effect;
        /// <summary>Every one of these must be built first (U4).</summary>
        public List<string> Requires = new List<string>();
    }

    /// <summary>One upgrade on a base: built, or building until FinishDay.</summary>
    public class BaseUpgradeState
    {
        public string Key;
        public bool Built;
        public int StartDay, FinishDay;
        /// <summary>What was paid, so a cancel refunds half of it (U3).</summary>
        public int Paid;
    }

    /// <summary>A player's base, or Found = false. Error is set when a call was refused; the base is still sent as it stands.</summary>
    public class BaseView
    {
        public bool Found;
        public string Error;
        public string Name, System;
        /// <summary>How many builds may run at once: 1, 2 with a Command Center.</summary>
        public int Slots;
        /// <summary>What the call that returned this costs (build, found) or gives back (cancel), in C-Bills.</summary>
        public int Cost, Refund;
        /// <summary>False when another career of this registration founded the base: it can look, not change (B1, G1).</summary>
        public bool Mine = true;
        /// <summary>This server keeps a fitted Mech's MechDef (BaseCargo.Data). An older one would drop it, so the game offers
        /// Mechs from the bays only when this is set.</summary>
        public bool FittedMechs;
        public List<BaseUpgradeState> Upgrades = new List<BaseUpgradeState>();
        /// <summary>Step 2: what the Warehouse holds, the latest shuttle trips (newest first), and the limits that apply now.</summary>
        public List<BaseCargo> Stock = new List<BaseCargo>();
        public List<BaseTrip> Trips = new List<BaseTrip>();
        public double WarehouseTons, ShuttleTons;
        public int TripDays;
        /// <summary>Refunds the server gave on its own (G3), newest first: the game pays each Id once.</summary>
        public List<BaseRefund> Refunds = new List<BaseRefund>();
        /// <summary>Factory production (Order Book): how many lines the base runs (0 before a Factory), whether Advanced blueprints
        /// can be made, and the latest orders, newest first. Null from a server without production.</summary>
        public int Lines;
        public bool Advanced;
        public List<BaseOrder> Orders;
        /// <summary>The Repair Bay: bays (0 before the Repair Facility), the Argo's repair speed-up over the base (J5), and the jobs
        /// not done in queue order, then the latest done.</summary>
        public int RepairBays, OrbitRepairPct;
        /// <summary>RB2: a full base crew bay works at this rating (10, 16 with Facility II); 0 without a Repair Facility.</summary>
        public int RepairRating;
        public List<BaseWork> Work;
    }

    /// <summary>
    /// A Factory order: one blueprint on one line, run after run in real time until it is removed. Times are minutes from the
    /// server's now, so the game needs no clock of its own: MinutesLeft for the run under way, MinutesAgo since it was removed.
    /// </summary>
    public class BaseOrder
    {
        public int Id, Line, Runs, Done, PerRun, RunMinutes;
        public string BlueprintID, ItemID, Name;
        public bool Running, Stopped;
        public int MinutesLeft, MinutesAgo;
    }

    public class BaseWork
    {
        public int Id, Cost, Days, OrderedDay, StartDay;
        public string MechKey, Kind, Name;
        public bool Started, Done;
        /// <summary>A refit's parts from the Warehouse, and those going back into it when done.</summary>
        public List<BaseCargo> Taken = new List<BaseCargo>(), Returned = new List<BaseCargo>();
    }

    /// <summary>Queues a repair or refit of a stored Mech (Take: Warehouse lines fitted, by Key and Count; Give: parts taken off), or
    /// takes a waiting one off the list (WorkId).</summary>
    public class BaseWorkDTO
    {
        public string ClientID, CareerID, MechKey, Kind, Name, NewData;
        public int Day, Cost, Days, WorkId;
        public List<BaseCargo> Take = new List<BaseCargo>(), Give = new List<BaseCargo>();
    }

    /// <summary>Queue one run of a held blueprint (BlueprintID), or stop a running order / take a waiting one off (OrderId).</summary>
    public class BaseOrderDTO
    {
        public string ClientID, CareerID, BlueprintID;
        public int Day, OrderId;
    }

    /// <summary>A planet's Factory store (FP9): each base there with a Factory and anything in stock, its items below its name (FP16).</summary>
    public class BaseStore
    {
        public string Error;
        public List<BaseStoreSection> Bases = new List<BaseStoreSection>();
    }

    public class BaseStoreSection
    {
        public int BaseId;
        public string Name;
        /// <summary>The asker's own base: they pay 35% of the store price (FP15, FP17).</summary>
        public bool Mine;
        public List<BaseStoreItem> Items = new List<BaseStoreItem>();
    }

    public class BaseStoreItem
    {
        public string ItemID, ItemType, Name;
        public int Count;
    }

    /// <summary>A purchase from a Factory store. Paid is the C-Bills the buyer's game took; Nonce makes a retry go through once.</summary>
    public class BaseStoreBuyDTO
    {
        public string ClientID, Nonce, ItemID;
        public int BaseId, Count, Paid;
    }

    public class BaseStoreBuyResult
    {
        public string Error;
        public bool Ok;
    }

    /// <summary>Found a base: in orbit over System (F1), named by the player (F5). Rename sends the same, without System (T4).</summary>
    public class BaseFoundDTO
    {
        public string ClientID, CareerID, Name, System;
        public int Day;
    }

    /// <summary>Start, or cancel, one upgrade.</summary>
    /// <summary>A line of the Warehouse or of a trip: a game inventory stat without its "Item." (e.g. "WeaponDef.Weapon_X",
    /// "MECHPART.mechdef_x", ".DAMAGED" kept), how many, and the weight of one.</summary>
    public class BaseCargo
    {
        public string Key, Name, Category;
        public double Tons;
        public int Count;
        /// <summary>A fitted Mech from the bays ("BAYMECH." key, count 1): its MechDef as the game saves it, loadout and damage
        /// kept. Sent down and back up only; the base view leaves it out of the Warehouse.</summary>
        public string Data;
    }

    public class BaseRefund
    {
        public int Id, Amount, Day;
        public string Key;
    }

    public class BaseTrip
    {
        public string TripId;
        public int DepartDay, ArriveDay;
        public bool Landed;
        /// <summary>A civilian DropShip bringing salvage to the base (PB2), not the base's shuttle: it doesn't hold the shuttle up.</summary>
        public bool Civilian;
        public List<BaseCargo> Down = new List<BaseCargo>(), Up = new List<BaseCargo>();
    }

    /// <summary>Send the shuttle: Down from the Argo to the base, Up from the base to the Argo. TripId is the game's, so a
    /// send repeated after a lost answer is recognised.</summary>
    public class BaseShipDTO
    {
        public string ClientID, CareerID, TripId;
        public int Day;
        /// <summary>A civilian delivery's days on the way (PB2); the server never takes fewer than its minimum.</summary>
        public int Days;
        public List<BaseCargo> Down = new List<BaseCargo>(), Up = new List<BaseCargo>();
    }

    public class BaseBuildDTO
    {
        public string ClientID, CareerID, Upgrade;
        public int Day;
    }
}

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

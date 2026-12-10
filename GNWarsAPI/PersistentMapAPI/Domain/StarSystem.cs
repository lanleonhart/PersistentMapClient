using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace PersistentMapAPI.Domain
{
	public class StarSystem 
	{
			public int RealPlanetRating { get; set; }
		public int Battles { get; set; }
		public List<FactionControl> factions;
		public string name;
		public int Players;
		public string owner;
		public bool immuneFromWar;
		public bool generatesItems = false;
		public List<string> itemsGenerated = new List<string>();
		public int markerType = 0;
		public List<string> companiesPresent = new List<string>();
		public List<string> mercStrings = new List<string>();
		public bool alwaysInWar = false;
        public bool isMinorCapital = false;
        public bool isRegionalCapital = false;
        public bool hasHPGStation = false;
        public bool IsHPGInterdicted = false;
        public List<Company> companies;
		public Vector3 Position;
		public EMarkerTypes MarkerType;
		/// <summary>
		/// The steward's ClientID. Server-side only: it is how the war map, the garrison and the income
		/// processors know whose planet this is, and it is never sent to a client. A ClientID is the one
		/// thing the game presents to say who it is, so publishing stewards' ClientIDs on a map anyone
		/// can read hands out credentials in exchange for a name that Owner_Name already carries.
		///
		/// Not written to current.json either; it is restored from the Worlds table when the map loads,
		/// which is the only place it is authoritative.
		/// </summary>
		[IgnoreDataMember]
		public string Owner_ClientID;
		public string Owner_Name;

		/// <summary>
		/// Server-side only: the steward's company, as it appears in the planet's company list. Owner_Name is
		/// the player's name, which need not match the company name, so this is what lets the map mark the
		/// steward's company without comparing identities. Resolved when the stewardship is resolved.
		/// </summary>
		[IgnoreDataMember]
		public string Owner_CompanyName;
		public PlanetClimate Climate;
		
		// Exiled Administrator - stored when planet is captured.
		//
		// Stewardship outlives capture: the steward who was holding the planet keeps a claim on it for a
		// while, so their investments cannot be stripped by whoever took it. That makes the exile a state
		// of the planet's tenure rather than a fact about a person, and ExileDate is the whole of what a
		// client or the bot needs to describe it.
		/// <summary>Server-side only, for the same reason as Owner_ClientID; restored from the Worlds table.</summary>
		[IgnoreDataMember]
		public string ExiledAdministrator_ClientID;
		public DateTime? ExileDate;
	
		// Planetary Upgrades - stored as compact integer list (enum values)
		public List<int> Upgrades = new List<int>();
	

        [System.Serializable]
		public class Vector3 { 
			public float x; public float y; public float z; 
			public Vector3(float x, float y, float z)
			{
				this.x = x;
				this.y = y;
				this.z = z;
			}

			public static double Distance(Vector3 one, Vector3 two)
			{
				double x = Math.Pow(one.x - two.x, 2);
				double y = Math.Pow(one.y - two.y, 2);
				double z = Math.Pow(one.z - two.z, 2);

				return Math.Sqrt(x + y + z);
			}
		}	

		public FactionControl FindFactionControlByFaction(Faction faction) {
			if (factions == null) {
				factions = new List<FactionControl>();
			}
			FactionControl result = factions.Find(x => x.faction == faction);
			//if(result == null) {
			//	result = new FactionControl
			//	{
			//		faction = faction,
			//		percentage = 0
			//	};
			//	factions.Add(result);
			//}
			return result;
		}

		public FactionControl FindFactionControlByFaction(string factionName) {
			if(factions == null) {
				factions = new List<FactionControl>();
			}

			Faction faction;
			if (!Faction.TryParse<Faction>(factionName, out faction))
				return null;

			return FindFactionControlByFaction(faction);
		}

		public FactionControl SetFactionControlByFaction(Faction faction, int percentage = 0) {
			var fc = FindFactionControlByFaction(faction);
			if (fc == null)
			{
				fc = new FactionControl(faction, percentage);
				factions.Add(fc);
			}
			fc.percentage = percentage;
			return fc;
		}

		public bool hasInfluence(string factionName) {
			Faction faction;
			if (!Faction.TryParse<Faction>(factionName, out faction))
				return false;

			return hasInfluence(faction);
		}

		public bool hasInfluence(Faction faction)
		{
			var fc = FindFactionControlByFaction(faction.ToString());
			if (fc == null)
				return false;

			if (fc.percentage > 0)
				return true;

			return false;
		}

		public FactionControl FindHighestControl() {
			if (factions == null) {
				factions = new List<FactionControl>();
			}
			FactionControl result = factions.OrderByDescending(x => x.percentage).FirstOrDefault();
			return result;
		}

		private bool checkFlag(EMarkerTypes flag)
		{
			// Either I'm missing something or BitVector is just broken, if for example markerType is 4, then bit 2 of the 32 bits should be set and no other bits,
			// but for some reason bitvector32 tells me bits 0 & 4 are set and bit 2 is not set.....wtf
			//BitVector32 flags = new BitVector32(4);
			//return flags[(int)flag];
			return (markerType & (1 << (int)flag)) != 0;
		}

		public bool isInsurrect()
		{
			return checkFlag(EMarkerTypes.InsurrectSystem);
		}

		public bool hasOnlineEvent()
		{
			return checkFlag(EMarkerTypes.OnlineEvent);
		}

		public bool isMercTarget()
		{
			return checkFlag(EMarkerTypes.MercTarget);
		}

		public bool hasHoldTheLineEvent()
		{
			return checkFlag(EMarkerTypes.HoldTheLineEvent);
		}

		public EMarkerTypes getMarkerType()
		{
			if (markerType != 0)
			{
				if (isMercTarget())
				{
					return EMarkerTypes.MercTarget;
				}
				if (hasOnlineEvent())
				{
					return EMarkerTypes.OnlineEvent;
				}
				if (isInsurrect())
				{
					return EMarkerTypes.InsurrectSystem;
				}
				if (hasHoldTheLineEvent())
				{
					return EMarkerTypes.HoldTheLineEvent;
				}
			}

			return EMarkerTypes.NoMarker;
		}
	}
}

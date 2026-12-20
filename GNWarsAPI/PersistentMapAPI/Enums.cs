using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PersistentMapAPI
{
    public enum EMarkerTypes
    {
        NoMarker = 0,
        OnlineEvent = 1,
        InsurrectSystem = 2,
        MercTarget = 3,
        HoldTheLineEvent = 4

    }
	public enum Faction
	{
		INVALID_UNSET = 0,
		NoFaction = 1,
		Davion = 2,
		Liao = 3,
		Kurita = 4,
		Marik = 5,
		Steiner = 6,
		TaurianConcordat = 7,
		MagistracyOfCanopus = 8,
		AuriganDirectorate = 9,
		AuriganRestoration = 10,
		ComStar = 11,
		MercenaryReviewBoard = 12,
		AuriganPirates = 13,
		AuriganMercenaries = 14,
		Player1sMercUnit = 0xF,
		Player2sMercUnit = 0x10,
		Locals = 17,
		Unknown = 18,
		MagistracyCentrella = 50,
		MajestyMetals = 51,
		Nautilus = 52,
		Betrayers = 53,
		FlakJackals = 54,
		LocalsBrockwayRefugees = 55,
		SelfEmployed = 56,
		MasonsMarauders = 57,
		SteelBeast = 58,
		KellHounds = 59,
		RazorbackMercs = 60,
		HostileMercenaries = 61,
		EmeraldDawn = 62,
		SianTriumphant = 0x3F,
		ProfHorvat = 0x40,
		RedHareRegiment = 65,
		EdCorbu = 66,
		DuchyOfAndurien = 67,
		BlackCalderaDefense = 68,
		GrayDeathLegion = 69,
		HouseNakano = 70,
		SelfEmployed_Yang = 72,
		SecuritySolutionsInc = 73,
		PaladinProtectionLLC = 74,
		HouseKhulan = 75,
		Faction_Employer = 100,
		Faction_Target = 101,
		Faction_TargetsAlly = 102,
		Faction_Neutral = 103,
		Faction_Hostile = 104,
		Faction_EmployersAlly = 105,
		Owner = 1000,
		Marian = 5028,
		ClanBurrock = 5004,
		Outworld = 5030,
		Delphi = 5021,
		Hanse = 5023,
		Castile = 5001,
		ClanGhostBear = 5009,
		ClanSmokeJaguar = 5016,
		ClanCloudCobra = 5005,
		ClanNovaCat = 5014,
		Elysia = 5022,
		Oberon = 5029,
		Chainelane = 5002,
		ClanSnowRaven = 5017,
		Circinus = 5003,
		ClanGoliathScorpion = 5010,
		ClanDiamondShark = 5007,
		Lothian = 5027,
		ClanHellsHorses = 5011,
		Tortuga = 5032,
		ClanCoyote = 5006,
		ClanJadeFalcon = 5013,
		ClanSteelViper = 5019,
		JarnFolk = 5026,
		ClanIceHellion = 5012,
		Axumite = 5000,
		Illyrian = 5024,
		ClanWolf = 5020,
		ClanFireMandrill = 5008,
		ClanStarAdder = 5018,
		ClansGeneric = 5015,
		Ives = 5031,
		Rasalhague = 5033,
		Valkyrate = 5034,
    }

	public enum MissionResult
	{
		NotFinished,
		Victory,
		Defeat,
		Retreat
	}

	[Flags]
	public enum FactionRole
	{
		None = 0,
		Member = 1,
		Leader = 2,
		Council= 4,
        Ambassador = 8,
        SpecialOperative = 16,
    }

	public enum PlanetClimate
	{
		Unset = 0,
		arid, 
		desert, 
		tropical,
		water,
		rocky,
		mars,
		ice,
        arctic,
		terran,
		lunar,
	}

	// The old planetary upgrades are gone (December 19, 2026); the enum stays for the factories and blueprints, which
	// store these values as ints. Never renumber or delete a member.
	public enum PlanetUpgrades
	{
        None,
		
		// Military Upgrades (4)
		UnitGarrisonFacility,
		NavalBattery,
		MechRepairBays,
		MilitarySpaceport,
		
		// Industry Upgrades (3)
		MiningComplex,
		Foundry,
		Factory,
		
		// Economy Upgrades (2)
		TradeCenter,
		CommercialSpaceport,
		
		// Science Upgrades (2)
		University,
		ResearchLab,
		
		// Legacy/Deprecated - kept for database compatibility
		[Obsolete("Use UnitGarrisonFacility instead")]
		PlanetaryDefense,
		[Obsolete("Use UnitGarrisonFacility instead")]
		Naval_PPC_Battery,
		[Obsolete("Use UnitGarrisonFacility instead")]
		PlanetaryMilitia,
		[Obsolete("Use UnitGarrisonFacility instead")]
		MilitaryBase,
		[Obsolete("Use MechRepairBays instead")]
		MilitaryLogistics,
		[Obsolete("Use MechRepairBays instead")]
		MechMaintenanceFacility,
		[Obsolete("Use UnitGarrisonFacility instead")]
		AerospaceAirbase,
		[Obsolete("Use MilitarySpaceport instead")]
		MilitaryHLVSpaceport,
		[Obsolete("Use MechRepairBays instead")]
		MilitaryRailNetwork,
		[Obsolete("Use NavalBattery instead")]
		NavalPPC,
		[Obsolete("Use MiningComplex instead")]
		SurveyCorps,
		[Obsolete("Use MiningComplex instead")]
		MineralExtraction,
		[Obsolete("Use MiningComplex instead")]
		RareMetalMine,
		[Obsolete("Use Foundry instead")]
		AdvancedFoundry,
		[Obsolete("Use Factory instead")]
		AmmunitionFactory,
		[Obsolete("Use Factory instead")]
		AdvancedAmmunitionFactory,
		[Obsolete("Use Factory instead")]
		MechFactory,
		[Obsolete("Use Factory instead")]
		MechAssemblyLine,
		[Obsolete("Use Factory instead")]
		ComponentFactory,
		[Obsolete("Use Factory instead")]
		AdvancedComponentFactory,
		[Obsolete("Use Factory instead")]
		WeaponFactory,
		[Obsolete("Use Factory instead")]
		AdvancedWeaponFactory,
		[Obsolete("Use TradeCenter instead")]
		SmallMarket,
		[Obsolete("Use TradeCenter instead")]
		LargeMarket,
		[Obsolete("Use CommercialSpaceport instead")]
		Spaceport,
		[Obsolete("Use TradeCenter + CommercialSpaceport instead")]
		RegionalTradeHub,
		[Obsolete("Use TradeCenter instead")]
		SalvageYards,
		[Obsolete("Use TradeCenter instead")]
		ConsumerFactories,
		[Obsolete("Infrastructure category removed")]
		Infrastructure,
		[Obsolete("HPG Station removed")]
		HPGStation,
		[Obsolete("Infrastructure category removed")]
		PowerPlant,
		[Obsolete("Infrastructure category removed")]
		PavedRoads,
		[Obsolete("Infrastructure category removed")]
		RailNetwork,
		[Obsolete("Infrastructure category removed")]
		EfficientUrbanPlanning,
		[Obsolete("Infrastructure category removed")]
		Hospitals,
		[Obsolete("Infrastructure category removed")]
		FerrocreteRoads,
		[Obsolete("Infrastructure category removed")]
		FerrocreteHighway,
		[Obsolete("Use University instead")]
		PublicSchool,
		[Obsolete("Use University instead")]
		TradeSchool,
		[Obsolete("Use ResearchLab instead")]
		ResearchCenter,
		[Obsolete("Use ResearchLab instead")]
		WarScienceInstitute
    }
}

using BattleTech;
using BattleTech.Framework;
using BattleTech.Save;
using BattleTech.UI;
using Harmony;
using HBS;
using Localize;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ColourfulFlashPoints;
using ColourfulFlashPoints.Data;
using Newtonsoft.Json;
using PersistentMapAPI;

namespace PersistentMapClient
{


	[HarmonyPatch(typeof(SimGameState), "InitCompanyStats")]
	class SimGameState_InitCompanyStatsPatch
	{
		public static void Postfix(SimGameState __instance)
		{
			PersistentMapClient.setCompanyStats(__instance.CompanyStats, true);
		}
	}

	[HarmonyBefore(new string[] { "de.morphyum.MercDeployments" })]
	[HarmonyPatch(typeof(SimGameState), "Rehydrate")]
	public static class SimGameState_Rehydrate_Patch
	{
		static void Postfix(SimGameState __instance, GameInstanceSave gameInstanceSave)
		{
			try
			{
				foreach (Contract contract in __instance.GlobalContracts)
				{
					contract.Override.contractDisplayStyle = ContractDisplayStyle.BaseCampaignStory;
					int maxPriority = Mathf.FloorToInt(7 / __instance.Constants.Salvage.PrioritySalvageModifier);
					contract.Override.salvagePotential = Mathf.Min(maxPriority, Mathf.RoundToInt(contract.SalvagePotential * Fields.settings.priorityContactPayPercentage));
					contract.Override.negotiatedSalvage = 1f;
				}
				// The accepted travel contract stays on the list whenever one is held (the old flag wasn't saved, so a reload dropped it).
				if (__instance.HasTravelContract && !__instance.GlobalContracts.Contains(__instance.ActiveTravelContract))
				{
					__instance.GlobalContracts.Add(__instance.ActiveTravelContract);
				}
				MethodInfo addIgnoredTargets = AccessTools.Method(typeof(SimGameState), "AddCareerModeIgnoredContractTargets");
				FieldInfo fieldIgnoredTargets = AccessTools.Field(typeof(SimGameState), "ignoredContractTargets");
				fieldIgnoredTargets.SetValue(__instance, new List<String>());
				addIgnoredTargets.Invoke(__instance, new object[] { new List<String>() });
				//tags:
				/* FundsAddedAction = 'BtSaveEdit.FundsAdded'
	InventoryAddedAction = 'BtSaveEdit.InventoryAdded'
	InventoryDeletedAction = 'BtSaveEdit.InventoryDeleted'
	PilotChangedAction = 'BtSaveEdit.PilotChanged'
	ReputationChangedAction = 'BtSaveEdit.ReputationChanged'
	SaveCleanedAction = 'BtSaveEdit.SaveCleaned'
	StarSystemsDeletedAction = 'BtSaveEdit.StarSystemsDeleted'
	ContractsDeletedAction = 'BtSaveEdit.ContractsDeleted'
	MechsRemovedAction = 'BtSaveEdit.MechsRemoved'
	MechsAddedAction = 'BtSaveEdit.MechsAdded'
	BlackMarketChangedAction = 'BtSaveEdit.BlackMarketAccessChanged'
	CompanyTagsChangedAction = 'BtSaveEdit.CompanyTagsChanged'
	StarSystemWarpAction = 'BtSaveEdit.ChangedCurrentStarSystem'*/
				string GawUsed = "BtSaveEdit.GawUsed";
				string WiicUsed = "BtSaveEdit.WiicUsed";
				string cheater = "CheatFoundS2";
				List<string> saveedits = new List<string>() { "BtSaveEdit.FundsAdded", "BtSaveEdit.InventoryAdded", "BtSaveEdit.ReputationChanged",
					"BtSaveEdit.MechsAdded", "BtSaveEdit.DebugStatsAccessed", "BtSaveEdit.PilotChanged"};
				foreach (string cheat in saveedits)
				{
					if (__instance.CompanyStats.ContainsStatistic(cheat))
					{
						Fields.cheater = true;
						SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
						interruptQueue.QueueGenericPopup_NonImmediate("Save Edited!", "You have edited your save file in a way that disqualifies you from the war game, your missions wont be influenceing the war. All other fucntions work as normally.", true);
						break;
					}
				}
				if (__instance.CompanyStats.ContainsStatistic(cheater))
				{
					Web.setIstateBits(1 << 4);
				}

				// Say up front when this session cannot move the war. The server already refuses these results;
				// without this the player only finds out by noticing the map never changes, which reads as a
				// broken server. Nothing is blocked - the game plays normally, the missions just do not count.
				string wontCount = InstallCheck.WhyThisSessionWillNotCount();
				if (wontCount != null)
				{
					PersistentMapClient.Logger.Log($"Session will not move the war: {wontCount}");
					SimGameInterruptManager queue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
					queue.QueueGenericPopup_NonImmediate("Missions will not count",
						wontCount + "\n\nYou can play normally, but nothing you fly this session will move planetary control. "
						+ "Close the game and press Play in the GN Wars launcher to fix it.", true);
				}
				var gawTag = __instance.CompanyTags.FirstOrDefault(x => x.StartsWith("GalaxyAtWarSave"));
				if (!string.IsNullOrEmpty(gawTag))
				{
					__instance.CompanyStats.AddStatistic<int>(GawUsed, 1);
					Fields.cheater = true;
				}
				var wiccTag = __instance.CompanyTags.FirstOrDefault(x => x.StartsWith("WIIC_enabled"));
				if (!string.IsNullOrEmpty(wiccTag))
				{
					__instance.CompanyStats.AddStatistic<int>(WiicUsed, 1);
					Fields.cheater = true;
				}
				PersistentMapClient.setCompanyStats(__instance.CompanyStats, false);
				// Where this career stands, every load: covers a report that never arrived and a reloaded save
				Web.ReportAlliances(__instance);
				if (__instance.CompanyStats.ContainsStatistic(GawUsed) || __instance.CompanyStats.ContainsStatistic(WiicUsed))
				{
					Fields.cheater = true;
					SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
					interruptQueue.QueueGenericPopup_NonImmediate("Save Invalid", "This Career has been used in Offline(WIIC or GaW) mode and is not able to participate in the Online map", true);
				}

			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	// The war server follows the game's alliances, and it can only follow what it is told. A mission result
	// used to be the only thing that carried them, so a company that broke an alliance and flew nothing stayed a
	// member of the faction it had left - and kept the worlds it administered for it.
	[HarmonyPatch(typeof(SimGameState), "AddAllyFaction")]
	public static class SimGameState_AddAllyFaction_Patch
	{
		static void Postfix(SimGameState __instance)
		{
			Web.ReportAlliances(__instance);
		}
	}

	[HarmonyPatch(typeof(SimGameState), "RemoveAllyFaction")]
	public static class SimGameState_RemoveAllyFaction_Patch
	{
		static void Postfix(SimGameState __instance, FactionValue faction)
		{
			Web.ReportAlliances(__instance);
			try { PriorityContracts.Withdraw(__instance, faction); }
			catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
		}
	}

	[HarmonyPatch(typeof(SimGameState), "DeductQuarterlyFunds")]
	public static class SimGameState_DeductQuarterlyFunds_Patch
	{
		private static readonly MethodInfo SystemMaxContracts = AccessTools.Method(typeof(StarSystem), "GetSystemMaxContracts");
		private static readonly MethodInfo SetCurMaxContracts = AccessTools.Property(typeof(StarSystem), "CurMaxContracts")?.GetSetMethod(true);

		/// <summary>
		/// Every planet's contract budget back to its full count at month end, every planet, depletable ones too. The game takes
		/// one off per finished mission and gives back half a contract every 31 days, only while you are there, so the lists
		/// shrank month on month to nothing (Missions vanishing, bug #1, 2026-12-15). The Command Center rebuilds the list.
		/// </summary>
		internal static void RenewContractBudgets(SimGameState sim)
		{
			try
			{
				int renewed = 0;
				foreach (StarSystem system in sim.StarSystems)
				{
					float full = (int)SystemMaxContracts.Invoke(system, null);
					if (system.CurMaxContracts >= full) continue;
					SetCurMaxContracts.Invoke(system, new object[] { full });
					renewed++;
				}
				PersistentMapClient.Logger.Log($"Month end: contract budgets renewed on {renewed} planets");
			}
			catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
		}

		static bool Prefix(SimGameState __instance, int quarterPassed)
		{
			try
			{
				int expenditures = __instance.GetExpenditures(false);
				if (Fields.warmission)
				{
					expenditures /= 2;
				}
				__instance.AddFunds(-expenditures * quarterPassed, "SimGame_Monthly", false);
				if (!__instance.IsGameOverCondition(false))
				{
					SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
					interruptQueue.QueueFinancialReport();
				}
				__instance.RoomManager.RefreshDisplay();
				AccessTools.Method(typeof(SimGameState), "OnNewQuarterBegin")
					.Invoke(__instance, new object[] { });

				RenewContractBudgets(__instance);
				__instance.CurSystem.ResetContracts();
				return false;
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(SGDebugEventWidget), "Submit")]
	public static class SGDebugEventWidget_Submit_Patch
	{
		static void Postfix(SGDebugEventWidget __instance, SGDebugEventWidget.DebugType ___curType, SimGameState ___Sim)
		{
			try
			{
				/*public enum DebugType
		{
			All = -1,
			Insert_Event,
			Update_Tags,
			Update_Stats,
			Add_Mech,
			Add_Funds,
			Add_Pilot_Exp
		}*/
				if (___curType == SGDebugEventWidget.DebugType.Add_Funds)
				{
					___Sim.CompanyStats.AddStatistic<int>("BtSaveEdit.FundsAdded", 1);
					Fields.cheater = true;
					SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
					interruptQueue.QueueGenericPopup_NonImmediate("Save Edited!", "You have edited your save file in a way that disqualifies you from the war game, your missions wont be influenceing the war. All other fucntions work as normally.", true);

				}
				if (___curType == SGDebugEventWidget.DebugType.Add_Mech)
				{
					___Sim.CompanyStats.AddStatistic<int>("BtSaveEdit.MechsAdded", 1);
					Fields.cheater = true;
					SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(__instance);
					interruptQueue.QueueGenericPopup_NonImmediate("Save Edited!", "You have edited your save file in a way that disqualifies you from the war game, your missions wont be influenceing the war. All other fucntions work as normally.", true);

				}
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_CompleteAllContractObjectives")]
	public static class CombatDebugHUD_DEBUG_CompleteAllContractObjectives_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_KillTarget")]
	public static class CombatDebugHUD_DEBUG_KillTarget_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_KillAllEnemies")]
	public static class CombatDebugHUD_DEBUG_KillAllEnemies_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "SetGodMode")]
	public static class CombatDebugHUD_SetGodMode_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_DamageTarget")]
	public static class CombatDebugHUD_DEBUG_DamageTarget_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_CritTarget")]
	public static class CombatDebugHUD_DEBUG_CritTarget_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_ApplyInstability")]
	public static class CombatDebugHUD_DEBUG_ApplyInstability_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_KnockdownTarget")]
	public static class CombatDebugHUDDEBUG_KnockdownTarget_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(CombatDebugHUD), "DEBUG_OverheatTarget")]
	public static class CombatDebugHUD_DEBUG_OverheatTarget_Patch
	{
		static void Postfix()
		{
			try
			{
				Fields.skipmission = true;
				PersistentMapClient.incrementConsoleCount();
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(BattleTech.StarSystem), "ResetContracts")]
	public static class StarSystem_ResetContracts_Patch
	{
		static void Postfix(BattleTech.StarSystem __instance)
		{
			try
			{
				AccessTools.Field(typeof(SimGameState), "globalContracts")
					.SetValue(__instance.Sim, new List<Contract>());
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "PrepareBreadcrumb")]
	public static class SimGameState_PrepareBreadcrumb_Patch
	{
		static void Postfix(SimGameState __instance, ref Contract contract)
		{
			try
			{
				if (contract.IsPriorityContract)
				{
					Fields.warmission = true;
				}
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "AddPredefinedContract2")]
	public static class SimGameState_AddPredefinedContract_Patch
	{
		static void Postfix(SimGameState __instance, Contract __result)
		{
			try
			{
				if (Fields.warmission)
				{
					if (__result == null)
					{
						PersistentMapClient.Logger.Log("No Contract");
					}
					if (__result.Override == null)
					{
						PersistentMapClient.Logger.Log(__result.Name + " Does not have an ovveride");
					}
					if (__result.InitialContractValue == 0)
					{
						PersistentMapClient.Logger.Log(__result.Name + " Does not have an InitialContractValue");
					}
					if (__instance.Constants == null)
					{
						PersistentMapClient.Logger.Log("No Constants");
					}
					if (__instance.Constants.Salvage == null)
					{
						PersistentMapClient.Logger.Log("No Salvage Constants");
					}
					if (__instance.Constants.Salvage.PrioritySalvageModifier == 0f)
					{
						PersistentMapClient.Logger.Log("No PrioritySalvageModifier");
					}
					if (Fields.settings == null)
					{
						PersistentMapClient.Logger.Log("No Settings");
					}
					if (Fields.settings.priorityContactPayPercentage == 0f)
					{
						PersistentMapClient.Logger.Log("No priorityContactPayPercentage");
					}
					__result.SetInitialReward(Mathf.RoundToInt(__result.InitialContractValue * Fields.settings.priorityContactPayPercentage));
					int maxPriority = Mathf.FloorToInt(7 / __instance.Constants.Salvage.PrioritySalvageModifier);
					__result.Override.salvagePotential = Mathf.Min(maxPriority, Mathf.RoundToInt(__result.Override.salvagePotential * Fields.settings.priorityContactPayPercentage));
					AccessTools.Method(typeof(Contract), "set_SalvagePotential")
						.Invoke(__result, new object[] { __result.Override.salvagePotential });
					Fields.warmission = false;
				}
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(Starmap), "PopulateMap", new Type[] { typeof(SimGameState) })]
	public static class Starmap_PopulateMap_Patch
	{

		private const string UninhabitedTag = "planet_other_empty";
		private static MethodInfo methodSetOwner = AccessTools.Method(typeof(StarSystemDef), "set_OwnerValue");
		private static FieldInfo fieldSetContractEmployers = AccessTools.Field(typeof(StarSystemDef), "contractEmployerIDs");
		private static FieldInfo fieldSetContractTargets = AccessTools.Field(typeof(StarSystemDef), "contractTargetIDs");
		private static FieldInfo fieldSimGameInterruptManager = AccessTools.Field(typeof(SimGameState), "interruptQueue");

		static void Postfix(Starmap __instance, SimGameState simGame)
		{
			try
			{
				PersistentMapClient.Logger.Log("PopulateMap - Postfix called");
				PersistentMapClient.Logger.LogIfDebug($"methodSetOwner is:({methodSetOwner})");
				PersistentMapClient.Logger.LogIfDebug($"fieldSetContractEmployers is:({fieldSetContractEmployers})");
				PersistentMapClient.Logger.LogIfDebug($"fieldSetContractTargets is:({fieldSetContractTargets})");
				PersistentMapClient.Logger.LogIfDebug($"fieldSimGameInterruptManager is:({fieldSimGameInterruptManager})");
				Fields.currentMap = Web.GetStarMap();
				if (Fields.currentMap != null) Fields.currentMapAt = DateTime.UtcNow;
				if (Fields.currentMap == null)
				{
					PersistentMapClient.Logger.Log("Map not found");
					SimGameInterruptManager interruptQueue = (SimGameInterruptManager)fieldSimGameInterruptManager.GetValue(simGame);
					interruptQueue.QueueGenericPopup_NonImmediate("Connection Failure", "Map could not be downloaded", true);
					return;
				}

				ColourfulFlashPoints.Main.clearMapMarkers();
				List<string> changeNotifications = new List<string>();
				// A set, and both maps indexed by name once: this ran a search of 3,684 systems for each of 3,684 (finding C-P4).
				HashSet<StarSystem> transitiveContractUpdateTargets = new HashSet<StarSystem>();
				var gameByName = new Dictionary<string, StarSystem>();
				foreach (StarSystem s in simGame.StarSystems) if (s?.Name != null && !gameByName.ContainsKey(s.Name)) gameByName[s.Name] = s;
				var warByName = new Dictionary<string, PersistentMapAPI.Domain.StarSystem>();
				foreach (var s in Fields.currentMap.systems) if (s?.name != null && !warByName.ContainsKey(s.name)) warByName[s.name] = s;
				int ownersChanged = 0;
				bool restock = false;

				PersistentMapClient.Logger.Log($"Processing Starmap: {Fields.currentMap.systems.Count}");
				foreach (PersistentMapAPI.Domain.StarSystem system in Fields.currentMap.systems)
				{
					if (system == null)
					{
						PersistentMapClient.Logger.Log("System in map null");
						continue;
					}
					if (system.immuneFromWar)
					{
						PersistentMapClient.Logger.Log($"System is immune from war: {system.name}");
						if (!Fields.immuneFromWar.Contains(system.name))
						{
							Fields.immuneFromWar.Add(system.name);
						}
						//continue;
					}

					// Check for player activity or companies present
					bool hasCompanies = (system.companies != null && system.companies.Count > 0) || 
					                   (system.companiesPresent != null && system.companiesPresent.Count > 0);

					if (system.Players > 0 || hasCompanies)
					{
						AddActivePlayersBadgeToSystem(system);
					}

					StarSystem system2;
					gameByName.TryGetValue(system.name ?? "", out system2);
					if (system2 != null)
					{
						if (system2.Tags == null)
						{
							PersistentMapClient.Logger.Log(system2.Name + ": Has no Tags");
						}
						if (system.getMarkerType() != PersistentMapAPI.EMarkerTypes.NoMarker)
						{

							MapMarker mapMarker;
							switch (system.getMarkerType())
							{
								case PersistentMapAPI.EMarkerTypes.InsurrectSystem:
								mapMarker = new MapMarker(system2.ID, Fields.settings.InsurrectMarker);
								break;

								case PersistentMapAPI.EMarkerTypes.HoldTheLineEvent:
								mapMarker = new MapMarker(system2.ID, Fields.settings.holdTheLineMarker);
								break;

								case PersistentMapAPI.EMarkerTypes.OnlineEvent:
								default:
								mapMarker = new MapMarker(system2.ID, Fields.settings.eventMarker);
								break;

							}
							ColourfulFlashPoints.Main.addMapMarker(mapMarker);
						}
						FactionValue newOwner = FactionEnumeration.GetFactionByName(system.owner);
						FactionValue oldOwner = system2.OwnerValue;
						// Update control to the new faction
						methodSetOwner.Invoke(system2.Def, new object[] { newOwner });
						system2.Tags.Remove(Helper.GetFactionTag(oldOwner));
						system2.Tags.Add(Helper.GetFactionTag(newOwner));

						// A world a faction holds is inhabited: one captured in the war loses
						// the Uninhabited tag it has in the map files, or its stores and provisions stay shut. The game's own
						// copy of the tags is saved with the career, so only the first time counts as news for the stores.
						// ponytail: not put back if the world returns to nobody; the map files still have it if that is ever wanted
						if (newOwner != null && !newOwner.IsInvalidUnset && newOwner != FactionEnumeration.GetNoFactionValue())
						{
							system2.Def.Tags.Remove(UninhabitedTag);
							if (system2.Tags.Remove(UninhabitedTag) && system2 == simGame.CurSystem) restock = true;
						}

						// Update the contracts on the system
						fieldSetContractEmployers.SetValue(system2.Def, Helper.GetEmployees(system2, simGame, system));
						fieldSetContractTargets.SetValue(system2.Def, Helper.GetTargets(system2, simGame, system));

						// If the system is next to enemy factions, update the map to show the border
						if (Helper.IsBorder(system2, simGame) && simGame.Starmap != null)
						{
							system2.Tags.Add("planet_other_battlefield");
						}
						else
						{
							system2.Tags.Remove("planet_other_battlefield");
						}

						// If the owner changes, add a notice to the player and mark neighbors for contract updates
						if (newOwner != oldOwner)
						{
							ownersChanged++;
							changeNotifications.Add($"{newOwner.Name} forces captured {system2.Name} from {oldOwner.Name}");
							foreach (StarSystem changedSystem in simGame.Starmap.GetAvailableNeighborSystem(system2))
								transitiveContractUpdateTargets.Add(changedSystem);
						}
					}
				}

				PersistentMapClient.Logger.Log($"Starmap: {ownersChanged} world(s) changed owner, {transitiveContractUpdateTargets.Count} neighbour(s) get new contract factions");

				// For each system neighboring a system whose ownership changed, update their contracts as well
				foreach (StarSystem changedSystem in transitiveContractUpdateTargets)
				{

					// Update the contracts on these systems
					PersistentMapAPI.Domain.StarSystem system;
					warByName.TryGetValue(changedSystem.Name ?? "", out system);

					fieldSetContractEmployers.SetValue(changedSystem.Def, Helper.GetEmployees(changedSystem, simGame, system));
					fieldSetContractTargets.SetValue(changedSystem.Def, Helper.GetTargets(changedSystem, simGame, system));
				}

				if (changeNotifications.Count > 0 && !Fields.firstpass)
				{
					SimGameInterruptManager interruptQueue2 = (SimGameInterruptManager)fieldSimGameInterruptManager.GetValue(simGame);
					interruptQueue2.QueueGenericPopup_NonImmediate("War Activities", string.Join("\n", changeNotifications.ToArray()), true);
				}
				else
				{
					Fields.firstpass = false;
				}

				try
				{
					// the stores here were stocked for an empty world: stock them as on arrival
					if (restock) simGame.CurSystem.RefreshShops();
					// refresh shop because after save load the shop may reload before we know the client's id
					PersistentMapClient.shop.RefreshShop();
					PersistentMapClient.blackmarketShop.RefreshShop();

					// The faction mail is fetched by a worker and delivered on a later frame: asking for it here held the game's thread.
					LazySingletonBehavior<UnityGameInstance>.Instance.StartCoroutine(DeliverMail(simGame));
				}
				catch (System.Exception ex)
				{
					PersistentMapClient.Logger.LogError(ex);
				}
			}
			catch (Exception ex)
			{
				PersistentMapClient.Logger.LogError(ex);
			}
		}

		/// <summary>Fetches the HPG mail off the game's thread, then queues its popups on it.</summary>
		private static System.Collections.IEnumerator DeliverMail(SimGameState simGame)
		{
			PersistentMapAPI.Domain.HpgMail mail = null;
			bool done = false;
			System.Threading.ThreadPool.QueueUserWorkItem(_ => { try { mail = Web.GetHpgMail(); } finally { done = true; } });
			while (!done) yield return null;
			try
			{
				if (mail == null || simGame != UnityGameInstance.BattleTechGame.Simulation) yield break;   // the career was left meanwhile
				SimGameInterruptManager mailQueue = (SimGameInterruptManager)fieldSimGameInterruptManager.GetValue(simGame);
				if (!string.IsNullOrEmpty(mail.factionMessage) && mail.factionMessage != Fields.lastFactionMsg)
				{
					Fields.lastFactionMsg = mail.factionMessage;
					mailQueue.QueueGenericPopup_NonImmediate("Priority HPG News", mail.factionMessage, true);
				}

				bool hasRewards = false;
				foreach (PersistentMapAPI.Domain.ClientReward reward in mail.rewards)
				{
					Fields.rewards.Add(reward);
					hasRewards = true;
				}

				if (hasRewards)
				{
					mailQueue.QueueGenericPopup_NonImmediate("Package Delivery", "Commander,\n\nSomeone dropped a package off for you, advance a day to open it", true);
				}

				foreach (PersistentMapAPI.Domain.EventMessage message in mail.events)
				{
					if (!Fields.usedEvents.Contains(message.id))
					{
						Fields.usedEvents.Add(message.id);
						mailQueue.QueueGenericPopup_NonImmediate("INN News", $"{message.text}\n\nHours Remaining:{message.remaining}", true);
					}
				}
				foreach (PersistentMapAPI.Domain.EventMessage message in mail.news)
				{
					if (!Fields.usedNews.Contains(message.id))
					{
						Fields.usedNews.Add(message.id);
						mailQueue.QueueGenericPopup_NonImmediate("INN News", message.text, true);
					}
				}
			}
			catch (System.Exception ex)
			{
				PersistentMapClient.Logger.LogError(ex);
			}
		}

		// Creates the argo marker for player activity
		private static void AddActivePlayersBadgeToSystem(PersistentMapAPI.Domain.StarSystem system)
		{
			try
			{
				GameObject starObject = GameObject.Find(system.name);
				Transform playerMarker = starObject.transform.Find("StarInner");
				Transform playerMarkerUnvisited = starObject.transform.Find("StarInnerUnvisited");
				// Only one of these will actually be active for a star system at any given time
				playerMarker.localScale = new Vector3(Fields.settings.activePlayerMarkerSize, Fields.settings.activePlayerMarkerSize, Fields.settings.activePlayerMarkerSize);
				playerMarkerUnvisited.localScale = new Vector3(Fields.settings.activePlayerMarkerSize, Fields.settings.activePlayerMarkerSize, Fields.settings.activePlayerMarkerSize);
			}
			catch (Exception e)
			{
				//no clue why this would happen?
				PersistentMapClient.Logger.LogError(e);
				PersistentMapClient.Logger.Log($"Failed to add badge to system: {system.name}");
			}
		}
	}

	[HarmonyPatch(typeof(Contract), "CompleteContract")]
	public static class Contract_CompleteContract_Patch
	{
		static void Postfix(Contract __instance, BattleTech.MissionResult result)
		{
			PersistentMapClient.Logger.Log("CompleteContract");
			try
			{
				try
				{
					string json = string.Empty;
					//json = JsonConvert.SerializeObject(__instance.Override.player1Team, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					//json = JsonConvert.SerializeObject(__instance.Override.player2Team, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					//json = JsonConvert.SerializeObject(__instance.Override.employerTeam, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					//json = JsonConvert.SerializeObject(__instance.Override.employersAllyTeam, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					//json = JsonConvert.SerializeObject(__instance.Override.targetTeam, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					//json = JsonConvert.SerializeObject(__instance.Override.targetsAllyTeam, Formatting.Indented, new JsonSerializerSettings() {
					//	Error = (sender, error) => error.ErrorContext.Handled = true,
					//	MaxDepth = 1,
					//	ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					//});
					//PersistentMapClient.Logger.Log(json);
					////PersistentMapClient.Logger.Log($"{__instance.Name} {__instance.TheMissionResult} {__instance.TargetSystem} {__instance.mapName}");
					//foreach (var kvp in __instance.TeamFactionIDs)
					//{
					//	PersistentMapClient.Logger.Log($"{kvp.Key} {kvp.Value}");
					//}
					//PersistentMapClient.Logger.Log($"employerTeam.Faction: {__instance.Override.employerTeam.faction} targetTeam.FactionValue.Name: {__instance.Override.employerTeam.FactionValue.Name}");
					//PersistentMapClient.Logger.Log($"targetTeam.Faction: {__instance.Override.targetTeam.faction} targetTeam.FactionValue.Name: {__instance.Override.targetTeam.FactionValue.Name}");
				}
				catch (Exception ex)
				{
					PersistentMapClient.Logger.LogError(ex);
				}

				if (!__instance.IsFlashpointContract)
				{
					GameInstance game = LazySingletonBehavior<UnityGameInstance>.Instance.Game;
					StarSystem system = game.Simulation.StarSystems.Find(x => x.ID == __instance.TargetSystem);
					// The war map can be missing (the server was unreachable at career load). The result is still sent, or
					// waits in the outbox: this lookup used to throw here and the mission was lost without a word.
					PersistentMapAPI.Domain.StarSystem starSys = Fields.currentMap?.systems?.FirstOrDefault(x => x.name.Equals(system.Name));
					bool bypassSupportReq = Web.canBypassSupport(__instance.Override.targetTeam.FactionValue.Name, game.Simulation, starSys);
					string errorText = "No Error";
					if (game.Simulation.IsFactionAlly(__instance.Override.employerTeam.FactionValue) || bypassSupportReq)
					{
						if (Fields.cheater)
						{
							PersistentMapClient.Logger.Log("cheated save, skipping war upload");
							return;
						}
						if (Fields.skipmission)
						{
							Fields.skipmission = false;
							SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(game.Simulation);
							interruptQueue.QueueGenericPopup_NonImmediate("Invalid Mission!", "Something went wrong with your mission, result not uploaded.", true);
							return;
						}
						bool updated = false;
						// Server validates using capital data and player's allied faction from database
						foreach (StarSystem potential in game.Simulation.StarSystems)
						{
							if (true)
							{
								int planetSupport = Helper.CalculatePlanetSupport(game.Simulation, system, __instance.Override.employerTeam.FactionValue, __instance.Override.targetTeam.FactionValue);
								float num8 = (float)__instance.GetNegotiableReputationBaseValue(game.Simulation.Constants) * __instance.PercentageContractReputation;
								float num9 = Convert.ToSingle(__instance.GameContext.GetObject(GameContextObjectTagEnum.ContractBonusEmployerReputation));
								float num10 = (float)__instance.GetBaseReputationValue(game.Simulation.Constants);
								float num11 = num8 + num9 + num10;
								int repchange = Mathf.RoundToInt(num11);
								int cbills = PersistentMapClient.companyStats.GetValue<int>("Funds");
								PersistentMapClient.Logger.Log($"planetSupport: {planetSupport} repChange:{repchange} num8:{num8} num9:{num9} num10:{num10} num11:{num11} cbills:{cbills}");
								
								PersistentMapAPI.Domain.MissionResultDTO mresult = new PersistentMapAPI.Domain.MissionResultDTO
									(__instance.Override.employerTeam.faction,
									__instance.Override.targetTeam.faction,
									(PersistentMapAPI.MissionResult)(int)result,
									system.Name,
									__instance.Difficulty,
									repchange,
									planetSupport,
									PersistentMapClient.getMissionCount(),
									__instance.ContractTypeValue.Name,
									cbills,	
									Helper.GetCareerModifier(game.Simulation.DifficultySettings),
									PersistentMapClient.getConsoleCount());
								
								mresult.playerAllies = Helper.AlliedFactionNames(game.Simulation);
								Helper.CountMechsLost(mresult);

								PersistentMapAPI.Domain.MissionReceipt receipt;
								bool postSuccessfull = Web.PostMissionResult(mresult, game.Simulation.Player1sMercUnitHeraldryDef.Description.Name, true, out errorText, out receipt);
								SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(game.Simulation);
								if (!postSuccessfull)
								{
									// No receipt means the result is waiting in the outbox; a receipt means the server gave a final no
									interruptQueue.QueueGenericPopup_NonImmediate(receipt == null ? "Result Saved" : "Result Refused", errorText, true);
									Fields.canPostSalvage = false;
								}
								else
								{
									PersistentMapClient.incrementMissionCount();
									Fields.canPostSalvage = true;
									interruptQueue.QueueGenericPopup_NonImmediate(!string.IsNullOrEmpty(receipt.Title) ? receipt.Title : (receipt.WarMission ? "War Report: " : "Contract Report: ") + receipt.System, Helper.DescribeReceipt(receipt), true);
								}
								updated = true;
								break;
							}
						}
						if (!updated)
						{
							SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(game.Simulation);
							interruptQueue.QueueGenericPopup_NonImmediate("You are surrounded!", "There is no more neighbor system in your factions control, so you didnt earn any influence here.", true);
						}
					}
					else
					{
						PersistentMapAPI.Domain.MissionResultDTO mresult = new PersistentMapAPI.Domain.MissionResultDTO(
							__instance.Override.employerTeam.faction,
							__instance.Override.targetTeam.faction,
							(PersistentMapAPI.MissionResult)(int)result,
										system.Name,
										__instance.Difficulty,
										0, 
										0,
										PersistentMapClient.getMissionCount(),
										__instance.ContractTypeValue.Name,
										PersistentMapClient.companyStats.GetValue<int>("Funds"),
										Helper.GetCareerModifier(game.Simulation.DifficultySettings),
										PersistentMapClient.getConsoleCount());
						// The same list as a war result carries. Left empty, the server stored "no allies" for the company
						// whenever one of these was posted.
						mresult.playerAllies = Helper.AlliedFactionNames(game.Simulation);
						Helper.CountMechsLost(mresult);

						PersistentMapAPI.Domain.MissionReceipt receipt;
						bool postSuccessfull = Web.PostMissionResult(mresult, game.Simulation.Player1sMercUnitHeraldryDef.Description.Name, false, out errorText, out receipt);
						// Only a result that was actually sent comes back with a receipt (see Web.PostMissionResult).
						if (receipt != null && receipt.Accepted)
						{
							SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(game.Simulation);
							interruptQueue.QueueGenericPopup_NonImmediate(!string.IsNullOrEmpty(receipt.Title) ? receipt.Title : "Contract Report: " + receipt.System, Helper.DescribeReceipt(receipt), true);
						}
						else if (PriorityContracts.IsOne(__instance))
						{
							// Taken as a war contract, finished after the alliance ended. Without this the war simply never moved.
							SimGameInterruptManager interruptQueue = (SimGameInterruptManager)AccessTools.Field(typeof(SimGameState), "interruptQueue").GetValue(game.Simulation);
							interruptQueue.QueueGenericPopup_NonImmediate("Contract Report: " + system.Name,
								$"{__instance.Override.employerTeam.FactionValue.FactionDef.ShortName} is no longer your ally, so this mission was not sent to the war. You were paid as for any contract.", true);
						}
					}
				}
				return;
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(BattleTech.StarSystem), "GenerateInitialContracts")]
	public static class StarSystem_GenerateInitialContracts_Patch
	{

		static ContractGenCallback contractGenCallback = new ContractGenCallback();

		static bool Prefix(BattleTech.StarSystem __instance, Action onContractsFetched = null)
		{
			try
			{
				//PersistentMapClient.Logger.Log($"Gen Init Prefix: {__instance.Name}");
				ReflectionHelper.SetPrivateField(__instance, "contractRetrievalCallback", onContractsFetched);
				Action action = (Action)Delegate.CreateDelegate(typeof(Action), contractGenCallback, "callbackAction");

				contractGenCallback.lastSystem = __instance;
				__instance.Sim.GeneratePotentialContracts(true, action, null, true);



				return false;
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
				return false;
			}
		}
		static void Postfix(BattleTech.StarSystem __instance)
		{
			try
			{
				__instance.Sim.GlobalContracts.Clear();
				if (__instance.Sim.HasTravelContract)   // whenever one is held: the old flag wasn't saved, so a reload dropped it
				{
					__instance.Sim.GlobalContracts.Add(__instance.Sim.ActiveTravelContract);
				}

				// Which worlds get a priority contract is worked out now (cheap); building each contract runs a map search, so they
				// are built one a frame and the game keeps drawing (it froze for seconds, 2026-10-13). The contract list waits
				// for them: see StarSystem_OnInitialContractFetched_Patch.
				var jobs = new List<KeyValuePair<FactionValue, PersistentMapAPI.Domain.StarSystem>>();
				foreach (FactionValue faction in FactionEnumeration.FactionList)
				{
					if (Fields.excludedFactions.Contains(faction.Name) || !__instance.Sim.IsFactionAlly(faction, null)) continue;
					int numberOfContracts = Fields.settings.priorityContractsPerAlly;
					if (numberOfContracts <= 0) continue;
					PersistentMapClient.Logger.Log($"Looking to generate Priority contracts for faction: {faction.Name}");
					if (Fields.currentMap == null)
					{
						PersistentMapClient.Logger.Log("Star map is null, cannot make priority contracts!");
						continue;
					}
					// The ally as the war names it, parsed once rather than an enum turned to text per holder (finding C-P11).
					PersistentMapAPI.Faction warFaction;
					if (!Enum.TryParse(faction.Name, out warFaction)) continue;
					List<PersistentMapAPI.Domain.StarSystem> targets = new List<PersistentMapAPI.Domain.StarSystem>();
					foreach (PersistentMapAPI.Domain.StarSystem potentialTarget in Fields.currentMap.systems)
					{
						PersistentMapAPI.Domain.FactionControl control = potentialTarget.factions.FirstOrDefault(x => x.faction == warFaction);
						if (control != null && control.percentage < 100 && control.percentage != 0)
						{
							targets.Add(potentialTarget);
						}
					}
					if (targets.Count == 0)
					{
						PersistentMapClient.Logger.Log("Found no targets for priority contracts");
						continue;
					}
					// The war map carries each world's position, the same coordinates as the game's.
					var here = __instance.Sim.CurSystem.Position;
					targets = targets.OrderBy(x => x.Position == null ? double.MaxValue
						: Math.Sqrt(Math.Pow(x.Position.x - here.x, 2) + Math.Pow(x.Position.y - here.y, 2))).ToList();
					for (int i = 0; i < Mathf.Min(numberOfContracts, targets.Count); i++)
						jobs.Add(new KeyValuePair<FactionValue, PersistentMapAPI.Domain.StarSystem>(faction, targets[i]));
				}
				if (jobs.Count > 0)
				{
					PriorityContracts.Running++;
					LazySingletonBehavior<UnityGameInstance>.Instance.StartCoroutine(PriorityContracts.Build(__instance, jobs));
				}
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	/// <summary>The priority contracts of one contract generation, built one a frame.</summary>
	public static class PriorityContracts
	{
		/// <summary>Generations still building priority contracts; the contract list waits while this is above zero.</summary>
		public static int Running;

		/// <summary>A contract made by Make below: the only ones in the career drawn in the story style.</summary>
		public static bool IsOne(Contract contract)
		{
			return contract?.Override != null && !contract.IsFlashpointContract
				&& contract.Override.contractDisplayStyle == ContractDisplayStyle.BaseCampaignStory;
		}

		/// <summary>
		/// The alliance with this faction has ended: its Priority Contracts leave the list. Left there, they read as
		/// war contracts and paid as ordinary ones. A new ally's appear when the system's contracts are next made.
		/// </summary>
		public static void Withdraw(SimGameState sim, FactionValue faction)
		{
			if (sim?.GlobalContracts == null || faction == null) return;
			int gone = sim.GlobalContracts.RemoveAll(c => IsOne(c) && c != sim.ActiveTravelContract
				&& c.Override.employerTeam?.FactionValue?.Name == faction.Name);
			if (gone > 0) PersistentMapClient.Logger.Log($"Withdrew {gone} Priority Contract(s) for {faction.Name}: the alliance has ended");
		}

		public static System.Collections.IEnumerator Build(BattleTech.StarSystem system, List<KeyValuePair<FactionValue, PersistentMapAPI.Domain.StarSystem>> jobs)
		{
			foreach (var job in jobs)
			{
				try { Make(system, job.Key, job.Value); }
				catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
				yield return null;
			}
			Running = Math.Max(0, Running - 1);
		}

		static void Make(BattleTech.StarSystem __instance, FactionValue faction, PersistentMapAPI.Domain.StarSystem targetData)
		{
			StarSystem realSystem = __instance.Sim.StarSystems.FirstOrDefault(x => x.Name.Equals(targetData.name));
			if (realSystem == null) return;
			FactionValue target = realSystem.OwnerValue;
			if (faction == target || Fields.excludedFactions.Contains(target.Name))
			{
				List<PersistentMapAPI.Domain.FactionControl> ownerlist = targetData.factions.OrderByDescending(x => x.percentage).ToList();
				if (ownerlist.Count > 1)
				{
					// if an excluded faction owns the world, its probably abandoned
					target = FactionEnumeration.GetFactionByName(ownerlist[1].faction.ToString());
					if (Fields.excludedFactions.Contains(target.Name) || __instance.Sim.IsFactionAlly(target, null))
					{
						target = FactionEnumeration.GetFactionByName("Locals");
					}
				}
				else
				{
					target = FactionEnumeration.GetAuriganPiratesFactionValue();
				}
			}
			FactionValue possibleThird = FactionEnumeration.GetAuriganPiratesFactionValue();
			foreach (PersistentMapAPI.Domain.FactionControl control in targetData.factions.OrderByDescending(x => x.percentage))
			{
				if (control.Name != faction.Name && control.Name != target.Name)
				{
					possibleThird = FactionEnumeration.GetFactionByName(control.Name);
					break;
				}
			}
			Contract contract = Helper.GetNewWarContract(__instance.Sim, realSystem.Def.GetDifficulty(__instance.Sim.SimGameMode), faction, target, possibleThird, realSystem);
			if (contract == null)
			{
				PersistentMapClient.Logger.Log("Priority contract is null");
				return;
			}
			contract.Override.contractDisplayStyle = ContractDisplayStyle.BaseCampaignStory;
			contract.SetInitialReward(Mathf.RoundToInt(contract.InitialContractValue * Fields.settings.priorityContactPayPercentage));
			int maxPriority = Mathf.FloorToInt(7 / __instance.Sim.Constants.Salvage.PrioritySalvageModifier);
			contract.Override.salvagePotential = Mathf.Min(maxPriority, Mathf.RoundToInt(contract.Override.salvagePotential * Fields.settings.priorityContactPayPercentage));
			contract.Override.negotiatedSalvage = 1f;
			__instance.Sim.GlobalContracts.Add(contract);
			PersistentMapClient.Logger.Log($"Generated Priority Contract on {realSystem.Name}, targeting: {target.Name}");
		}
	}

	[HarmonyPatch(typeof(SimGameState), "CreateTravelContract")]
	public static class SimGameState_CreateTravelContract_Patch
	{
		static void Prefix(ref FactionValue employer, ref FactionValue target, ref FactionValue targetsAlly, ref FactionValue employersAlly, ref FactionValue neutralToAll, ref FactionValue hostileToAll)
		{
			try
			{
				if (Fields.prioGen)
				{
					//PersistentMapClient.Logger.Log($"CTC Prio!");
					employer = Fields.prioEmployer;
					employersAlly = Fields.prioEmployer;
					target = Fields.prioTarget;
					targetsAlly = Fields.prioTarget;
					if (hostileToAll != FactionEnumeration.GetInvalidUnsetFactionValue())
					{
						hostileToAll = Fields.prioThird;
					}
				}
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "PrepContract")]
	public static class SimGameState_PrepContract_Patch
	{
		static void Prefix(SimGameState __instance, ref FactionValue employer, ref FactionValue employersAlly, ref FactionValue target, ref FactionValue targetsAlly, ref FactionValue NeutralToAll, ref FactionValue HostileToAll, ref BattleTech.StarSystem system)
		{
			try
			{
				if (Fields.prioGen)
				{
					//PersistentMapClient.Logger.Log($"Prep Prio!");
					employer = Fields.prioEmployer;
					employersAlly = Fields.prioEmployer;
					target = Fields.prioTarget;
					targetsAlly = Fields.prioTarget;
					if (HostileToAll != FactionEnumeration.GetInvalidUnsetFactionValue())
					{
						HostileToAll = Fields.prioThird;
					}
				}
				else if (Web.canBypassSupport(employer) && !Web.canBypassSupport(target))
				{
					PersistentMapClient.Logger.Log($"Employer is event faction, target is not, swapping: {employer}, {target}");
					FactionValue temp = employer;
					employer = target;
					target = temp;
				}
				else if (Fields.settings.enableAltContractGen && Web.isAllied(__instance))
				{
					string systemName = system.Name;
					PersistentMapAPI.Domain.StarSystem PmSystem = Fields.currentMap.systems.FirstOrDefault(x => x.name.Equals(systemName));
					if (!__instance.IsFactionAlly(employer) && PmSystem != null
															&& PmSystem.hasInfluence(employer.Name)
															&& !Fields.settings.cannotBeTarget.Contains(employer.Name))
					{
						FactionValue temp = FactionEnumeration.GetNoFactionValue();
						foreach (FactionValue faction in FactionEnumeration.FactionList)
						{
							if (!Fields.excludedFactions.Contains(faction.Name))
							{
								if (__instance.IsFactionAlly(faction, null))
								{
									temp = faction;
									break;
								}
							}
						}

						if (system.Def.ContractEmployerIDList.Contains(temp.Name) &&
							temp != FactionEnumeration.GetNoFactionValue()
							&& employer != FactionEnumeration.GetNoFactionValue())
						{
							System.Random random = new System.Random();
							int roll = random.Next(1, 101);
							if (roll < Fields.settings.chanceToFlipEmployer)
							{
								PersistentMapClient.Logger.Log($"Roll Success: swapping: {employer}, {target} -> {temp}, {employer}");
								target = employer;
								employer = temp;
							}
						}
					}
				}
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "CreateBreakContractWarning")]
	public static class SimGameState_CreateBreakContractWarning_Patch
	{
		static bool Prefix(SimGameState __instance, Action continueAction, Action cancelAction)
		{
			try
			{
				if (__instance.ActiveTravelContract == null)
				{
					return false;
				}
				string primaryButtonText = Strings.T("Confirm");
				string message = Strings.T("Commander, we're locked into our existing contract already. We can't take another one without seeing this one through first. We've got enough problems with people shooting us already, let's not add lawyers to the mix.");
				PauseNotification.Show("CONTRACT VIOLATION", message, __instance.GetCrewPortrait(SimGameCrew.Crew_Darius), string.Empty, true, cancelAction, primaryButtonText, null, null);
				return false;
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
				return false;
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "OnDayPassed")]
	class SimGameState_OnDayPassed
	{
		public static void Postfix(SimGameState __instance)
		{
			if (Fields.rewards.Count() > 0)
			{
				SimGameInterruptManager mailQueue = __instance.InterruptQueue;

				PersistentMapAPI.Domain.ClientReward reward = Fields.rewards[0];
				try
				{
					mailQueue.QueueGenericPopup_NonImmediate("War Reward", reward.rewardText, true);
					if (reward.cbills != 0)
					{
						__instance.AddFunds(reward.cbills, null, true);
					}
					if (!string.IsNullOrEmpty(reward.csvData))
					{
						MemoryStream stream = new MemoryStream();
						stream.Write(Encoding.UTF8.GetBytes(reward.csvData), 0, reward.csvData.Length);
						stream.Seek(0, SeekOrigin.Begin);
						CSVReader reader = new CSVReader(stream);
						ItemCollectionDef testCollection = new ItemCollectionDef();
						testCollection.FromCSV(reader);
						PersistentMapClient.Logger.Log($"Collection Entries: {testCollection.Entries.Count()}, weight override: {testCollection.HasWeightOverride}");
						foreach (ItemCollectionDef.Entry entry in testCollection.Entries)
						{
							PersistentMapClient.Logger.Log($"Entry Type: {entry.Type}");
						}
						stream.Dispose();
						FactionRewardPopup rewardPopup = new FactionRewardPopup(testCollection);
						rewardPopup.choices = reward.choices;
						mailQueue.AddInterrupt((SimGameInterruptManager.Entry)rewardPopup, true);
					}
				}
				catch (Exception e)
				{
					PersistentMapClient.Logger.LogError(e);
				}
				Fields.rewards.RemoveAt(0);
			}
		}
	}

	[HarmonyPatch(typeof(SimGameState), "_OnAttachUXComplete")]
	class SimGameState_OnAttachUXComplete
	{
		public static void Postfix(SimGameState __instance)
		{
			__instance.InterruptQueue.DisplayIfAvailable();
			// A save loaded in a system never passes SetCurrentSystem, so its contracts are made here instead (2026-10-13)
			try
			{
				if (__instance.CurSystem != null)
					LazySingletonBehavior<UnityGameInstance>.Instance.StartCoroutine(ContractPrefetch.Start(__instance, __instance.CurSystem));
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
			}
		}
	}
}

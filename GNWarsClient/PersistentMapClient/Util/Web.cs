using BattleTech;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using PersistentMapAPI.Domain;
using ShopItemType = PersistentMapAPI.Domain.ShopItemType;

namespace PersistentMapClient {
	public static class Web {



		private enum WarService {
			GetFactionShop,
			GetStarMap,
			PostBuyItems,
			PostBuySystemItems,
			PostMissionResult,
			PostSalvage,
			PostSoldItems,
			GetServerSettings,
			GetBlackMarket,
			PostBuyBlackMarketItem,
			GetHpgMail,
			PostNonWarResult,
			GetSystemShopRestockTime,
			PostAlliances
		}

		private static PersistentMapAPI.Domain.ServerSettings serverSettings = new PersistentMapAPI.Domain.ServerSettings();
		private static DateTime nextRefresh = DateTime.UtcNow;

		// ------------------------------------------------------------------ how long the game may be held up
		//
		// Every call here runs on the thread that called it, and that is the game's own thread: the store screen,
		// the planet panel and the star map all wait for the answer before they draw. So the timeout is not a
		// networking detail, it is how long BattleTech is allowed to stop responding.
		//
		// Three of these requests used to be built by hand and set no timeout at all, which meant the framework
		// default of 100 seconds. Opening a store while the server was unreachable froze the game for a minute and
		// a half, and then did it again on the next click.

		/// <summary>A read the game is waiting on to draw something. Short, because a stall here is a frozen game.</summary>
		private const int ReadTimeoutMs = 5000;

		/// <summary>A result being sent. Longer: it matters that it lands, and the outbox retries if it does not.</summary>
		private const int PostTimeoutMs = 20000;

		// ------------------------------------------------------------------ giving up on a server that is not there
		//
		// Without this, an unreachable server costs a full timeout every single time the player opens anything. The
		// first few failures are worth waiting for - a server restarting, a moment of bad wifi - but after that the
		// answer is known, and guessing it instantly is far better than freezing to rediscover it.

		private const int FailuresBeforePausing = 3;
		private static readonly TimeSpan PauseAfterFailures = TimeSpan.FromSeconds(60);
		private static int _consecutiveFailures;
		private static DateTime _pausedUntilUtc = DateTime.MinValue;

		/// <summary>
		/// True when the server has stopped answering and we are waiting before trying again. Reads ask first and
		/// return nothing rather than stall; posts ignore it, because a mission result is worth waiting for and the
		/// outbox holds it either way.
		/// </summary>
		private static bool ServerIsUnreachable
		{
			get { return DateTime.UtcNow < _pausedUntilUtc; }
		}

		private static void RecordSuccess()
		{
			_consecutiveFailures = 0;
			_pausedUntilUtc = DateTime.MinValue;
		}

		private static void RecordFailure(string what)
		{
			_consecutiveFailures++;
			if (_consecutiveFailures < FailuresBeforePausing) return;
			_pausedUntilUtc = DateTime.UtcNow.Add(PauseAfterFailures);
			PersistentMapClient.Logger.Log($"{what} failed {_consecutiveFailures} times in a row; not calling the war server " +
				$"for {PauseAfterFailures.TotalSeconds:F0}s so the game stops waiting on it.");
		}

		/// <summary>
		/// A GET the caller is blocking on, with the timeout and the give-up rule applied in one place. Returns the
		/// response body, or null when the server could not be reached - never throws at the caller.
		/// </summary>
		private static string BlockingGet(string url, string what)
		{
			if (ServerIsUnreachable)
			{
				PersistentMapClient.Logger.Log($"{what}: skipped, the war server is not answering just now.");
				return null;
			}

			try
			{
				HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
				request.Method = "GET";
				request.ContentType = "application/json";
				request.Timeout = ReadTimeoutMs;
				request.ReadWriteTimeout = ReadTimeoutMs;
				request.AutomaticDecompression = DecompressionMethods.GZip;

				using (HttpWebResponse response = request.GetResponse() as HttpWebResponse)
				using (Stream responseStream = response.GetResponseStream())
				using (StreamReader reader = new StreamReader(responseStream))
				{
					string body = reader.ReadToEnd();
					RecordSuccess();
					return body;
				}
			}
			catch (Exception ex)
			{
				RecordFailure(what);
				PersistentMapClient.Logger.LogError(ex);
				return null;
			}
		}

		// unused for now but might be useful for the future
		public static uint iState = 0;

		public static void setIstateBits(uint bits)
		{
			iState = iState | bits;
		}

		public static bool CanPostSoldItems()
		{
			RefreshServerSettings();
			PersistentMapClient.Logger.Log($"Can Post Sold {serverSettings.CanPostSoldItems}");
			return serverSettings.CanPostSoldItems;
		}

		/// <summary>
		/// Whether the server is taking part in the economy at all - the factory shop and the production it shows.
		///
		/// Closed by default, and it stays closed if the server cannot be reached, because the read side of a shop
		/// works independently of the side that records a purchase. Offering a shop we cannot complete a sale
		/// through is worse than not offering one: the player spends the money and receives nothing.
		/// </summary>
		/// <summary>The server lists this install as exempt from the launcher check (its missions count anyway).</summary>
		public static bool InstallCheckWaived()
		{
			RefreshServerSettings();
			return serverSettings.InstallCheckWaived;
		}

		public static bool EconomyEnabled()
		{
			RefreshServerSettings();
			return serverSettings.EconomyEnabled;
		}

		public static bool canBypassSupport(FactionValue faction)
		{
			RefreshServerSettings();
			return serverSettings.SupportBypass.Contains(faction.Name);

		}

		public static bool BlackMarketAvailable(SimGameState sim, FactionValue faction)
		{
			RefreshServerSettings();
			if(!isAllied(sim))
			{
				return false;
			}
			if (serverSettings.GetsAllShops)
			{
				return true;
			}
			return !sim.IsFactionAlly(faction) && serverSettings.BlackMarketAvailable;
		}
		
		public static bool FactionMarketAvailable(SimGameState sim, FactionValue faction)
		{
			RefreshServerSettings();
			if(!isAllied(sim))
			{
				return false;
			}
			if (serverSettings.GetsAllShops)
			{
				return true;
			}
			return sim.IsFactionAlly(faction) && serverSettings.FactionMarketAvailable;
		}

		public static bool isEventFaction(string faction)
		{
			return serverSettings.SupportBypass.Contains(faction);
		}

		public static bool isAllied(SimGameState sim)
		{
			foreach(FactionValue faction in FactionEnumeration.FactionList)
			{
				if(sim.IsFactionAlly(faction))
				{
					return true;
				}
			}

			return false;
		}

		public static bool canBypassSupport(string opfor, SimGameState sim, PersistentMapAPI.Domain.StarSystem system)
		{
			RefreshServerSettings();
			if (!isAllied(sim))
			{
				PersistentMapClient.Logger.Log($"No Allies, cannot bypass gain!");
				return false;
			}
			bool ret = serverSettings.SupportBypass.Contains(opfor);
			if (system != null && system.alwaysInWar)
			{
				ret = true;
			}
			PersistentMapClient.Logger.Log($"Able to bypass gain reqs against opfor:{opfor} : {ret}, system: {system?.name}");
			return ret;
		}

		/// <summary>
		/// The settings behind every "is this shop available" gate. Cached for 15 minutes, because those gates are
		/// asked while the UI draws and each miss blocks the game.
		///
		/// A failure used to leave nextRefresh alone, so an unreachable server meant every one of those gates tried
		/// again and waited out the timeout - several stalls per screen, for as long as the server stayed down. A
		/// failure now backs off like a success does, just for less time, and the last settings we had keep being used.
		/// </summary>
		private static void RefreshServerSettings(bool force=false)
		{
			if (DateTime.UtcNow > nextRefresh || force)
			{
				if (ServerIsUnreachable) return;
				try
				{
					PersistentMapClient.Logger.Log($"----Refreshing client settings from server-------");

					HttpWebRequest request = new RequestBuilder(WarService.GetServerSettings).Build();
					PersistentMapClient.Logger.Log(request.RequestUri.ToString());

					HttpWebResponse response = request.GetResponse() as HttpWebResponse;

					using (Stream responseStream = response.GetResponseStream())
					{
						StreamReader reader = new StreamReader(responseStream);
						string msg = reader.ReadToEnd();
						serverSettings = JsonConvert.DeserializeObject<PersistentMapAPI.Domain.ServerSettings>(JsonConvert.DeserializeObject<string>(msg)); 
						
						PersistentMapClient.Logger.Log($"Can Post Sold: {serverSettings.CanPostSoldItems}");
						PersistentMapClient.Logger.Log($"Online BlackMarkets Available: {serverSettings.BlackMarketAvailable}");
						PersistentMapClient.Logger.Log($"Bypass list:");
						foreach (String fac in serverSettings.SupportBypass)
						{
							PersistentMapClient.Logger.Log($"Bypass is active for: {fac}");
						}
						PersistentMapClient.Logger.Log($"Capitals:");
						foreach (var info in serverSettings.Capitals)
						{
							PersistentMapClient.Logger.Log($"Faction: {info.Key}, {info.Value} Capital: {serverSettings.Capitals.FirstOrDefault(x => x.Key == info.Key)}");
						}
						Helper.updateCaptials(serverSettings.Capitals);
					}
					nextRefresh = DateTime.UtcNow.AddMinutes(15);
				RecordSuccess();
				}
				catch (Exception e)
				{
					// Do not come straight back: the gates that call this are asked repeatedly while a screen draws.
					nextRefresh = DateTime.UtcNow.AddMinutes(1);
					RecordFailure("GetServerSettings");
					PersistentMapClient.Logger.LogError(e);
				}
			}
		}

		// Pulls down messages from your faction, 
		public static PersistentMapAPI.Domain.HpgMail GetHpgMail()
		{
			PersistentMapClient.Logger.Log("GetHpgMail: Starting HPG Mail request...");
			try
			{
				HttpWebRequest request = new RequestBuilder(WarService.GetHpgMail).Build();
				PersistentMapClient.Logger.Log($"GetHpgMail: Making request to {request.RequestUri}");
				HttpWebResponse response = request.GetResponse() as HttpWebResponse;
				PersistentMapClient.Logger.Log($"GetHpgMail: Received response with status {response.StatusCode}");

				PersistentMapAPI.Domain.HpgMail mail = new PersistentMapAPI.Domain.HpgMail();
				using (Stream responseStream = response.GetResponseStream())
				{
					StreamReader reader = new StreamReader(responseStream);
					string jdata = reader.ReadToEnd();
					PersistentMapClient.Logger.Log($"GetHpgMail: Response data: {jdata}");
					mail = JsonConvert.DeserializeObject<PersistentMapAPI.Domain.HpgMail>(jdata);
					PersistentMapClient.Logger.Log($"GetHpgMail: Deserialized mail with factionMessage: '{mail.factionMessage}'");
				}
				return mail;
			}
			catch (Exception e)
			{
				PersistentMapClient.Logger.LogError(e);
				return new PersistentMapAPI.Domain.HpgMail();
			}
		}


		// Pulls the inventory for the specified faction
		public static List<ShopDefItem> GetShopForSystem(string systemName)
		{
		string body = BlockingGet($"{Fields.settings.ServerURL}warServices/GetShopForSystem/{systemName}", "GetShopForSystem");
		if (body == null) return new List<ShopDefItem>();

		try
		{
			var items = JsonConvert.DeserializeObject<List<ShopDefItem>>(body);
			PersistentMapClient.Logger.Log($"GetShopForSystem: {items?.Count ?? 0} item(s) for {systemName}");
			return items ?? new List<ShopDefItem>();
		}
		catch (Exception ex)
		{
			// A malformed reply is the server's fault, not an unreachable server: it does not count towards giving up.
			PersistentMapClient.Logger.LogError(ex);
			return new List<ShopDefItem>();
		}
		}


		public static List<ShopDefItem> GetShopForFaction(FactionValue faction, bool blackMarket = false)
		{
			try {
				WarService market = WarService.GetFactionShop;
				if (blackMarket)
				{
					market = WarService.GetBlackMarket;
				}
				HttpWebRequest request = new RequestBuilder(market).Faction(faction).Build();
				PersistentMapClient.Logger.Log(request.RequestUri.ToString());
				HttpWebResponse response = request.GetResponse() as HttpWebResponse;

				List<ShopDefItem> items;
				using (Stream responseStream = response.GetResponseStream()) {
					StreamReader reader = new StreamReader(responseStream);
					string itemsstring = reader.ReadToEnd();
					items = JsonConvert.DeserializeObject<List<ShopDefItem>>(itemsstring);
				}
				return items;
			}
			catch (Exception e) {
				PersistentMapClient.Logger.LogError(e);
				return null;
			}
		}

		// Get the hours until the system shop restocks
		public static double GetSystemShopRestockTime(string systemName)
		{
			string body = BlockingGet($"{Fields.settings.ServerURL}warServices/GetSystemShopRestockTime/{systemName}", "GetSystemShopRestockTime");
			if (body == null) return 0;

			try
			{
				double hours = JsonConvert.DeserializeObject<double>(body);
				PersistentMapClient.Logger.Log($"GetSystemShopRestockTime: {systemName} restocks in {hours:F1}h");
				return hours;
			}
			catch (Exception ex)
			{
				PersistentMapClient.Logger.LogError(ex);
				return 0;
			}
		}

		public static bool PostUnusedSalvage(List<SalvageDef> ___finalPotentialSalvage, FactionValue faction) {
			List<ShopItem> items = new List<ShopItem>();
			foreach (SalvageDef salvage in ___finalPotentialSalvage) {
				ShopItem item = new ShopItem();
				item.ID = salvage.Description.Id;
				item.UiName = salvage.Description.UIName;
				switch (salvage.ComponentType) {
					case ComponentType.AmmunitionBox: {
							item.Type = ShopItemType.AmmunitionBox;
							break;
						}
					case ComponentType.HeatSink: {
							item.Type = ShopItemType.HeatSink;
							break;
						}
					case ComponentType.JumpJet: {
							item.Type = ShopItemType.JumpJet;
							break;
						}
					case ComponentType.MechPart: {
							item.Type = ShopItemType.MechPart;
							break;
						}
					case ComponentType.Upgrade: {
							item.Type = ShopItemType.Upgrade;
							break;
						}
					case ComponentType.Weapon: {
							item.Type = ShopItemType.Weapon;
							break;
						}
				}
				item.Count = 1;
				items.Add(item);
			}
			if (items.Count > 0) {
				string testjson = JsonConvert.SerializeObject(items);
				HttpWebRequest request = new RequestBuilder(WarService.PostSalvage).Faction(faction).PostData(testjson).Build();
				PersistentMapClient.Logger.Log(request.RequestUri.ToString());
				HttpWebResponse response = request.GetResponse() as HttpWebResponse;
				using (Stream responseStream = response.GetResponseStream()) {
					StreamReader reader = new StreamReader(responseStream);
					string mapstring = reader.ReadToEnd();
				}
			}
			return true;
		}

		// Anything the user sells goes into faction inventory as well.
		public static bool PostSoldItems(Dictionary<string, ShopDefItem> soldItems, FactionValue faction) {
			List<ShopItem> items = new List<ShopItem>();
			foreach (ShopDefItem soldItem in soldItems.Values.ToList<ShopDefItem>())
			{
				SalvageDef salvage = new SalvageDef();
				soldItem.ToSalvageDef(ref salvage);
				if (salvage != null)
				{
					ShopItem item = new ShopItem();
					item.ID = salvage.Description.Id;
					item.UiName = salvage.Description.UIName;
					switch (salvage.ComponentType)
					{
						case ComponentType.AmmunitionBox:
							{
								item.Type = ShopItemType.AmmunitionBox;
								break;
							}
						case ComponentType.HeatSink:
							{
								item.Type = ShopItemType.HeatSink;
								break;
							}
						case ComponentType.JumpJet:
							{
								item.Type = ShopItemType.JumpJet;
								break;
							}
						case ComponentType.MechPart:
							{
								item.Type = ShopItemType.MechPart;
								break;
							}
						case ComponentType.Upgrade:
							{
								item.Type = ShopItemType.Upgrade;
								break;
							}
						case ComponentType.Weapon:
							{
								item.Type = ShopItemType.Weapon;
								break;
							}
					}
					item.Count = 1;
					items.Add(item);
				}
			}
			string testjson = JsonConvert.SerializeObject(items);
			HttpWebRequest request = new RequestBuilder(WarService.PostSoldItems).Faction(faction).PostData(testjson).Build();
			PersistentMapClient.Logger.Log(request.RequestUri.ToString());
			HttpWebResponse response = request.GetResponse() as HttpWebResponse;
			using (Stream responseStream = response.GetResponseStream())
			{
				StreamReader reader = new StreamReader(responseStream);
				string mapstring = reader.ReadToEnd();
				return true;
			}
		}

		// Send a list of items to purchase from a system shop
		public static bool PostBuySystemItems(Dictionary<string, PersistentMapAPI.Domain.PurchasedItem> sold, string systemName) {
			try {
				if (sold == null || string.IsNullOrEmpty(systemName))
				{
					PersistentMapClient.Logger.LogIfDebug("null systemName or dictionary");
					return false;
				}
				if (sold.Count() > 0)
				{
					// Build list of item IDs, repeating each ID based on quantity purchased
					List<string> itemIds = new List<string>();
					foreach (var purchase in sold.Values)
					{
						for (int i = 0; i < purchase.Count; i++)
						{
							itemIds.Add(purchase.ID);
						}
					}
					
					string testjson = JsonConvert.SerializeObject(itemIds);
					HttpWebRequest request = new RequestBuilder(WarService.PostBuySystemItems).SystemName(systemName).PostData(testjson).Build();
					PersistentMapClient.Logger.Log($"PostBuySystemItems: {request.RequestUri.ToString()} - Sending {itemIds.Count} items");
					HttpWebResponse response = request.GetResponse() as HttpWebResponse;
					using (Stream responseStream = response.GetResponseStream())
					{
						StreamReader reader = new StreamReader(responseStream);
						string result = reader.ReadToEnd();
						PersistentMapClient.Logger.Log($"PostBuySystemItems result: {result}");
						return true;
					}
				}
				else
				{
					PersistentMapClient.Logger.Log("No system shop items purchased, nothing to do");
					return true;
				}
			}
			catch (Exception e) {
				PersistentMapClient.Logger.LogError(e);
				return false;
			}
		}

		// Send a list of items to purchase from the faction store
		public static bool PostBuyItems(Dictionary<string, PersistentMapAPI.Domain.PurchasedItem> sold, FactionValue owner, bool blackMarket) {
			try {
				if (sold == null || owner == null)
				{
					PersistentMapClient.Logger.LogIfDebug("null owner or dictionary");
					return false;
				}
				if (sold.Count() > 0)
				{
					WarService market = WarService.PostBuyItems;
					if (blackMarket)
					{
						market = WarService.PostBuyBlackMarketItem;
					}
					string testjson = JsonConvert.SerializeObject(sold.Values.ToList<PersistentMapAPI.Domain.PurchasedItem>());
					HttpWebRequest request = new RequestBuilder(market).Faction(owner).PostData(testjson).Build();
					PersistentMapClient.Logger.Log(request.RequestUri.ToString());
					HttpWebResponse response = request.GetResponse() as HttpWebResponse;
					using (Stream responseStream = response.GetResponseStream())
					{
						StreamReader reader = new StreamReader(responseStream);
						string pitemString = reader.ReadToEnd();
						if (blackMarket)
						{
							PersistentMapAPI.Domain.PurchasedItem pItem;
							pItem = JsonConvert.DeserializeObject<PersistentMapAPI.Domain.PurchasedItem>(pitemString);
							PersistentMapClient.updateBMarketId(pItem.TransactionId);

						}

						return true;
					}
				}
				else
				{
					PersistentMapClient.Logger.Log("No online items purchased, nothing to do");
					return true;
				}
			}
			catch (Exception e) {
				PersistentMapClient.Logger.LogError(e);
				return false;
			}
		}

		// Fetch the current state of the starmap, and send any results waiting in the outbox
		public static PersistentMapAPI.Domain.StarMap GetStarMap() {
			// The copy fetched while the career loaded, if there is one under two minutes old; waited for if still on its way.
			var prefetch = mapPrefetch;
			mapPrefetch = null;
			PersistentMapAPI.Domain.StarMap map = null;
			if (prefetch != null && (DateTime.UtcNow - mapPrefetchAt).TotalSeconds < 120) {
				try { map = prefetch.Result; } catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
			}
			if (map == null) map = DownloadStarMap();
			if (map != null && MissionOutbox.Count > 0) {
				int delivered = MissionOutbox.Flush().Count;
				PersistentMapClient.Logger.Log($"Outbox: delivered {delivered} saved result(s), {MissionOutbox.Count} still waiting");
			}
			return map;
		}

		static System.Threading.Tasks.Task<PersistentMapAPI.Domain.StarMap> mapPrefetch;
		static DateTime mapPrefetchAt;

		/// <summary>
		/// Starts the star map download on a worker as a career loads. It was fetched on the game's thread while the
		/// career screen was built: up to 1.3 s of a frozen frame in the load profile of 1 Dec 2026.
		/// </summary>
		public static void PrefetchStarMap() {
			if (ServerIsUnreachable) return;
			mapPrefetchAt = DateTime.UtcNow;
			mapPrefetch = System.Threading.Tasks.Task.Run(() => DownloadStarMap());
		}

		static int mapRefreshing;

		/// <summary>
		/// GN Core calls this (by reflection) when its console opens on a war map more than a few minutes old: a new
		/// copy is downloaded off the main thread and replaces Fields.currentMap. The game's own star systems keep
		/// the owners of the last PopulateMap until the next one; only what the console and Command Center read moves.
		/// </summary>
		public static void RefreshStarMapInBackground() {
			if (ServerIsUnreachable || System.Threading.Interlocked.Exchange(ref mapRefreshing, 1) == 1) return;
			System.Threading.ThreadPool.QueueUserWorkItem(_ => {
				try {
					PersistentMapAPI.Domain.StarMap map = DownloadStarMap();
					if (map != null) { Fields.currentMap = map; Fields.currentMapAt = DateTime.UtcNow; }
				}
				finally { mapRefreshing = 0; }
			});
		}

		// The navigation screen waits on this before it draws, and it is the largest reply the server sends,
		// so it is the call most worth not making when the server is not there. The server settings are not
		// forced here: their 15-minute copy is seconds old at career load (finding C-P8).
		static PersistentMapAPI.Domain.StarMap DownloadStarMap() {
			if (ServerIsUnreachable) {
				PersistentMapClient.Logger.Log("GetStarMap: skipped, the war server is not answering just now.");
				return null;
			}
			try {
				HttpWebRequest request = new RequestBuilder(WarService.GetStarMap).Build();
				PersistentMapClient.Logger.Log(request.RequestUri.ToString());
				var watch = System.Diagnostics.Stopwatch.StartNew();
				HttpWebResponse response = request.GetResponse() as HttpWebResponse;
				watch.Stop();
				PersistentMapClient.Logger.Log($"GetStarMap took: {watch.ElapsedMilliseconds}ms.");
				PersistentMapAPI.Domain.StarMap map;
				using (Stream responseStream = response.GetResponseStream()) {
					StreamReader reader = new StreamReader(responseStream);
					string mapstring = reader.ReadToEnd();
					map = (PersistentMapAPI.Domain.StarMap)Newtonsoft.Json.JsonConvert.DeserializeObject(mapstring, typeof(PersistentMapAPI.Domain.StarMap));
					if (map != null)
						PersistentMapClient.Logger.Log($"GetStarMap: {map.systems.Count}");
				}
				RecordSuccess();
				return map;
			}
			catch (Exception e) {
				RecordFailure("GetStarMap");
				PersistentMapClient.Logger.LogError(e);
				return null;
			}
		}

		// Send the results of a mission to the server
		public static bool PostMissionResult(PersistentMapAPI.Domain.MissionResultDTO mresult, string companyName, bool warmission, out string errorText) {
			PersistentMapAPI.Domain.MissionReceipt receipt;
			return PostMissionResult(mresult, companyName, warmission, out errorText, out receipt);
		}

		// A war result is saved to the outbox before it is sent and leaves it only on a final answer from the server,
		// so nothing is lost to a timeout, a crash or server downtime. receipt is null when the server was not reached.
		public static bool PostMissionResult(PersistentMapAPI.Domain.MissionResultDTO mresult, string companyName, bool warmission, out string errorText, out PersistentMapAPI.Domain.MissionReceipt receipt) {
			errorText = "No Error";
			receipt = null;
			try {
				mresult.companyName = companyName;
				mresult.ClientID = Fields.settings.ClientID;
				Helper.AddExtensions(mresult);

				// Missions outside the war change nothing on the map, so they are not posted -- unless another mod has
				// attached extensions to the result, which means it has something to tell the server about this one.
				// GN Core's rank counts (Rank...) go along with a result that is posted anyway and are no reason to post one.
				if (!warmission && (mresult.Extensions == null || mresult.Extensions.TrueForAll(x => x.Key.StartsWith("Rank")))) {
					Helper.SaveMissionResult(PersistentMapClient.ModDirectory, mresult, warmission);
					PersistentMapClient.Logger.Log("Non-war mission: nothing to post");
					return true;
				}

				MissionOutbox.Add(mresult, companyName);
				// After the outbox, which gives the result its mission id and install verdict: the local copy used to be
				// written first and so carried neither.
				Helper.SaveMissionResult(PersistentMapClient.ModDirectory, mresult, warmission);

				// Older results first, so the war sees them in the order they were fought
				MissionOutbox.Flush(mresult.MissionId);
				if (MissionOutbox.Count > 1) {
					errorText = $"The war server could not be reached. Your result is saved and will be sent automatically ({MissionOutbox.Count} waiting).";
					return false;
				}

				receipt = SendMissionResult(mresult, companyName);
				if (receipt == null || (!receipt.Accepted && receipt.Retry)) {
					string why = receipt != null && !string.IsNullOrEmpty(receipt.Reason) ? receipt.Reason : "The war server could not take your result right now.";
					errorText = $"{why} It is saved and will be sent automatically ({MissionOutbox.Count} waiting).";
					receipt = null;
					return false;
				}

				MissionOutbox.Remove(mresult.MissionId);
				if (!receipt.Accepted) {
					errorText = string.IsNullOrEmpty(receipt.Reason) ? "The war server refused this result." : receipt.Reason;
					return false;
				}
				return true;
			}
			catch (Exception e) {
				PersistentMapClient.Logger.LogError(e);
				errorText = "Something went wrong saving your result. See persistent_map_client.log.";
				return false;
			}
		}

		/// <summary>
		/// How the server reads what we send it. The endpoints are WCF with WebMessageFormat.Json, so the body is
		/// parsed by DataContractJsonSerializer, which writes and expects dates as \/Date(milliseconds)\/ and fails
		/// outright on the ISO-8601 that Newtonsoft produces by default. A DateTime anywhere in the body therefore
		/// has to be written Microsoft-style or the whole request comes back 400 Bad Request.
		/// </summary>
		static readonly JsonSerializerSettings ServerWireFormat = new JsonSerializerSettings {
			DateFormatHandling = DateFormatHandling.MicrosoftDateFormat,
			DateTimeZoneHandling = DateTimeZoneHandling.Utc
		};

		/// <summary>
		/// Tells the war server which factions the company is allied with. Called when an alliance is made or
		/// broken and once at every career load, so the server hears of a change without a mission being flown
		/// and without anyone running a command; the load also resends anything that did not arrive.
		/// The list is read here, on the game's thread; the request is made on a worker so the game never waits.
		/// </summary>
		public static void ReportAlliances(SimGameState sim) {
			if (sim == null) return;
			List<string> allies = Helper.AlliedFactionNames(sim);
			System.Threading.ThreadPool.QueueUserWorkItem(_ => {
				try {
					HttpWebRequest request = new RequestBuilder(WarService.PostAlliances).PostData(JsonConvert.SerializeObject(allies)).Build();
					using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
					using (StreamReader reader = new StreamReader(response.GetResponseStream()))
						PersistentMapClient.Logger.Log($"Alliances reported ({allies.Count}): {reader.ReadToEnd()}");
				}
				catch (Exception e) {
					// A server that is down, or too old to know the route, is told again at the next career load
					PersistentMapClient.Logger.Log($"Alliance report not delivered: {e.Message}");
				}
			});
		}

		// One attempt to deliver a war result. Returns the server's receipt, or null when there was no usable answer.
		public static PersistentMapAPI.Domain.MissionReceipt SendMissionResult(PersistentMapAPI.Domain.MissionResultDTO mresult, string companyName) {
			try {
				RefreshServerSettings();
				HttpWebRequest request = new RequestBuilder(WarService.PostMissionResult).CompanyName(companyName).PostData(JsonConvert.SerializeObject(mresult, ServerWireFormat)).Build();
				PersistentMapClient.Logger.Log(request.RequestUri.ToString());

				var watch = System.Diagnostics.Stopwatch.StartNew();
				using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
				using (StreamReader reader = new StreamReader(response.GetResponseStream())) {
					string body = reader.ReadToEnd();
					PersistentMapClient.Logger.LogIfDebug($"PostMissionResult took: {watch.ElapsedMilliseconds}ms.");
					var receipt = JsonConvert.DeserializeObject<PersistentMapAPI.Domain.MissionReceipt>(body);
					if (receipt == null)
						PersistentMapClient.Logger.Log($"PostMissionResult: the server answered {response.StatusCode} with no receipt");
					return receipt;
				}
			}
			catch (Exception e) {
				// Includes timeouts and DNS failures, where there is no response object at all
				PersistentMapClient.Logger.LogError(e);
				return null;
			}
		}

		// Builder class that encapsulates all the common functions of making a request to the REST API
		private class RequestBuilder {

			private string _requestUrl;
			private string _requestMethod;
			private string _faction;
			private string _companyName;
			private string _postJSON;
			private readonly WarService _service;

			public RequestBuilder(WarService service) {
				this._service = service;
			}

			public RequestBuilder Faction(FactionValue faction) {
				_faction = faction.Name;
				return this;
			}

			public RequestBuilder SystemName(string systemName) {
				_faction = systemName; // Reuse _faction field for system name
				return this;
			}

			public RequestBuilder CompanyName(string companyName) {
				_companyName = companyName;
				return this;
			}

			public RequestBuilder PostData(string postJSON) {
				_postJSON = postJSON;
				return this;
			}

			public HttpWebRequest Build() {
				switch (_service) {
					case WarService.PostBuyItems:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Buy/{_faction}";
						_requestMethod = "POST";
						break;
					case WarService.PostBuySystemItems:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/BuySystem/{_faction}";
						_requestMethod = "POST";
						break;
					case WarService.PostMissionResult:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Mission/?CompanyName={System.Net.WebUtility.UrlEncode(_companyName)}";
						_requestMethod = "POST";
						break;
					case WarService.PostAlliances:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Alliances/";
						_requestMethod = "POST";
						break;
					case WarService.PostNonWarResult:
						_requestUrl = $"{Fields.settings.ServerURL}api/roguewarservices/warmissionupdate";
						_requestMethod = "POST";
						break;
					case WarService.PostSalvage:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Salvage/{_faction}";
						_requestMethod = "POST";
						break;
					case WarService.PostSoldItems:
						_requestUrl = $"{Fields.settings.ServerURL}api/rogueshopservices/postsolditems/{_faction}";
						_requestMethod = "POST";
						break;
					case WarService.GetFactionShop:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Shop/{_faction}";
						_requestMethod = "GET";
						break;
					case WarService.GetServerSettings:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/Util/ServerSettings/";
						_requestMethod = "GET";
						break;
					case WarService.GetBlackMarket:
						_requestUrl = $"{Fields.settings.ServerURL}api/rogueshopservices/getblackmarketshop/{_faction}";
						_requestMethod = "GET";
						break;
					case WarService.PostBuyBlackMarketItem:
						_requestUrl = $"{Fields.settings.ServerURL}api/rogueshopservices/purchasefromblackmarketshop/{_faction}";
						_requestMethod = "POST";
						break;
					case WarService.GetHpgMail:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/rogueevents/hpgmessages";
						_requestMethod = "GET";
						break;
					case WarService.GetStarMap:
					default:
						_requestUrl = $"{Fields.settings.ServerURL}warServices/StarMap/";
						_requestMethod = "GET";
						break;
				}

				HttpWebRequest request = (HttpWebRequest)WebRequest.Create(_requestUrl);
				
				request.AutomaticDecompression = DecompressionMethods.GZip;
				request.AllowAutoRedirect = true;
				request.Method = _requestMethod;
				request.ContentType = "application/json; charset=utf-8";
				// A read holds the game up while it draws, so it gets the short budget. A post is a result being
				// sent and is worth waiting for - and if it still does not land, the outbox keeps it for next time.
				request.Timeout = _postJSON != null ? PostTimeoutMs : ReadTimeoutMs;
				request.ReadWriteTimeout = request.Timeout;
				string clientId = PersistentMapClient.getClientPostId();
				
				// Fallback: If companyStats is null (early game init), use ClientID from settings
				if (string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(Fields.settings.ClientID))
				{
					clientId = Fields.settings.ClientID;
					PersistentMapClient.Logger.Log("Using fallback ClientID from settings");
				}
				
				request.Headers["X-RT-CLIENT"] =  clientId;
				request.Headers["X-RT-CLIENT-VERSION"] = PersistentMapClient.ClientVersion;
				request.Headers["X-RT-ISTATE"] = iState.ToString();
				
				// Both ids together are the player's identity, and logs get pasted into Discord: never write them out in full
				PersistentMapClient.Logger.Log($"Request headers - X-RT-CLIENT: {(clientId != null && clientId.Length > 8 ? clientId.Substring(0, 8) : clientId)}..., Version: {PersistentMapClient.ClientVersion}");				

				if (_postJSON != null) {
					// TODO: Why are we ASCII encoding instead of UTF-8?
					byte[] testarray = Encoding.UTF8.GetBytes(_postJSON);
					request.ContentLength = testarray.Length;

					Stream dataStream = request.GetRequestStream();
					dataStream.Write(testarray, 0, testarray.Length);
					dataStream.Close();
				}

				

				return request;
			}
		}
	}
}

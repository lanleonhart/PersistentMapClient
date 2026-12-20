using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace PersistentMapAPI.Domain
{
    public class CapitalInfo {
        [JsonProperty("Key")]
        public string Key { get; set; }
        [JsonProperty("Value")]
        public string Value { get; set; }
    }
    public class ServerSettings
    {
        [JsonProperty("CanPostSoldItems")]
        public bool CanPostSoldItems { get; set; } = false;
        
        [JsonProperty("SupportBypass")]
        public List<string> SupportBypass { get; set; } = new List<string>();
        
        [JsonProperty("BlackMarketAvailable")]
        public bool BlackMarketAvailable { get; set; } = false;
        
        [JsonProperty("Capitals")]
        public List<CapitalInfo> Capitals { get; set; } = new List<CapitalInfo>();
        
        [JsonProperty("CanTransmit")]
        public bool CanTransmit { get; set; } = false;
        
        [JsonProperty("GetsAllShops")]
        public bool GetsAllShops { get; set; } = false;
        
        [JsonProperty("FactionMarketAvailable")]
        public bool FactionMarketAvailable { get; set; } = false;
        
        /// <summary>
        /// Whether the war's economy is open: the factory shop on a planet, and the production it shows.
        ///
        /// False while the endpoints that record a purchase or a production job are closed pending a redesign. The
        /// read side of those shops still works, which is exactly why this exists: without it a planet shows a
        /// factory shop full of stock whose buy button cannot do anything, because the purchase would be posted to
        /// a route that is no longer there. Better to not offer it than to offer it and fail.
        /// </summary>
        [JsonProperty("EconomyEnabled")]
        public bool EconomyEnabled { get; set; } = false;

        [JsonProperty("Max_Planets_Per_Player")]
        public int Max_Planets_Per_Player { get; set; }

        /// <summary>
        /// Whether the asking install is on the server's InstallCheckExempt list, so its missions count without a fresh
        /// launcher check. Only tells the client not to warn; the server still decides each result on its own.
        /// </summary>
        [JsonProperty("InstallCheckWaived")]
        public bool InstallCheckWaived { get; set; } = false;

        /// <summary>Whether Discord /swap waits between career changes (the server's CareerSwapTimer).</summary>
        public bool CareerSwapTimer { get; set; } = true;
    }
}

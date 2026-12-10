using System;

namespace PersistentMapAPI.Domain
{
    public class UserInfo {
        public DateTime LastDataSend;
        public string lastSystemFoughtAt;
        public string companyName;
        /// <summary>GNDB.CompanyId of the poster: what the map's company entries carry instead of a name match.</summary>
        public string companyId;
        public Faction lastFactionFoughtForInWar = Faction.INVALID_UNSET;
    }
}

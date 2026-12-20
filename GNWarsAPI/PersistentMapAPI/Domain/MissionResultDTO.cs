using System;
using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    public class MissionResultDTO
    {
        public string employer;
        public string target;
        public MissionResult result;
        public string systemName;
        public int difficulty;
        public int awardedRep;
        public int planetSupport;
        public int mCount;
        public string missionType; 
        public int cbCount;
        public float cscore;
        public int ccCount;
        public string companyName;
        public string ClientID;
        public List<string> playerAllies = new List<string>();
        // Made by the client when the contract completes. The server applies a given id once, so a retry is always safe.
        public string MissionId;

        // What the launcher found when it last checked this install, and when the game started. The server uses these
        // to decide whether a result may move planetary control: see WarRules.ClassifyMission.
        public string InstallVerdict;      // "clean", "modified", or empty when the launcher was not used
        public string InstallPackVersion;
        public DateTime InstallCheckedUtc;
        public DateTime GameStartedUtc;

        // Anything another mod has to add to a result, as plain key/value pairs the server may read or ignore. The
        // client copies in every company stat named GNWars_Ext_<key> and attaches no meaning to them. A list rather
        // than a dictionary: the server reads this with DataContractJsonSerializer, which writes a dictionary as an
        // array of {Key, Value} objects, and the client writes with Newtonsoft, which writes it as one object.
        public List<MissionExtension> Extensions = new List<MissionExtension>();

        // Mechs destroyed in the fight, by side: the employer's (the player and allies) and the target's (every enemy).
        // Null from an older client, which did not count them; the HPG Frontline Report reads null as 0.
        public int? MechsLostEmployer;
        public int? MechsLostTarget;

        /// <summary>The value of one extension, or null when the result does not carry it.</summary>
        public string Extension(string key)
        {
            if (Extensions == null) return null;
            foreach (MissionExtension e in Extensions)
                if (e != null && e.Key == key) return e.Value;
            return null;
        }

        public MissionResultDTO(string employer, string target, MissionResult result, string systemName, int difficulty, int awardedRep, int planetSupport,
            int mCount = 0, string missionType = "", int cbCount = 0, float score = 0, int con = 0)
        {
            this.awardedRep = awardedRep;
            this.difficulty = difficulty;
            this.employer = employer;
            this.result = result;
            this.systemName = systemName;
            this.target = target;
            this.planetSupport = planetSupport;
            this.mCount = mCount;
            this.missionType = missionType;
            this.cbCount = cbCount;   
            this.cscore = score;
            this.ccCount = con;
        }

        public MissionResultDTO()
        {
        }
    }

    public class MissionExtension
    {
        public string Key;
        public string Value;
    }

    // old version
    //public class MissionResult {
    //    public Faction employer;
    //    public Faction target;
    //    public BattleTech.MissionResult result;
    //    public string systemName;
    //    public int difficulty;
    //    public int awardedRep;
    //    public int planetSupport;

    //    public MissionResult(Faction employer, Faction target, BattleTech.MissionResult result, string systemName, int difficulty, int awardedRep, int planetSupport) {
    //        this.awardedRep = awardedRep;
    //        this.difficulty = difficulty;
    //        this.employer = employer;
    //        this.result = result;
    //        this.systemName = systemName;
    //        this.target = target;
    //        this.planetSupport = planetSupport;
    //    }

    //    public MissionResult() {
    //    }
    //}
}

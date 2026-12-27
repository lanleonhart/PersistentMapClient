using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    /// <summary>
    /// The server's answer to a posted mission. Always returned, accepted or not, so the client never has to
    /// guess from an empty response. A repeat of the same MissionId returns the original receipt unchanged.
    /// </summary>
    public class MissionReceipt
    {
        public string MissionId;
        public bool Accepted;
        /// <summary>Why it was rejected. Empty when accepted.</summary>
        public string Reason = "";
        /// <summary>True when posting the same mission again could succeed (a server fault, not a refusal).</summary>
        public bool Retry;
        /// <summary>True when this receipt is the stored answer to an earlier post of the same mission.</summary>
        public bool Duplicate;

        public string System;
        public string Employer;
        public string Target;
        public bool Registered;
        /// <summary>When a known career or installation still counts as unregistered: why, and what to do about it.</summary>
        public string RegistrationNote = "";
        /// <summary>False when the mission was recorded and paid as ordinary contract work: the map did not move.</summary>
        public bool WarMission = true;
        /// <summary>False when the install did not match the mod pack, so the result could not move control.</summary>
        public bool Verified = true;
        public string NonWarReason = "";
        public int Gain;               // what the win was worth
        public int PointsTraded;       // what the employer actually gained
        public int FortificationLost;  // points burned off the defender's fortification
        public int EmployerBefore, EmployerAfter;
        public int TargetBefore, TargetAfter;
        public bool Flipped;
        public string OldOwner, NewOwner;
        /// <summary>The employer's planetary support as the server worked it out for this mission (WarRules.ComputeSupport). Null on older receipts.</summary>
        public int? Support;
        public int Currency;
        public List<FactionControl> Control = new List<FactionControl>();
        /// <summary>The popup's title when the server has a better one than "War Report" or "Contract Report". Old clients ignore it.</summary>
        public string Title;
        /// <summary>Extra lines for the player, shown before the rest of the report. Old clients ignore them.</summary>
        public List<string> Notes = new List<string>();
        /// <summary>A promotion or commendations this mission earned, shown at the end of the report. Null when none.</summary>
        public List<string> RankNews;

        public static MissionReceipt Reject(MissionResultDTO mission, string reason, bool retry = false)
        {
            return new MissionReceipt
            {
                MissionId = mission?.MissionId,
                Accepted = false,
                Reason = reason,
                Retry = retry,
                System = mission?.systemName,
                Employer = mission?.employer,
                Target = mission?.target
            };
        }
    }
}

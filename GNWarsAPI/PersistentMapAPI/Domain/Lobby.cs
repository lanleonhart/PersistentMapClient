using System;
using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    // Matchmaking and the ladder. Everything here is public to whoever can reach the server, so a lobby card or a
    // ladder row names a company and its faction and nothing else: no client id, no address, no Discord name.
    // A lobby is reached only through the server: joining mints a match the server knows both sides of, and that is
    // what lets a match report count without trusting either client (MatchRules).

    public static class MatchModes
    {
        public const string Coop = "coop";
        public const string Pvp = "pvp";
        public const string Solaris = "solaris";
        public static bool IsKnown(string mode) => mode == Coop || mode == Pvp || mode == Solaris;
    }

    public static class MatchStates
    {
        public const string Open = "open";           // minted at join; nobody has reported
        public const string Reported = "reported";   // one side has reported, the other has not yet
        public const string Counted = "counted";     // both agreed, or an admin ruled
        public const string Forfeit = "forfeit";     // one side left, the other wins
        public const string Void = "void";           // unconfirmed: one report, no evidence the other side left
        public const string Disputed = "disputed";   // the two reports disagree
        public const string Cancelled = "cancelled"; // never played
    }

    /// <summary>What a host sends to list its rendezvous as a lobby, and again as its heartbeat.</summary>
    public class LobbyRegisterDTO
    {
        public string Key;
        /// <summary>The rendezvous code this host holds. The server checks it was issued to this address.</summary>
        public string Code;
        public string ClientID;
        public string Company;
        public string Faction;
        public string System;
        public string Mode;
        /// <summary>"4+4" for co-op (host + guest units); "1v1", "2v2", "4v4" for a fight.</summary>
        public string Format;
        /// <summary>Weight class for 1v1 and 2v2 ("Heavy"), a tonnage cap for 4v4 ("300 t"), free text for co-op.</summary>
        public string Rules;
        public string Note;
    }

    /// <summary>A lobby as the list shows it, and as the host's heartbeat answers.</summary>
    public class LobbyCard
    {
        public int Id;
        public string Company;
        public string Faction;
        public string System;
        public string Mode;
        public string Format;
        public string Rules;
        public string Note;
        public int AgeSeconds;
        /// <summary>"open", "reserved" (somebody is on their way) or "matched" (both sides are on the relay).</summary>
        public string State;
        /// <summary>Host's view only: the company that took the lobby.</summary>
        public string Inbound;
        /// <summary>Host's view only, once taken: the match the result must be reported against.</summary>
        public string MatchId;
        public string Error;
    }

    public class LobbyJoinDTO
    {
        public string ClientID;
        public string Company;
        public string Faction;
    }

    public class LobbyJoinResult
    {
        public string MatchId;
        /// <summary>The host's rendezvous code: resolve it as an invite code once you have arrived.</summary>
        public string Code;
        public string HostSystem;
        public string HostCompany;
        public string Mode;
        public string Format;
        public string Rules;
        /// <summary>How long the lobby is held for you.</summary>
        public int ReserveMinutes;
        public string Error;
    }

    public class LobbyCancelDTO
    {
        public string ClientID;
    }

    /// <summary>One side's account of a match. The server counts a match only when both accounts agree.</summary>
    public class MatchReportDTO
    {
        public string MatchId;
        public string ClientID;
        /// <summary>"host" or "guest".</summary>
        public string Role;
        /// <summary>"host", "guest" or "draw".</summary>
        public string Winner;
        public int HostKills;
        public int GuestKills;
        public string Map;
        /// <summary>Who left before the end, "host" or "guest", as this machine saw it; empty when nobody did.</summary>
        public string Left;
        public string Note;
    }

    public class MatchReceipt
    {
        public bool Accepted;
        /// <summary>The match's state after this report (MatchStates).</summary>
        public string State;
        public string Reason;
    }

    public class MatchRecord
    {
        /// <summary>Whether the player this record was asked for hosted the match: names change, so they cannot tell (finding S-F22).</summary>
        public bool Hosted;
        public string MatchId;
        public string Mode;
        public string Format;
        public string Rules;
        public string System;
        public string Map;
        public string HostCompany;
        public string GuestCompany;
        public string HostFaction;
        public string GuestFaction;
        public string Winner;
        public int HostKills;
        public int GuestKills;
        public string State;
        public DateTime CreatedUtc;
        public DateTime DecidedUtc;
    }

    public class LeaderboardRow
    {
        public int Rank;
        /// <summary>The company's id (Decision 9): the same through renames, different for namesakes, and not its ClientID. Empty for the war's own companies.</summary>
        public string CompanyId;
        public string Company;
        public string Faction;
        public string Mode;
        public string Format;
        public int Matches;
        public int Wins;
        public int Losses;
        public int Kills;
        public int Deaths;
        /// <summary>Consecutive wins at the end of the record; 0 after a loss.</summary>
        public int Streak;
        public DateTime LastMatchUtc;
    }

    /// <summary>One company's ladder standing in every format it has fought, with its recent matches.</summary>
    public class CompanyRecord
    {
        public string Company;
        public List<LeaderboardRow> Standings = new List<LeaderboardRow>();
        public List<MatchRecord> Recent = new List<MatchRecord>();
    }
}

using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    /// <summary>The Discord bot's view of player ranks (Admin/Ranks). Empty but for Live = false until launch day.</summary>
    public class RankBoard
    {
        public bool Live;
        /// <summary>The ladder, lowest first. The Discord roles carry these names.</summary>
        public List<string> Names = new List<string>();
        /// <summary>Every registered company that is not banned; only the one asked about when a DiscordID was given.</summary>
        public List<RankEntry> Companies = new List<RankEntry>();
        /// <summary>Ready to post: the launch post, the daily report (null when nothing changed) or one company's /rank answer.</summary>
        public string Text;
    }

    public class RankEntry
    {
        public string DiscordID;
        public string RankName;
        public int Service;
    }
}

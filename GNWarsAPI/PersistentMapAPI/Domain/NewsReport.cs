using System;
using System.Collections.Generic;

namespace PersistentMapAPI.Domain
{
    /// <summary>
    /// One war report, as /news serves it: the same events /newsfeed tells as sentences, with their parts kept apart
    /// so a reader (the OBS standby scene, the bot) never has to parse the text. Public, so company names only.
    /// </summary>
    public class NewsReport
    {
        /// <summary>When the server recorded it, UTC.</summary>
        public DateTime Time;
        /// <summary>One of <see cref="NewsKind"/>.</summary>
        public string Kind;
        /// <summary>The faction the report is about: the capturer, the attacker or the defender who held. Null on a notice.</summary>
        public string Faction;
        /// <summary>The faction on the other side: who lost the world, or who was fought. "NoFaction" for an unclaimed world.</summary>
        public string Opponent;
        /// <summary>The world it happened on; null when the report names none.</summary>
        public string Planet;
        public string Company;
        /// <summary>A player's company rather than one the AutoWar runs.</summary>
        public bool IsPlayer;
        /// <summary>Who holds what on the world afterwards, largest share first; factions with nothing are left out.</summary>
        public List<NewsControl> Control = new List<NewsControl>();
        /// <summary>The sentence /newsfeed carries for the same event.</summary>
        public string Text;
    }

    public class NewsControl
    {
        public string Faction;
        public int Percent;
    }

    public static class NewsKind
    {
        public const string Capture = "Capture";        // the world changed hands
        public const string Advance = "Advance";        // an attacker won ground
        public const string Held = "Held";              // a defender pushed an attacker back
        public const string Defended = "Defended";      // a defender answered an attack from the tick before
        public const string Reinforced = "Reinforced";  // an attacker joined an assault from the tick before
        public const string Defection = "Defection";    // a company changed faction
        public const string Notice = "Notice";          // anything else the server announces
    }
}

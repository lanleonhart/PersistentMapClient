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

namespace PersistentMapAPI.Domain
{
    /// <summary>
    /// One HPG summary post, built by the server from the last 24 hours of battles and drawn by the Discord bot
    /// (HpgCards in the bot): the Daily Dispatch once a day at 12:00 UTC, the Frontline Report every 2 hours.
    /// </summary>
    public class HpgReport
    {
        public const string Dispatch = "Dispatch", Frontline = "Frontline";

        public ulong channelId;
        public bool silent;
        /// <summary><see cref="Dispatch"/> or <see cref="Frontline"/>.</summary>
        public string kind;
        /// <summary>The slot this report is for (12:00, 14:00 ...), UTC; it covers the 24 hours before it.</summary>
        public DateTime atUtc;

        // Daily Dispatch
        public List<HpgCompany> companies = new List<HpgCompany>();
        public List<HpgWorlds> worlds = new List<HpgWorlds>();
        /// <summary>The planet with the most battles; null when nothing was fought.</summary>
        public HpgPlanet hottest;

        // Frontline Report
        public List<HpgPlanet> planets = new List<HpgPlanet>();
    }

    /// <summary>A player company's last 24 hours. War Score adds up each control-moving win's control times its difficulty (1 to 10).</summary>
    public class HpgCompany
    {
        public string Name;
        public string Faction;
        /// <summary>Where it flew the most missions.</summary>
        public string MostAt;
        public int Score;
        public int Control;
        public int Missions;
        public double AvgDifficulty;
    }

    public class HpgWorlds
    {
        public string Faction;
        public int Won;
        public int Lost;
    }

    public class HpgPlanet
    {
        public string Planet;
        /// <summary>The two largest holders now, largest first; one entry when a single faction holds it all.</summary>
        public List<NewsControl> Control = new List<NewsControl>();
        public int Battles;
        /// <summary>Times it changed hands.</summary>
        public int Captures;
        /// <summary>The two sides shown, each with the Mechs it lost there (the bot shows them as lances).</summary>
        public List<HpgSide> Sides = new List<HpgSide>();
        public List<HpgCompanyPresent> Companies = new List<HpgCompanyPresent>();
    }

    public class HpgSide
    {
        public string Faction;
        public int Mechs;
    }

    public class HpgCompanyPresent
    {
        public string Name;
        public string Faction;
        public int Missions;
    }
}

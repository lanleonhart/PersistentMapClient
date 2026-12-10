using System.Text;

namespace PersistentMapAPI
{
    static public class FactionExtensions
    {
        // The raw enum name with underscores as spaces. Server logic compares this text with system.owner,
        // so it deliberately does not split CamelCase (it never did: the old loop discarded its result).
        static public string DisplayName(this Faction id)
        {
            if (id == Faction.INVALID_UNSET || id == Faction.NoFaction)
                return "None";

            return id.ToString().Replace('_', ' ');
        }
    }

    static public class PlanetUpgradeExtensions
    {
        // "MilitarySpaceport" -> "Military Spaceport". The old version inserted before the previous
        // character, which pushed the capital along forever and never returned.
        static public string DisplayName(this PlanetUpgrades id)
        {
            string s = id.ToString().Replace('_', ' ');
            var result = new StringBuilder(s.Length + 4);
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i]) && s[i - 1] != ' ' && !char.IsUpper(s[i - 1]))
                    result.Append(' ');
                result.Append(s[i]);
            }
            return result.ToString();
        }
    }
}

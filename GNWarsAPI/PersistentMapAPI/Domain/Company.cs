namespace PersistentMapAPI.Domain {
    public class Company {
        string name;
        Faction faction;
        bool isNpc;
        bool isAdministrator;

        public string Name {
            get {
                return name;
            }

            set {
                name = value;
            }
        }

        public Faction Faction {
            get {
                return faction;
            }

            set {
                faction = value;
            }
        }

        /// <summary>
        /// True for the company that stewards this planet. Decided by the server while it builds the map, where
        /// the stewardship is known, so that the map can say who the administrator is without publishing anyone's
        /// identity to every client that asks for a planet.
        ///
        /// This replaced an ID field holding the player's ClientID, which callers matched against the system's
        /// Owner_ClientID. Nothing had populated that field for a long time, so both comparisons were always
        /// false and the administrator was never recognised.
        /// </summary>
        public bool IsAdministrator {
            get {
                return isAdministrator;
            }

            set {
                isAdministrator = value;
            }
        }

        /// <summary>
        /// True for a company the war moves rather than a player's own. Set by whatever puts the company on the
        /// map, so it does not depend on what the company is called.
        /// </summary>
        public bool IsNpc {
            get {
                return isNpc;
            }

            set {
                isNpc = value;
            }
        }

        /// <summary>
        /// Whether the war runs this company. Prefer this to reading the name: NPC companies are named after
        /// their faction today ("Davion Forces [NPC-3]"), and several rules used to read allegiance and NPC-ness
        /// straight out of that string, which quietly made the name impossible to change. The name check remains
        /// only so a map saved before IsNpc existed still reads correctly.
        ///
        /// A method rather than a property so it is not written to the wire.
        /// </summary>
        /// <summary>The company's id (Decision 9): the same through renames, different for namesakes, and not its ClientID. Empty for the war's own companies.</summary>
        public string CompanyId { get; set; }

        public bool RunByTheWar() {
            return isNpc || (name != null && name.Contains(" Forces [NPC"));
        }
    }
}

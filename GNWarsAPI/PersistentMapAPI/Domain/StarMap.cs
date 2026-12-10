using BattleTech.DataObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PersistentMapAPI.Domain 
{
    public class StarMap : ICloneable {

        public List<StarSystem> systems = new List<StarSystem>();

        // The journal row of the last player mission this map includes. After a crash the server replays newer rows.
        public int lastMissionSeq;

        public StarSystem FindSystemByName(string name) {
            StarSystem result = null;
            if (systems != null && systems.Count > 0) {
                result = systems.FirstOrDefault(x => x.name.Equals(name));
            }
            return result;
        }

        public bool SetSystemPlayerOwner(string name, string newClientID)
        {
            var system = FindSystemByName(name);
            if (system != null)
            {
                system.Owner_ClientID = newClientID;
                return true;
            }

            return false;
        }

        // Do a deep clone of all members
        public object Clone() {
            return MemberwiseClone();
        }

        public List<StarSystem> GetSystemsInRange(StarSystem system, float range)
        {
            List<StarSystem> starSystems = new List<StarSystem>();

            var myPos = system.Position;
            foreach (var s in systems)
            {
                double d = StarSystem.Vector3.Distance(myPos, s.Position);
                if (d < range)
                    starSystems.Add(s);
            }

            return starSystems;
        }

    }
}

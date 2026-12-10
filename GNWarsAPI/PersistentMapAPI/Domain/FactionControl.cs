namespace PersistentMapAPI.Domain 
{
	[System.Serializable]
    public class FactionControl {
        public int percentage;
        public Faction faction;
		public string Name { get { return faction.ToString(); } }

		public FactionControl(Faction f, int p)
		{
			faction = f;
			percentage = p;
		}

		public override string ToString()
		{
			return $"{faction.DisplayName()} {percentage}%";
		}
		public string ActivePlayers;
	}
}
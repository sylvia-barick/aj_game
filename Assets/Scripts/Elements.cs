namespace RelicStack
{
    /// A real element. Coins are made of the metal real coins use. Power-up cubes are elements with a reason.
    public readonly struct Element
    {
        public readonly string Name;
        public readonly string Symbol;
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float Metallic;
        public readonly float Smoothness;

        public Element(string name, string symbol, float r, float g, float b, float metallic, float smoothness)
        {
            Name = name;
            Symbol = symbol;
            R = r;
            G = g;
            B = b;
            Metallic = metallic;
            Smoothness = smoothness;
        }
    }

    public static class Elements
    {
        public static readonly Element Gold = new Element("Gold", "Au", 1.00f, 0.76f, 0.20f, 0.9f, 0.7f);
        public static readonly Element Silver = new Element("Silver", "Ag", 0.86f, 0.87f, 0.90f, 0.9f, 0.7f);
        public static readonly Element Platinum = new Element("Platinum", "Pt", 0.80f, 0.84f, 0.88f, 0.9f, 0.7f);
        public static readonly Element Copper = new Element("Copper", "Cu", 0.85f, 0.48f, 0.28f, 0.8f, 0.5f);
        public static readonly Element Titanium = new Element("Titanium", "Ti", 0.55f, 0.58f, 0.62f, 0.7f, 0.5f);
        public static readonly Element Iron = new Element("Iron", "Fe", 0.38f, 0.40f, 0.44f, 0.7f, 0.4f);
        public static readonly Element Helium = new Element("Helium", "He", 0.70f, 0.95f, 1.00f, 0f, 0.3f);
        public static readonly Element Nitrogen = new Element("Nitrogen", "N", 0.45f, 0.75f, 1.00f, 0f, 0.3f);

        /// The metal of a coin. Jungle coins are gold, desert coins silver, ice coins platinum.
        public static Element Coin(RelicType type)
        {
            switch (type)
            {
                case RelicType.SunDisk: return Silver;
                case RelicType.Crystal: return Platinum;
                default: return Gold;
            }
        }

        /// The element a power-up cube is made of.
        public static Element Cube(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Shield: return Titanium;    // strong, light armour
                case PowerUpType.Magnet: return Iron;        // pulls things in
                case PowerUpType.Offering: return Copper;    // the metal of bribe coins
                case PowerUpType.SuperShoes: return Helium;  // lighter than air
                case PowerUpType.Freeze: return Nitrogen;    // liquid nitrogen freezes
                default: return Gold;                         // Gold Rush
            }
        }

        /// The name the player sees for the held item.
        public static string ItemName(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Shield: return "Titanium Shield";
                case PowerUpType.Magnet: return "Iron Magnet";
                case PowerUpType.Offering: return "Copper Offering";
                case PowerUpType.SuperShoes: return "Helium Shoes";
                case PowerUpType.Freeze: return "Nitrogen Freeze";
                case PowerUpType.GoldRush: return "Gold Rush";
                default: return type.ToString();
            }
        }
    }
}

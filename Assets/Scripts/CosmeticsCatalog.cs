namespace RelicStack
{
    public enum CosmeticType { Outfit, RelicSkin, Trail }
    public enum CosmeticSource { Default, Shop, Achievement }

    public sealed class CosmeticDef
    {
        public string Id;
        public string Name;
        public CosmeticType Type;
        public CosmeticSource Source;
        public int Price; // Shop items only
    }

    public static class CosmeticsCatalog
    {
        public static readonly CosmeticDef[] All =
        {
            new CosmeticDef { Id = "outfit_explorer",    Name = "Explorer",     Type = CosmeticType.Outfit,    Source = CosmeticSource.Default },
            new CosmeticDef { Id = "outfit_jungle_scout", Name = "Jungle Scout", Type = CosmeticType.Outfit,    Source = CosmeticSource.Achievement },
            new CosmeticDef { Id = "outfit_gold_trim",   Name = "Gold Trim",    Type = CosmeticType.Outfit,    Source = CosmeticSource.Achievement },
            new CosmeticDef { Id = "outfit_frost_coat",  Name = "Frost Coat",   Type = CosmeticType.Outfit,    Source = CosmeticSource.Shop, Price = 1500 },
            new CosmeticDef { Id = "relic_idol",         Name = "Classic Idol", Type = CosmeticType.RelicSkin, Source = CosmeticSource.Default },
            new CosmeticDef { Id = "relic_sun_disk",     Name = "Sun Disk",     Type = CosmeticType.RelicSkin, Source = CosmeticSource.Shop, Price = 600 },
            new CosmeticDef { Id = "relic_crystal",      Name = "Crystal",      Type = CosmeticType.RelicSkin, Source = CosmeticSource.Achievement },
            new CosmeticDef { Id = "trail_dust",         Name = "Dust Trail",   Type = CosmeticType.Trail,     Source = CosmeticSource.Achievement },
            new CosmeticDef { Id = "trail_leaf",         Name = "Leaf Trail",   Type = CosmeticType.Trail,     Source = CosmeticSource.Shop, Price = 500 },
            new CosmeticDef { Id = "trail_frost",        Name = "Frost Trail",  Type = CosmeticType.Trail,     Source = CosmeticSource.Shop, Price = 900 },
        };

        public static CosmeticDef Get(string id)
        {
            foreach (CosmeticDef c in All)
            {
                if (c.Id == id) return c;
            }
            return null;
        }
    }
}

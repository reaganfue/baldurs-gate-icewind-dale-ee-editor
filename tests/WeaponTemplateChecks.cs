using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ThreeRealms;

internal static class WeaponTemplateChecks
{
    static void Expect(ResourceCatalog catalog,HashSet<ItemInfo> choices,bool allowed,params string[] codes)
    {
        foreach(string code in codes)
        {
            var item=catalog.Find(code);
            if(item==null || !item.IsDesignWeapon || choices.Contains(item)!=allowed)
                throw new InvalidDataException(catalog.Root+" unexpected weapon template result for "+code);
        }
    }

    static void Main(string[] args)
    {
        if(args.Length==0)throw new ArgumentException("Provide installed game folders to inspect.");
        foreach(string path in args)
        {
            var game=GameProfile.All.Single(g=>g.IsValidInstall(path));
            foreach(string language in new[]{"en_US","zh_CN"}.Intersect(ResourceCatalog.Languages(path)))
            {
                var catalog=ResourceCatalog.Open(path,language);
                var choices=ItemInfo.WeaponDesignChoices(catalog.Items,game.Id);
                Expect(catalog,choices,false,"GHOUL1","GHOULT","SPSATT1","SPWATT1","SQUIRP","TROLL01","WOLFM",
                    "SGRASP20","ENMACE","FIRESEED","PLYMSTAR","GODBOW","COMPB05","COMPS01");
                Expect(catalog,choices,true,"SW1H01","BLUN02","DART01","SLNG01","SPER01","BOW05");
                if(game.Id=="BGEE")
                {
                    Expect(catalog,choices,false,"BONEDAG","SGRASP21","SGRASP32","SW1H53","SW2HD2","MARILI","DEMOSUM4","BDIMP","HGSALF","SALACOLD","SALGRICE","SALGRFIR","SKELWASU");
                    Expect(catalog,choices,true,"XBOW07","SW1H06","SW1H13","BLUN42","DAGG25");
                }
                if(game.Id=="BG2EE")
                {
                    Expect(catalog,choices,false,"SGRASP21","KILLSW01","SAHSPEAR","SAHSTAFF","SKELCLUB","AEGIS");
                    Expect(catalog,choices,true,"SW1H53","SW1H51","NPSW02","AEGIS2","REAVER","OHHPHREY","BLUN14D","BLUN14E");
                }
                if(game.Id=="IWDEE")Expect(catalog,choices,true,"GVALOR2","SLAYER");
                Console.WriteLine("{0} {1} – {2}/{3} weapon templates retained",game.Id,language,
                    choices.Count,catalog.Items.Count(it=>it.IsDesignWeapon));
            }
        }
    }
}

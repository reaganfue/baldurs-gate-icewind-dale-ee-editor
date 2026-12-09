using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ThreeRealms
{
    public sealed class ResourceCatalog
    {
        private const ushort ItemResourceType = 0x03ed, SpellResourceType = 0x03ee;
        private const ushort IdsResourceType = 0x03f0, TableResourceType = 0x03f4;
        private static readonly HashSet<string> CharacterRuleTables = new HashSet<string>(
            new[] { "KITLIST", "HATERACE" }, StringComparer.OrdinalIgnoreCase);
        // These are the IDS table values used by creature-type effects such as #100 and #219.
        private static readonly string[] EffectCreatureTables =
            { "EA", "GENERAL", "RACE", "CLASS", "SPECIFIC", "GENDER", "ALIGN", "KIT" };
        private static readonly HashSet<string> IdentifierRuleTables = new HashSet<string>(
            EffectCreatureTables.Concat(new[] { "ANIMATE", "ALIGNMEN" }), StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> CreatureLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ANYONE", "任何對象" }, { "INANIMATE", "無生命物體" }, { "PC", "隊伍成員" },
            { "FAMILIAR", "魔寵" }, { "ALLY", "盟友" }, { "CONTROLLED", "已受控制" },
            { "CHARMED", "受魅惑" }, { "REALLYCHARMED", "完全受魅惑" },
            { "GOODCUTOFF", "所有友善對象" }, { "NOTGOOD", "所有非友善對象" },
            { "AREAOBJECT", "區域物件" }, { "ANYTHING", "任何類型" }, { "NOTNEUTRAL", "所有非中立對象" },
            { "NOTEVIL", "所有非敵對對象" }, { "EVILCUTOFF", "所有敵對對象" }, { "ENEMY", "敵人" },
            { "GENERAL_ITEM", "一般物品" }, { "HUMANOID", "類人生物" }, { "ANIMAL", "動物" },
            { "DEAD", "已死亡" }, { "UNDEAD", "不死生物" }, { "GIANTHUMANOID", "巨型類人生物" },
            { "FROZEN", "已凍結" }, { "PLANT", "植物" }, { "MONSTER", "怪物" },
            { "HUMAN", "人類" }, { "ELF", "精靈" }, { "HALF_ELF", "半精靈" },
            { "DWARF", "矮人" }, { "HALFLING", "半身人" }, { "GNOME", "地侏" }, { "HALFORC", "半獸人" },
            { "ANKHEG", "掘地蟲" }, { "BEAR", "熊" }, { "DOG", "狗" }, { "CAT", "貓" }, { "WOLF", "狼" },
            { "GHOUL", "食屍鬼" }, { "HOBGOBLIN", "大地精" }, { "OGRE", "食人魔" }, { "SPIDER", "蜘蛛" },
            { "SKELETON", "骷髏" }, { "DEMONIC", "惡魔類" }, { "BEHOLDER", "眼魔" },
            { "MIND_FLAYER", "奪心魔" }, { "VAMPIRE", "吸血鬼" }, { "ORC", "獸人" }, { "GOBLIN", "地精" },
            { "GOLEM", "魔像" }, { "ELEMENTAL", "元素生物" }, { "DRAGON", "龍" },
            { "ZOMBIE", "殭屍" }, { "LICH", "巫妖" }, { "TROLL", "巨魔" },
            { "MAGE", "法師" }, { "FIGHTER", "戰士" }, { "CLERIC", "牧師" }, { "THIEF", "盜賊" },
            { "BARD", "吟遊詩人" }, { "PALADIN", "聖武士" }, { "DRUID", "德魯伊" }, { "RANGER", "遊俠" },
            { "SORCERER", "術士" }, { "MONK", "武僧" }, { "SHAMAN", "薩滿" },
            { "MAGE_ALL", "所有法師類" }, { "FIGHTER_ALL", "所有戰士類" }, { "CLERIC_ALL", "所有牧師類" },
            { "THIEF_ALL", "所有盜賊類" }, { "BARD_ALL", "所有吟遊詩人類" }, { "PALADIN_ALL", "所有聖武士類" },
            { "DRUID_ALL", "所有德魯伊類" }, { "RANGER_ALL", "所有遊俠類" },
            { "MALE", "男性" }, { "FEMALE", "女性" }, { "OTHER", "其他" }, { "NIETHER", "無性別" },
            { "BOTH", "兼具兩種性別" }, { "SUMMONED", "召喚生物" }, { "ILLUSIONARY", "幻象" },
            { "SUMMONED_DEMON", "召喚的惡魔" }, { "IMPRISONED_SUMMONED", "被禁錮的召喚生物" },
            { "NONE", "無" }, { "LAWFUL_GOOD", "守序善良" }, { "LAWFUL_NEUTRAL", "守序中立" },
            { "LAWFUL_EVIL", "守序邪惡" }, { "NEUTRAL_GOOD", "中立善良" }, { "NEUTRAL", "中立" },
            { "NEUTRAL_EVIL", "中立邪惡" }, { "CHAOTIC_GOOD", "混亂善良" }, { "CHAOTIC_NEUTRAL", "混亂中立" },
            { "CHAOTIC_EVIL", "混亂邪惡" }, { "MASK_GOOD", "所有善良陣營" }, { "MASK_EVIL", "所有邪惡陣營" },
            { "MASK_GENEUTRAL", "所有善惡中立陣營" }, { "MASK_LCNEUTRAL", "所有秩序中立陣營" },
            { "MASK_LAWFUL", "所有守序陣營" }, { "MASK_CHAOTIC", "所有混亂陣營" }
        };
        private const int MaxRuleBytes = 1024 * 1024;
        private const uint ResourceIndexMask = 0x3fff;
        private const int MaxItemBytes = 16 * 1024 * 1024;
        private readonly DialogTable dialog,gameDialog;
        private readonly Dictionary<string, ItemInfo> items = new Dictionary<string, ItemInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SpellInfo> spells = new Dictionary<string, SpellInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> characterRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<SpellInfo> Spells { get; private set; }
        public string Root { get; private set; }
        public string Language { get; private set; }
        public string CustomDialogPath { get; private set; }
        public List<ItemInfo> Items { get; private set; }
        public List<string> Warnings { get; private set; }
        public static ResourceCatalog Open(string install) { return new ResourceCatalog(install, null); }
        public static ResourceCatalog Open(string install,string language) { return new ResourceCatalog(install,language); }
        public string GetText(int strRef) { return dialog.GetText(strRef); }

        internal IEnumerable<KeyValuePair<int, string>> FindEffectTexts(string query, int limit)
        {
            query = (query ?? "").Trim();
            if (limit <= 0 || query.Length == 0) yield break;
            int strRef;
            if (Int32.TryParse(query.TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out strRef))
            {
                string exact = GetSearchableText(strRef);
                if (!String.IsNullOrWhiteSpace(exact)) yield return new KeyValuePair<int, string>(strRef, exact);
                yield break;
            }
            if (query.Length < 2) yield break;

            int count = Math.Max(dialog.Count, gameDialog.Count);
            for (strRef = 0; strRef < count; strRef++)
            {
                string value = GetSearchableText(strRef);
                if (value.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                yield return new KeyValuePair<int, string>(strRef, value);
                if (--limit == 0) yield break;
            }
        }

        private string GetSearchableText(int strRef)
        {
            try { return dialog.GetText(strRef); }
            catch (DecoderFallbackException)
            {
                // An unreadable row in a localization file should not break a full-table search.
                try { return gameDialog.GetText(strRef); }
                catch (DecoderFallbackException) { return ""; }
            }
        }

        internal string GetRuleTable(string code)
        {
            string value;
            return characterRules.TryGetValue(code, out value) ? value : "";
        }

        internal IEnumerable<EffectValueChoice> EffectCreatureChoices(uint table)
        {
            if (table < 2 || table - 2 >= EffectCreatureTables.Length) return Enumerable.Empty<EffectValueChoice>();
            string source = EffectCreatureTables[table - 2];
            string definitions = GetRuleTable(source);
            if (table == 8 && String.IsNullOrWhiteSpace(definitions))
            {
                source = "ALIGNMEN";
                definitions = GetRuleTable(source);
            }
            return ParseIdentifierChoices(definitions, source);
        }

        private static IEnumerable<EffectValueChoice> ParseIdentifierChoices(string definitions, string source)
        {
            var names = new Dictionary<uint, List<string>>();
            using (var reader = new StringReader(definitions))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    int comment = line.IndexOf("//", StringComparison.Ordinal);
                    if (comment >= 0) line = line.Substring(0, comment);
                    string[] fields = line.Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
                    uint id;
                    if (fields.Length != 2 || !TryIdentifierNumber(fields[0], out id)) continue;

                    List<string> aliases;
                    if (!names.TryGetValue(id, out aliases))
                    {
                        aliases = new List<string>();
                        names.Add(id, aliases);
                    }
                    string name = fields[1].Trim();
                    if (!aliases.Contains(name, StringComparer.OrdinalIgnoreCase)) aliases.Add(name);
                }
            }

            foreach (var entry in names.OrderBy(pair => pair.Key))
            {
                string label = entry.Value.Where(CreatureLabels.ContainsKey)
                    .Select(name => CreatureLabels[name]).FirstOrDefault()
                    ?? entry.Value[0].Replace('_', ' ');
                yield return new EffectValueChoice(entry.Key, label,
                    source + ".IDS  ·  " + String.Join("／", entry.Value));
            }
        }

        private static bool TryIdentifierNumber(string text, out uint id)
        {
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return UInt32.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out id);
            if (UInt32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return true;
            int signed;
            if (!Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out signed)) return false;
            id = unchecked((uint)signed);
            return true;
        }
        public static string[] Languages(string root)
        {
            if(GameProfile.IsSteamDownload(root))return new string[0];
            string langs = Path.Combine(root,"lang");
            return !Directory.Exists(langs) ? new string[0] : Directory.GetDirectories(langs).Where(path =>
                File.Exists(Path.Combine(path,"dialog.tlk"))).Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // Steam may service an installation during catalog discovery. Never deny it access.
        internal static FileStream OpenForRead(string path)
        {
            return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        }
        internal static byte[] ReadFile(string path,int limit)
        {
            using(var file=OpenForRead(path))
            using(var reader=new BinaryReader(file))
            {
                if(file.Length>limit)throw new InvalidDataException("資源檔案過大。");
                long expected=file.Length;
                byte[] data=reader.ReadBytes((int)expected);
                if(data.Length!=expected || file.Length!=expected)throw new IOException("遊戲資源正在更新。");
                return data;
            }
        }
        internal static string HomeRoot(string root)
        {
            var profile=GameProfile.All.FirstOrDefault(p=>p.IsValidInstall(root));
            if(profile==null)return null;
            string home=Path.GetDirectoryName(profile.DefaultLocalSaveRoot(root,null));
            return profile.IsKnownOtherRoot(home) ? null : home;
        }
        internal static bool HomeOverridesText(string root,string language)
        {
            string home=HomeRoot(root);
            return home!=null && File.Exists(Path.Combine(home,"lang",language,"dialog.tlk"));
        }
        public ResourceCatalog(string root,string requestedLanguage) : this(root,requestedLanguage,null) {}

        public ResourceCatalog(string root,string requestedLanguage,string customDialogPath)
        {
            Root = Path.GetFullPath(root);
            if(GameProfile.IsSteamDownload(Root))throw new InvalidDataException("Steam 下載暫存資料夾仍可能變動，請選擇遊戲正式安裝目錄。");
            if (!String.IsNullOrWhiteSpace(customDialogPath))
            {
                CustomDialogPath=Path.GetFullPath(customDialogPath);
                if(GameProfile.IsSteamDownload(CustomDialogPath))throw new InvalidDataException("請選擇已完成下載的遊戲文字表。");
            }
            var available = Languages(Root);
            Language = (requestedLanguage == null ? new[] {"zh_TW","zh_HK","zh_CN","en_US"}.Concat(available) :
                new[] {requestedLanguage}).FirstOrDefault(x => available.Contains(x, StringComparer.OrdinalIgnoreCase));
            if (Language == null) throw new InvalidDataException("找不到加強版的 lang 語系資料夾與 dialog.tlk。");
            Warnings = new List<string>();
            var containers = new List<PackedDlc>();
            try
            {
                string home=HomeRoot(Root);
                foreach (string file in PackedDlc.Find(Root,home))
                {
                    try
                    {
                        var dlc=new PackedDlc(file);
                        if(dlc.Contains("mod.key")) containers.Add(dlc);
                        else dlc.Dispose();
                    }
                    catch(Exception ex) { if(!IsResourceReadError(ex))throw;Warnings.Add(Path.GetFileName(file)+"："+ex.Message); }
                }
                string translation="lang/"+Language+"/dialog.tlk";
                var textPack=containers.LastOrDefault(c=>c.Contains(translation));
                gameDialog=home!=null && File.Exists(Path.Combine(home,translation)) ? new DialogTable(Path.Combine(home,translation)) :
                    textPack==null ? new DialogTable(Path.Combine(Root,translation)) :
                    new DialogTable(textPack.Read(translation,256*1024*1024));
                dialog=CustomDialogPath==null ? gameDialog : new DialogTable(CustomDialogPath,gameDialog);
                using (var key=OpenForRead(Path.Combine(Root,"chitin.key")))
                    LoadArchivedResources(key,OpenLocalBif,Root,Warnings);
                foreach(var dlc in containers)
                {
                    using(var key=new MemoryStream(dlc.Read("mod.key",64*1024*1024)))
                        LoadArchivedResources(key,dlc.OpenBif,dlc.FileName,Warnings);
                }
                LoadLoose(Path.Combine(Root,"override"));
                LoadLoose(Path.Combine(Root,"lang",Language,"override"));
                foreach(var dlc in containers)
                {
                    foreach(string folder in new[]{"override/","lang/"+Language+"/override/"})
                    foreach(string name in dlc.FilesUnder(folder))
                    {
                        string code=Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
                        ushort type=LooseType(Path.GetExtension(name));
                        if (!IsCatalogResource(code,type)) continue;
                        int limit=IsRuleResource(code,type) ? MaxRuleBytes : MaxItemBytes;
                        LoadLooseEntry(code,type,dlc.FileName+"/"+name,()=>dlc.Read(name,limit));
                    }
                }
                if(home!=null)
                {
                    LoadLoose(Path.Combine(home,"override"));
                    LoadLoose(Path.Combine(home,"lang",Language,"override"));
                }
            }
            finally {foreach(var pack in containers)pack.Dispose();}
            Spells = spells.Values.OrderBy(v => v.Code, StringComparer.OrdinalIgnoreCase).ToList();
            Items = items.Values.OrderBy(v => v.Code, StringComparer.OrdinalIgnoreCase).ToList();
        }
        // Generated ITMs reference strings allocated during installation in the actual
        // locale TLK. A display-only translation file may reuse that index or predate it.
        private DialogTable ItemDialog(string code)
        {
            if(CustomDialogPath==null || code.Length!=8 || !code.StartsWith("Z7",StringComparison.OrdinalIgnoreCase) ||
                !code.Skip(2).All(Uri.IsHexDigit))return dialog;
            bool generated=File.Exists(Path.Combine(Root,"TR"+code,"editor.owner")) ||
                File.Exists(Path.Combine(Root,"ThreeRealms-ItemBackups",code,"sha256.txt"));
            return generated ? gameDialog : dialog;
        }
        public ItemInfo Find(string code) { ItemInfo value; return code != null && items.TryGetValue(code,out value) ? value : null; }
        internal SpellInfo FindSpell(string code) { SpellInfo value; return code != null && spells.TryGetValue(code,out value) ? value : null; }
        private void LoadLoose(string folder)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string path in Directory.EnumerateFiles(folder))
            {
                string code=Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
                ushort type=LooseType(Path.GetExtension(path));
                if (!IsCatalogResource(code,type)) continue;
                int limit=IsRuleResource(code,type) ? MaxRuleBytes : MaxItemBytes;
                LoadLooseEntry(code,type,path,()=>ReadFile(path,limit));
            }
        }
        private static ushort LooseType(string extension)
        {
            switch (extension.ToLowerInvariant())
            {
                case ".itm": return ItemResourceType;
                case ".spl": return SpellResourceType;
                case ".ids": return IdsResourceType;
                case ".2da": return TableResourceType;
                default: return 0;
            }
        }
        private static bool IsRuleResource(string code, ushort type)
        {
            return (type == TableResourceType && CharacterRuleTables.Contains(code)) ||
                (type == IdsResourceType && IdentifierRuleTables.Contains(code));
        }
        private static bool IsCatalogResource(string code, ushort type)
        {
            return code.Length > 0 && (type == ItemResourceType || type == SpellResourceType || IsRuleResource(code,type));
        }
        private void LoadLooseEntry(string code,ushort type,string path,Func<byte[]> read)
        {
            if (code.Length>8 || code.Any(c=>c>127)) return;
            try
            {
                AddResource(code,type,read(),path,true);
            }
            catch(Exception ex)
            {
                if (!IsResourceReadError(ex)) throw;
                if (type == SpellResourceType) spells.Remove(code);
                else if (type == ItemResourceType) items.Remove(code);
                else characterRules.Remove(code);
                Warnings.Add(code+"："+ex.Message);
            }
        }
        private void AddResource(string code, ushort type, byte[] data, string path, bool isLoose)
        {
            if (type == SpellResourceType) spells[code] = new SpellInfo(code,data,dialog);
            else if (type == ItemResourceType) items[code] = new ItemInfo(code,data,path,isLoose,ItemDialog(code));
            else characterRules[code] = Encoding.UTF8.GetString(data).TrimStart('\uFEFF');
        }
        private Stream OpenLocalBif(string name)
        {
            string path=Path.GetFullPath(Path.Combine(Root,name));
            string prefix=Root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("封存檔路徑超出遊戲資料夾。");
            return OpenForRead(path);
        }
        private static uint ArchiveKey(ushort type, uint index) { return ((uint)type << 16) | index; }
        private void LoadArchivedResources(Stream keyStream,Func<string,Stream> openBif,string container,List<string> warnings)
        {
            using (var key = new BinaryReader(keyStream, Encoding.ASCII))
            {
                CheckHeader(key, "KEY V1  ");
                uint archiveCount = key.ReadUInt32();
                uint resourceCount = key.ReadUInt32();
                uint archiveTable = key.ReadUInt32();
                uint resourceTable = key.ReadUInt32();
                CheckRange(key.BaseStream, archiveTable, archiveCount * 12L);
                CheckRange(key.BaseStream, resourceTable, resourceCount * 14L);

                var groupedResources = new Dictionary<uint, List<KeyResource>>();
                key.BaseStream.Position = resourceTable;
                for (uint i = 0; i < resourceCount; i++)
                {
                    string resRef = ReadIdentifier(key.ReadBytes(8));
                    ushort type = key.ReadUInt16();
                    uint locator = key.ReadUInt32();
                    if (!IsCatalogResource(resRef,type)) continue;
                    uint archive = locator >> 20;
                    if (archive >= archiveCount)
                    {
                        warnings.Add(resRef + " 的 BIF 編號超出 chitin.key 範圍。");
                        continue;
                    }

                    List<KeyResource> refs;
                    if (!groupedResources.TryGetValue(archive, out refs))
                    {
                        refs = new List<KeyResource>();
                        groupedResources.Add(archive, refs);
                    }
                    refs.Add(new KeyResource { Name = resRef, Index = locator & ResourceIndexMask, Type = type });
                }

                foreach (var group in groupedResources.OrderBy(row => row.Key))
                {
                    string name = "BIF " + group.Key.ToString(CultureInfo.InvariantCulture);
                    try
                    {
                        key.BaseStream.Position = archiveTable + group.Key * 12L + 4;
                        uint namePosition = key.ReadUInt32();
                        ushort nameSize = key.ReadUInt16();
                        CheckRange(key.BaseStream, namePosition, nameSize);
                        key.BaseStream.Position = namePosition;
                        name = ReadIdentifier(key.ReadBytes(nameSize));
                        using (var source=openBif(name)) LoadArchive(source,Path.Combine(container,name),group.Value,warnings);
                    }
                    catch (Exception ex)
                    {
                        if (!IsResourceReadError(ex))
                            throw;
                        warnings.Add(name + "：" + ex.Message);
                    }
                }
            }
        }

        private void LoadArchive(Stream source,string archivePath, List<KeyResource> wanted, List<string> warnings)
        {
            using (var bif = new BinaryReader(source, Encoding.ASCII))
            {
                CheckHeader(bif, "BIFFV1  ");
                uint count = bif.ReadUInt32();
                bif.ReadUInt32(); // Tile resources are stored in a separate table.
                uint table = bif.ReadUInt32();
                CheckRange(bif.BaseStream, table, count * 16L);
                bif.BaseStream.Position = table;

                var entries = new Dictionary<uint, ArchiveResource>();
                for (uint i = 0; i < count; i++)
                {
                    uint index = bif.ReadUInt32() & ResourceIndexMask;
                    uint position = bif.ReadUInt32();
                    uint size = bif.ReadUInt32();
                    ushort type = bif.ReadUInt16();
                    bif.ReadUInt16();
                    if (type == ItemResourceType || type == SpellResourceType || type == TableResourceType || type == IdsResourceType)
                        entries[ArchiveKey(type, index)] = new ArchiveResource { Position = position, Size = size };
                }

                foreach (var resource in wanted)
                {
                    try
                    {
                        ArchiveResource entry;
                        if (!entries.TryGetValue(ArchiveKey(resource.Type, resource.Index), out entry))
                            throw new InvalidDataException("找不到索引記錄。");
                        CheckRange(bif.BaseStream, entry.Position, entry.Size);
                        bif.BaseStream.Position = entry.Position;
                        int limit = IsRuleResource(resource.Name,resource.Type) ? MaxRuleBytes : MaxItemBytes;
                        if (entry.Size > limit) throw new InvalidDataException("資源定義檔案過大。");
                        byte[] data=bif.ReadBytes((int)entry.Size);
                        AddResource(resource.Name,resource.Type,data,archivePath,false);
                    }
                    catch (Exception ex)
                    {
                        if (!IsResourceReadError(ex))
                            throw;
                        if (resource.Type == SpellResourceType) spells.Remove(resource.Name);
                        else if (resource.Type == ItemResourceType) items.Remove(resource.Name);
                        else characterRules.Remove(resource.Name);
                        warnings.Add(resource.Name + "：" + ex.Message);
                    }
                }
            }
        }

        private static bool IsResourceReadError(Exception ex)
        {
            return ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException;
        }

        private static void CheckHeader(BinaryReader reader, string expected)
        {
            if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != expected)
                throw new InvalidDataException("不支援的遊戲檔案格式，需要 " + expected.TrimEnd() + "。");
        }

        private static void CheckRange(Stream stream, long offset, long size)
        {
            if (offset < 0 || size < 0 || offset > stream.Length - size)
                throw new InvalidDataException("遊戲資料的偏移或長度超出檔案範圍。");
        }

        private static string ReadIdentifier(byte[] data)
        {
            int length = Array.IndexOf(data, (byte)0);
            return Encoding.ASCII.GetString(data, 0, length < 0 ? data.Length : length).Trim();
        }

        private struct KeyResource
        {
            public string Name;
            public uint Index;
            public ushort Type;
        }

        private struct ArchiveResource { public uint Position, Size; }
    }
    internal sealed class DialogTable
    {
        private const int EntrySize = 26;
        private static readonly Encoding TextEncoding = new UTF8Encoding(false, true);
        private readonly byte[] data;
        private readonly uint stringCount;
        private readonly uint stringTable;

        readonly DialogTable fallback;
        public DialogTable(string path) : this(ResourceCatalog.ReadFile(path,256*1024*1024)) {}
        public DialogTable(string path,DialogTable original) : this(path) {fallback=original;}
        public DialogTable(byte[] bytes)
        {
            data = bytes;
            if (data.Length < 18 || Encoding.ASCII.GetString(data, 0, 8) != "TLK V1  ")
                throw new InvalidDataException("不支援的 dialog.tlk 格式。");
            stringCount = BitConverter.ToUInt32(data, 10);
            stringTable = BitConverter.ToUInt32(data, 14);
            if (18 + stringCount * (long)EntrySize > stringTable || stringTable > data.Length)
                throw new InvalidDataException("dialog.tlk 的文字索引超出檔案範圍。");
        }

        public string GetText(int strRef)
        {
            string text;
            return TryGetText(strRef, out text) ? text : fallback==null ? "" : fallback.GetText(strRef);
        }

        internal int Count { get { return (int)stringCount; } }
        internal bool ContainsReference(int strRef) { return strRef >= 0 && strRef < stringCount; }

        internal bool TryGetText(int strRef, out string text)
        {
            text = "";
            if (!ContainsReference(strRef))
                return false;
            int entry = 18 + strRef * EntrySize;
            if ((BitConverter.ToUInt16(data, entry) & 1) == 0)
                return false;
            long start = stringTable + (long)BitConverter.ToUInt32(data, entry + 18);
            uint count = BitConverter.ToUInt32(data, entry + 22);
            if (start + count > data.Length)
                return false;
            text = TextEncoding.GetString(data, (int)start, (int)count).TrimEnd('\0');
            return true;
        }
    }

    public sealed class SpellInfo
    {
        public readonly string Code, Name, Description, Icon;
        public readonly bool HasDisplayName, HasAbilities;
        public readonly byte Target;
        public readonly int Level, Range;
        public override string ToString() { return Name+"  ["+Code+"]"; }

        internal SpellInfo(string code, byte[] data, DialogTable dialog)
        {
            if (data.Length<114 || Encoding.ASCII.GetString(data,0,8)!="SPL V1  ") throw new InvalidDataException("不支援的法術格式。");
            Code=code;
            Name=dialog.GetText(BitConverter.ToInt32(data,8)).Trim();
            HasDisplayName=Name.Length!=0;
            if(!HasDisplayName) Name=code;
            Description=dialog.GetText(BitConverter.ToInt32(data,0x50));
            Level=BitConverter.ToInt32(data,0x34);
            int count=BitConverter.ToUInt16(data,0x68);
            HasAbilities=count>0; Icon="";
            long start=BitConverter.ToUInt32(data,0x64);
            if(count>0 && (start<114 || start+count*40L>data.Length)) throw new InvalidDataException("法術能力表超出檔案範圍。");
            int end=0, globalCount=BitConverter.ToUInt16(data,0x70);
            if(globalCount>0)end=globalCount+BitConverter.ToUInt16(data,0x6e);
            for(int i=0;i<count;i++)
            {
                int a=(int)start+i*40, features=BitConverter.ToUInt16(data,a+0x1e);
                if(i==0)
                {
                    Target=data[a+0x0c];
                    Range=BitConverter.ToUInt16(data,a+0x0e);
                    Icon=Encoding.ASCII.GetString(data,a+4,8).Split('\0')[0].Trim();
                }
                else if(data[a+0xc]!=Target) Target=Byte.MaxValue;
                if(features!=0)end=Math.Max(end,BitConverter.ToUInt16(data,a+0x20)+features);
            }
            long effects=BitConverter.ToUInt32(data,0x6a);
            if(end>0 && (effects<114 || effects+end*48L>data.Length)) throw new InvalidDataException("法術效果表超出檔案範圍。");
        }
    }
    public sealed class ItemInfo
    {
        // These stock resrefs implement spell-created weapons, shapeshift attacks and test weapons.
        // Several carry ordinary equipment flags (and PLYMSTAR even has a sale price).
        private static readonly HashSet<string> InternalWeaponCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ENMACE", "ENMORN", "ENSTAFF", "ENSW1H01", "ENSW1H02", "ENSW2H",
            "FIRESEED", "PLYMSTAR", "GODBOW", "KILLSW01"
        };
        // In some editions these bound copies use an imported text table entry rather
        // than the local weapon's text. Only match them to an actual item of the same type and icon.
        private static readonly HashSet<string> BoundCreatureCopies = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "COMPB05", "COMPS01", "SAHSPEAR", "SAHSTAFF", "SKELCLUB", "SKELWASU",
            "SALACOLD", "SALASPER", "SALGRFIR", "SALGRICE", "HGSALF", "TASLOIIL", "XVARTIL"
        };
        private static readonly string[] Categories =
        {
            "雜物與任務道具", "護符與項鍊", "護甲", "腰帶", "靴子", "箭矢", "護腕與臂甲", "頭部裝備",
            "鑰匙", "藥水", "戒指", "卷軸", "盾牌", "食物", "投石彈", "弓",
            "匕首", "釘頭錘", "投石索", "短劍", "長劍", "戰錘", "晨星", "連枷",
            "飛鏢", "斧頭", "長杖", "弩", "徒手武器", "長矛", "長戟", "弩矢",
            "披風與長袍", "金幣", "寶石", "魔杖", "容器", "書籍", "魔寵", "類別 39",
            "類別 40", "小圓盾", "蠟燭", "類別 43", "棍棒", "特殊容器", "鑰匙", "大型盾牌",
            "類別 48", "中型盾牌", "紙條", "權杖", "類別 52", "小型盾牌", "類別 54", "望遠鏡",
            "瓶子", "巨劍", "袋子", "毛皮", "皮甲", "鑲釘皮甲", "鎖子甲", "條甲",
            "板甲", "全身板甲", "獸皮甲", "長袍", "鱗甲", "混種劍", "圍巾", "口糧",
            "帽子", "手套", "損壞的裝備"
        };
        private readonly byte[] data;
        private readonly string inventoryIcon;

        public string Code { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public string Category { get; private set; }
        public ushort ItemType { get; private set; }
        public int StackLimit { get; private set; }
        public uint Price { get; private set; }
        public uint Weight { get; private set; }
        public uint Flags { get; private set; }
        public uint Enchantment { get; private set; }
        public bool IsLoose { get; private set; }
        public bool HasDisplayName { get; private set; }
        public string Path { get; private set; }
        public int[] Charges { get { return new int[] {Charges1, Charges2, Charges3}; } }
        public override string ToString() { return Name + "  [" + Code + "]"; }
        public ushort Charges1 { get { return Abilities.Count > 0 ? Abilities[0].Charges : (ushort)0; } }
        public ushort Charges2 { get { return Abilities.Count > 1 ? Abilities[1].Charges : (ushort)0; } }
        public ushort Charges3 { get { return Abilities.Count > 2 ? Abilities[2].Charges : (ushort)0; } }
        public ReadOnlyCollection<ItemAbility> Abilities { get; private set; }

        internal static bool IsAmmunitionType(int itemType)
        {
            return itemType==5 || itemType==14 || itemType==31;
        }

        internal bool IsDesignWeapon
        {
            get { return !IsAmmunitionType(ItemType) && Abilities.Any(a=>a.UseLocation==1 &&
                (a.AttackType==1 || a.AttackType==2 || a.AttackType==4)); }
        }

        internal static HashSet<ItemInfo> WeaponDesignChoices(IEnumerable<ItemInfo> items,string gameId)
        {
            var candidates=items.Where(i=>i.IsDesignWeapon && i.IsWeaponDesignCandidate(gameId)).ToList();
            var portable=candidates.Where(i=>(i.Flags & 4)!=0).ToLookup(i=>i.inventoryIcon,StringComparer.OrdinalIgnoreCase);
            return new HashSet<ItemInfo>(candidates.Where(i=>(i.Flags & 4)!=0 ||
                !portable[i.inventoryIcon].Any(i.IsBoundCopyOf)));
        }

        private bool IsBoundCopyOf(ItemInfo portable)
        {
            if (ItemType != portable.ItemType) return false;
            if (BoundCreatureCopies.Contains(Code)) return true;
            // Compare both identified and unidentified string references, in every language.
            return SameTextReference(portable, 0x08) && SameTextReference(portable, 0x0c)
                && SameTextReference(portable, 0x50) && SameTextReference(portable, 0x54);
        }

        private bool SameTextReference(ItemInfo other, int offset)
        {
            return BitConverter.ToInt32(data, offset) == BitConverter.ToInt32(other.data, offset);
        }

        private bool IsWeaponDesignCandidate(string gameId)
        {
            if (!HasDisplayName || InternalWeaponCodes.Contains(Code)) return false;

            // BG2 equipment imported into BG1 can point at BG1 dialogue in any UI language.
            // The same string indices in BG2 are real weapon names.
            int nameRef = BitConverter.ToInt32(data, 0x0c);
            if (gameId == "BGEE" && (nameRef == 3250 || nameRef == 4422)) return false;
            if ((Flags & 4) != 0) return true;

            // Bound equipment can still be a useful template (for example BG2's Unholy Reaver).
            // Natural attacks and stat-only creature items lack the inventory data of a weapon.
            bool weaponType = (ItemType >= 15 && ItemType <= 30 && ItemType != 28)
                || ItemType == 44 || ItemType == 57 || ItemType == 69;
            return weaponType && inventoryIcon.Length!=0 && (Price > 0 || Weight > 0)
                && !String.IsNullOrWhiteSpace(Description);
        }

        internal ItemInfo(string resRef, byte[] bytes, string path, bool isLoose, DialogTable dialog, string nameOverride = null)
        {
            const int headerSize = 114;
            if (bytes.Length < headerSize)
                throw new InvalidDataException("物品檔的標頭不完整。");
            string signature = Encoding.ASCII.GetString(bytes, 0, 8);
            if (signature != "ITM V1  ")
                throw new InvalidDataException("加強版物品檔需要 ITM V1 格式。");
            data = bytes;

            Code = resRef;
            inventoryIcon = Encoding.ASCII.GetString(data,0x3a,8).Split('\0')[0].Trim();
            Path = path;
            IsLoose = isLoose;
            Name = (nameOverride ?? GetItemText(dialog, 0x0c, 0x08)).Trim();
            HasDisplayName = Name.Length != 0;
            if (!HasDisplayName)
                Name = resRef;
            Description = GetItemText(dialog, 0x54, 0x50);
            Flags = BitConverter.ToUInt32(data, 0x18);
            ItemType = BitConverter.ToUInt16(data, 0x1c);
            Category = ItemType < Categories.Length ? Categories[ItemType] : "類別 " + ItemType.ToString(CultureInfo.InvariantCulture);
            Price = BitConverter.ToUInt32(data, 0x34);
            StackLimit = BitConverter.ToUInt16(data, 0x38);
            Weight = BitConverter.ToUInt32(data, 0x4c);
            Enchantment = BitConverter.ToUInt32(data, 0x60);

            uint abilityOffset = BitConverter.ToUInt32(data, 0x64);
            ushort abilityCount = BitConverter.ToUInt16(data, 0x68);
            uint effectsOffset = BitConverter.ToUInt32(data, 0x6a);
            if (abilityCount > 0 && (abilityOffset < headerSize || abilityOffset + abilityCount * 56L > data.Length))
                throw new InvalidDataException("物品的能力表超出檔案範圍。");
            int minEffectsOffset = abilityCount == 0 ? headerSize : (int)abilityOffset + abilityCount * 56;
            ReadEffects(effectsOffset, BitConverter.ToUInt16(data, 0x6e),
                BitConverter.ToUInt16(data, 0x70), minEffectsOffset);
            var abilities = new List<ItemAbility>(abilityCount);
            for (int i = 0; i < abilityCount; i++)
            {
                int offset = (int)abilityOffset + i * 56;
                ReadEffects(effectsOffset, BitConverter.ToUInt16(data, offset + 32),
                    BitConverter.ToUInt16(data, offset + 30), minEffectsOffset);
                abilities.Add(new ItemAbility(data, offset));
            }
            Abilities = abilities.AsReadOnly();
        }

        public byte[] CopyData()
        {
            return (byte[])data.Clone();
        }

        private string GetItemText(DialogTable dialog, int identified, int unidentified)
        {
            if (dialog == null) return "";
            string text = dialog.GetText(BitConverter.ToInt32(data, identified));
            return !String.IsNullOrWhiteSpace(text) ? text : dialog.GetText(BitConverter.ToInt32(data, unidentified));
        }

        private void ReadEffects(uint baseOffset, ushort first, ushort count, int minimumOffset)
        {
            if (count > 0 && (baseOffset < minimumOffset || baseOffset + (first + count) * 48L > data.Length))
                throw new InvalidDataException("物品的效果表超出檔案範圍。");
        }
    }

    public sealed class ItemAbility
    {
        public int Offset { get; private set; }
        public byte AttackType { get; private set; }
        public byte UseLocation { get; private set; }
        public byte RequiredLauncher { get; private set; }
        public ushort Range { get; private set; }
        public sbyte Speed { get; private set; }
        public short ToHitBonus { get; private set; }
        public byte DiceSize { get; private set; }
        public byte DiceCount { get; private set; }
        public short DamageBonus { get; private set; }
        public ushort DamageType { get; private set; }
        public ushort Charges { get; private set; }
        public ushort EffectCount { get; private set; }

        internal ItemAbility(byte[] item, int offset)
        {
            Offset = offset;
            AttackType = item[offset];
            UseLocation = item[offset + 2];
            RequiredLauncher = item[offset + 0x10];
            Range = BitConverter.ToUInt16(item, offset + 14);
            Speed = unchecked((sbyte)item[offset + 18]);
            ToHitBonus = BitConverter.ToInt16(item, offset + 20);
            DiceSize = item[offset + 22];
            DiceCount = item[offset + 24];
            DamageBonus = BitConverter.ToInt16(item, offset + 26);
            DamageType = BitConverter.ToUInt16(item, offset + 28);
            EffectCount = BitConverter.ToUInt16(item, offset + 30);
            Charges = BitConverter.ToUInt16(item, offset + 34);
        }
    }
}

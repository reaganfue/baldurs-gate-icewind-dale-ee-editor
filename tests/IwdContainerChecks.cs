using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ThreeRealms
{
    internal static class IwdContainerChecks
    {
        static int failures;

        static void Check(bool ok,string description)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ")+description);
            if(!ok) failures++;
        }

        static IwdContainers Read(SaveSession session,ResourceCatalog catalog)
        {
            bool unreadable;
            return IwdContainers.Read(session,InheritanceView.HeldItems(session.Game,out unreadable),catalog);
        }

        static string Digest(string path)
        {
            using(var hash=SHA256.Create())
            using(var stream=File.OpenRead(path)) return Convert.ToBase64String(hash.ComputeHash(stream));
        }

        static byte[] Store(string code,uint amount)
        {
            return Store(Tuple.Create(code,amount));
        }

        static byte[] Store(params Tuple<string,uint>[] rows)
        {
            var store=new byte[0x9c+28*rows.Length];
            Encoding.ASCII.GetBytes("STORV1.0").CopyTo(store,0);
            store[8]=5;
            store[0x34]=0x9c;
            BitConverter.GetBytes(rows.Length).CopyTo(store,0x38);
            for(int i=0;i<rows.Length;i++)
            {
                int row=0x9c+28*i;
                Encoding.ASCII.GetBytes(rows[i].Item1).CopyTo(store,row);
                BitConverter.GetBytes(rows[i].Item2).CopyTo(store,row+0x14);
            }
            return store;
        }

        static byte[] Member(string name,byte[] data)
        {
            byte[] compressed;
            using(var buffer=new MemoryStream())
            {
                using(var deflate=new DeflateStream(buffer,CompressionMode.Compress,true))
                    deflate.Write(data,0,data.Length);
                compressed=buffer.ToArray();
            }
            byte[] filename=Encoding.ASCII.GetBytes(name+"\0");
            using(var buffer=new MemoryStream())
            using(var writer=new BinaryWriter(buffer))
            {
                writer.Write(filename.Length);
                writer.Write(filename);
                writer.Write(data.Length);
                writer.Write(compressed.Length+6);
                writer.Write((byte)0x78);
                writer.Write((byte)0x9c);
                writer.Write(compressed);
                uint a=1,b=0;
                foreach(byte value in data) { a=(a+value)%65521; b=(b+a)%65521; }
                writer.Write((byte)(b>>8));
                writer.Write((byte)b);
                writer.Write((byte)(a>>8));
                writer.Write((byte)a);
                return buffer.ToArray();
            }
        }

        static byte[] Sav(params byte[][] members)
        {
            return Encoding.ASCII.GetBytes("SAV V1.0").Concat(members.SelectMany(member=>member)).ToArray();
        }

        static string Local(string root,string name,byte[] gam,byte[] sav)
        {
            string dir=Path.Combine(root,name);
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,"BALDUR.GAM");
            File.WriteAllBytes(path,gam);
            if(sav!=null) File.WriteAllBytes(Path.Combine(dir,"BALDUR.SAV"),sav);
            return path;
        }

        static void Entry(ZipArchive zip,string name,byte[] data)
        {
            using(var stream=zip.CreateEntry(name).Open()) stream.Write(data,0,data.Length);
        }

        static void RealSlots(string root,ResourceCatalog catalog)
        {
            var paths=Enumerable.Range(0,12).Select(i=>Path.Combine(root,i+".cloud")).ToArray();
            var before=paths.Select(Digest).ToArray();
            for(int i=0;i<paths.Length;i++)
            {
                var session=new SaveSession(paths[i]);
                var evidence=Read(session,catalog);
                var holdsArea=i==1 || i==11;
                Check(IwdProgress.MouthFlag(evidence.DungeonArea)==(holdsArea ? 1 : (int?)null),
                    "AREA marker distinguished from an absent area in "+i);
                Check(evidence.Find("svian")==(i==1 ? "BAGH01" : "") &&
                    evidence.Find("GULLWYN")=="" &&
                    (holdsArea ? evidence.DungeonArea!=null && evidence.DungeonArea.Length==86314 : evidence.DungeonArea==null),
                    Path.GetFileName(paths[i])+" distinguishes bag stock, shop stock and same-slot area");
                if(i==1)
                {
                    bool unreadable;
                    var held=InheritanceView.HeldItems(session.Game,out unreadable);
                    Check(!unreadable && !held.Contains("SVIAN") && held.Contains("BAGH01"),
                        "slot 1 SVIAN is a bag clue independent of direct possession");
                    var area=(byte[])evidence.DungeonArea.Clone();
                    int start=BitConverter.ToInt32(area,0x88), count=BitConverter.ToInt32(area,0x8c);
                    int flag=Enumerable.Range(0,count).Select(j=>start+j*84).Single(j=>SaveData.SaveText(area,j,32)=="MAGICMOUTH_DONE");
                    area[flag+40]=0;
                    Check(IwdProgress.MouthFlag(area)==0,"explicit zero is distinct from no area record");
                    area[flag+40]=2;
                    Check(IwdProgress.MouthFlag(area)==null,"unknown flag value");
                    area[flag+40]=1;
                    Buffer.BlockCopy(area,flag,area,flag==start ? start+84 : start,84);
                    Check(IwdProgress.MouthFlag(area)==null,"duplicate area marker");
                    BitConverter.GetBytes(Int32.MaxValue).CopyTo(area,0x8c);
                    Check(IwdProgress.MouthFlag(area)==null,"impossible area row count");
                }
            }
            Check(before.SequenceEqual(paths.Select(Digest)),"real cloud copies retain their SHA-256 digests");
        }

        static void LocalCases(string root,ResourceCatalog catalog,byte[] gam,byte[] gamWithoutBag,WorldReferences index)
        {
            const string quest="SKULL1";
            var live=Member("BaGh01.StO",Store(quest,1));
            var empty=Member("BAGH02.STO",Store(quest,0));
            var archive=Sav(live,empty);
            var session=new SaveSession(Local(root,"stock",gam,archive));
            var contents=Read(session,catalog);
            Check(contents.Find(quest)=="BAGH01","local SAV, case folding and zero stock control");
            session.Game.Globals.Set("MASTER_QUEST",4);
            var progress=new IwdProgress(session,index,catalog);
            string clue=progress.Review("AR9717_visited",1,new UiLanguage("en"));
            Check(clue.Contains("SKULL1 in BAGH01") && clue.Contains("take it out") && !clue.Contains("S4/R9 Met") &&
                progress.Review("AR9717_visited",1,new UiLanguage()).Contains("BAGH01"),"bag clue in diagnosis, no automatic hand-in");
            Check(Read(new SaveSession(Local(root,"empty",gam,Sav(empty))),catalog).Find(quest)=="",
                "zero stock alone does not supply a clue");
            Check(Read(new SaveSession(Local(root,"no-held-bag",gamWithoutBag,archive)),catalog).Find(quest)=="",
                "stored stock with no saved party owner is excluded");
            var merchant=Store(quest,1);
            merchant[8]=0;
            var version=Store(quest,1);
            version[7]=(byte)'1';
            var outOfBounds=Store(quest,1);
            outOfBounds[0x38]=2;
            var overlapping=Store(quest,1);
            overlapping[0x2c]=0x9c;
            overlapping[0x30]=1;
            var infinite=Store(quest,1);
            infinite[0x9c+0x18]=1;
            var corrupt=(byte[])live.Clone();
            corrupt[corrupt.Length-1]^=1;
            var wrongArchive=(byte[])archive.Clone();
            wrongArchive[7]=(byte)'1';
            var rejected=new Dictionary<string,byte[]> {
                {"merchant",Sav(Member("BAGH01.STO",merchant),empty)},
                {"wrong-version",Sav(Member("BAGH01.STO",version),empty)},
                {"out-of-range",Sav(Member("BAGH01.STO",outOfBounds),empty)},
                {"overlapping-tables",Sav(Member("BAGH01.STO",overlapping),empty)},
                {"infinite-stock",Sav(Member("BAGH01.STO",infinite),empty)},
                {"corrupt-zlib-checksum",Sav(corrupt,empty)},
                {"truncated-archive",archive.Take(archive.Length-1).ToArray()},
                {"wrong-archive-version",wrongArchive},
                {"duplicate-member",Sav(live,Member("BAGH01.STO",Store(quest,1)),empty)},
                {"two-bag-locations",Sav(live,Member("BAGH02.STO",Store(quest,1)))},
                {"missing-archive",null}
            };
            foreach(var row in rejected)
            {
                var result=Read(new SaveSession(Local(root,row.Key,gam,row.Value)),catalog);
                Check(result.Unknown && result.Find(quest)=="","reject "+row.Key);
            }
            string sav=Path.Combine(root,"stock","BALDUR.SAV");
            var timestamp=File.GetLastWriteTimeUtc(sav);
            var changed=(byte[])archive.Clone();
            changed[changed.Length-1]^=1;
            File.WriteAllBytes(sav,changed);
            File.SetLastWriteTimeUtc(sav,timestamp);
            var stale=Read(session,catalog);
            Check(!session.ExternallyChanged() && stale.Unknown && stale.Find(quest)=="",
                "same-length same-time external SAV change invalidates earlier session");
            Check(!progress.Review("AR9717_visited",1,new UiLanguage("en")).Contains("SKULL1 in BAGH01"),
                "a second lookup must also drop cached bag stock after the external change");
        }

        static void CloudCases(string root,ResourceCatalog catalog,byte[] gam)
        {
            byte[] live=Member("BAGH01.STO",Store("MIRROR",1));
            byte[] area=Encoding.ASCII.GetBytes("AREAV1.0fixture");
            byte[] archive=Sav(live,Member("ar9717.are",area));
            string path=Path.Combine(root,"unique.cloud");
            using(var zip=ZipFile.Open(path,ZipArchiveMode.Create))
            {
                Entry(zip,"BALDUR.GAM",gam);
                Entry(zip,"baldur.sav",archive);
            }
            var session=new SaveSession(path);
            var evidence=Read(session,catalog);
            Check(evidence.Find("MIRROR")=="BAGH01" && evidence.DungeonArea!=null && evidence.DungeonArea.SequenceEqual(area),
                "one cloud SAV supplies both the bag clue and the target area");
            var areaOnly=IwdContainers.Read(session,null);
            Check(areaOnly.Unknown && areaOnly.Find("MIRROR")=="" && areaOnly.DungeonArea!=null,
                "area evidence remains available without a catalogue");
            path=Path.Combine(root,"duplicate.cloud");
            using(var zip=ZipFile.Open(path,ZipArchiveMode.Create))
            {
                Entry(zip,"BALDUR.GAM",gam);
                Entry(zip,"baldur.sav",archive);
                Entry(zip,"BALDUR.SAV",archive);
            }
            var ambiguous=Read(new SaveSession(path),catalog);
            Check(ambiguous.Unknown && ambiguous.Find("MIRROR")=="" && ambiguous.DungeonArea==null,
                "case-insensitive duplicate cloud SAV yields no evidence");
        }

        static byte[] InjectBag(byte[] gam,ItemInfo placeholder,string bag)
        {
            // Containers cannot be added through the editor. Substitute the code in
            // a newly added party inventory entry in the isolated fixture.
            var draft=SaveData.Parse(gam);
            var actor=draft.Actors.First(a=>new Inventory(a.Creature).FreeSpaces>0);
            byte[] creature=new Inventory(actor.Creature).Add(placeholder,1);
            var added=new Inventory(creature).Entries.Last();
            int codeOffset=BitConverter.ToInt32(creature,0x2bc)+20*added.Index;
            Array.Clear(creature,codeOffset,8);
            Encoding.ASCII.GetBytes(bag).CopyTo(creature,codeOffset);
            actor.Creature=creature;
            return draft.Bytes;
        }

        static void NestedCases(string root,ResourceCatalog catalog,byte[] gam,byte[] gamWithoutBag,WorldReferences index)
        {
            const string quest="SKULL1";
            const string inner="BAG04";
            var area=Encoding.ASCII.GetBytes("AREAV1.0nested");
            var rootBag=Member("BAGH01.STO",Store(inner,1));
            var otherBag=Member("BAGH02.STO",Store());
            var innerBag=Member(inner+".STO",Store(quest,1));
            var archive=Sav(rootBag,otherBag,innerBag,Member("AR9717.ARE",area));
            var session=new SaveSession(Local(root,"nested",gam,archive));
            var result=Read(session,catalog);
            Check(result.Find(quest)=="BAGH01 > BAG04",
                "WV-221 unique nested path expected BAGH01 > BAG04, found ["+result.Find(quest)+"]");
            Check(result.Find(inner)=="BAGH01" && result.DungeonArea!=null && result.DungeonArea.SequenceEqual(area),
                "WV-221 parent stock and same-slot area are independent of nesting");
            session.Game.Globals.Set("MASTER_QUEST",4);
            var progress=new IwdProgress(session,index,catalog);
            var review=progress.Review("AR9717_visited",1,new UiLanguage("en"));
            Check(review.Contains("SKULL1 in BAGH01 > BAG04") && review.Contains("take it out") && !review.Contains("S4/R9 Met"),
                "WV-221 nested path is an actionable clue without satisfying hand-in");

            var deepBag=Member("GEMBG04.STO",Store(quest,1));
            var deepParent=Member(inner+".STO",Store("GEMBG04",1));
            string cloud=Path.Combine(root,"nested.cloud");
            using(var zip=ZipFile.Open(cloud,ZipArchiveMode.Create))
            {
                Entry(zip,"BALDUR.GAM",gam);
                Entry(zip,"BALDUR.SAV",Sav(rootBag,otherBag,deepParent,deepBag));
            }
            Check(Read(new SaveSession(cloud),catalog).Find(quest)=="BAGH01 > BAG04 > GEMBG04",
                "WV-221 three containers in the same cloud slot");
            Check(Read(new SaveSession(Local(root,"nested-unheld",gamWithoutBag,archive)),catalog).Find(quest)=="",
                "WV-221 unheld root and its children are excluded");
            Check(Read(new SaveSession(Local(root,"nested-zero",gam,
                Sav(Member("BAGH01.STO",Store(inner,0)),otherBag,innerBag))),catalog).Find(quest)=="",
                "WV-221 zero-count nested bag is not reachable");

            var merchant=Store(quest,1);
            merchant[8]=0;
            var badInner=(byte[])innerBag.Clone();
            badInner[badInner.Length-1]^=1;
            var rejected=new Dictionary<string,byte[]> {
                {"nested-merchant",Sav(rootBag,otherBag,Member(inner+".STO",merchant))},
                {"nested-ordinary-item",Sav(Member("BAGH01.STO",Store("MIRROR",1)),otherBag,Member("MIRROR.STO",Store(quest,1)))},
                {"nested-multiple-amount",Sav(Member("BAGH01.STO",Store(inner,2)),otherBag,innerBag)},
                {"nested-repeated-row",Sav(Member("BAGH01.STO",Store(Tuple.Create(inner,1U),Tuple.Create(inner,1U))),otherBag,innerBag)},
                {"nested-duplicate-stock",Sav(rootBag,otherBag,innerBag,Member("bag04.sto",Store(quest,1)))},
                {"nested-shared",Sav(rootBag,Member("BAGH02.STO",Store(inner,1)),innerBag)},
                {"nested-ambiguous-target",Sav(rootBag,Member("BAGH02.STO",Store(quest,1)),innerBag)},
                {"nested-cycle",Sav(rootBag,otherBag,Member(inner+".STO",Store(Tuple.Create(quest,1U),Tuple.Create("BAGH01",1U))))},
                {"nested-corrupt-member",Sav(rootBag,otherBag,badInner)},
                {"nested-truncated",archive.Take(archive.Length-1).ToArray()}
            };
            foreach(var row in rejected)
            {
                var evidence=Read(new SaveSession(Local(root,row.Key,gam,row.Value)),catalog);
                Check(evidence.Find(quest)=="" && (row.Key=="nested-ordinary-item" || evidence.Unknown),
                    "WV-221 excludes "+row.Key);
            }
            var draft=SaveData.Parse(gam);
            var actor=draft.Actors.First(a=>new Inventory(a.Creature).FreeSpaces>0);
            actor.Creature=new Inventory(actor.Creature).Add(catalog.Find(quest),1);
            var both=new SaveSession(Local(root,"nested-direct-item",draft.Bytes,archive));
            both.Game.Globals.Set("MASTER_QUEST",4);
            string separate=new IwdProgress(both,index,catalog).Review("AR9717_visited",1,new UiLanguage("en"));
            Check(separate.Contains("SKULL1 held") && separate.Contains("SKULL1 in BAGH01 > BAG04") &&
                separate.Contains("S4/R9 Not met"),
                "WV-221 a directly held skull and a spare in a bag must show separately");
            var duplicated=Read(new SaveSession(Local(root,"nested-direct-bag",InjectBag(gam,catalog.Find(quest),inner),Sav(rootBag,otherBag,
                Member(inner+".STO",Store("MIRROR",1))))),catalog);
            Check(duplicated.Unknown && duplicated.Find("MIRROR")=="","WV-221 same bag code is also directly held");
            var ambiguousRoot=Read(new SaveSession(Local(root,"nested-duplicated-root",InjectBag(gam,catalog.Find(quest),"BAGH02"),
                Sav(Member("BAGH01.STO",Store(Tuple.Create(inner,1U),Tuple.Create("MIRROR",1U))),
                    Member("BAGH02.STO",Store(inner,1)),innerBag))),catalog);
            Check(ambiguousRoot.Unknown && ambiguousRoot.Find(quest)=="" && ambiguousRoot.Find("MIRROR")=="BAGH01",
                "WV-221 duplicated root may conflict with a nested path but leaves unrelated clues available");

            string sav=Path.Combine(root,"nested","BALDUR.SAV");
            var timestamp=File.GetLastWriteTimeUtc(sav);
            var changed=(byte[])archive.Clone();
            changed[changed.Length-1]^=1;
            File.WriteAllBytes(sav,changed);
            File.SetLastWriteTimeUtc(sav,timestamp);
            Check(!session.ExternallyChanged() && Read(session,catalog).Find(quest)=="" &&
                !progress.Review("AR9717_visited",1,new UiLanguage("en")).Contains("SKULL1 in BAGH01 > BAG04"),
                "WV-221 same-size same-time external change invalidates nested clues");
        }

        static int Main(string[] args)
        {
            if(args.Length!=3) throw new ArgumentException("Pass the isolated cloud directory, the IWDEE install and an isolated output directory.");
            string root=Path.Combine(args[2],"containers-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var catalog=ResourceCatalog.Open(args[1],"en_US");
            RealSlots(args[0],catalog);
            var gam=Slot.ReadGam(Path.Combine(args[0],"1.cloud"));
            var gamWithoutBag=Slot.ReadGam(Path.Combine(args[0],"11.cloud"));
            var index=WorldReferences.Load(args[1],"en_US");
            LocalCases(root,catalog,gam,gamWithoutBag,index);
            CloudCases(root,catalog,gam);
            NestedCases(root,catalog,gam,gamWithoutBag,index);
            return failures==0 ? 0 : 1;
        }
    }
}

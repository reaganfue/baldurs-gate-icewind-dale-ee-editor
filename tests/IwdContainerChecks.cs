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
            var store=new byte[0x9c+28];
            Encoding.ASCII.GetBytes("STORV1.0").CopyTo(store,0);
            store[8]=5;
            store[0x34]=0x9c;
            store[0x38]=1;
            Encoding.ASCII.GetBytes(code).CopyTo(store,0x9c);
            BitConverter.GetBytes(amount).CopyTo(store,0x9c+0x14);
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

        static int Main(string[] args)
        {
            if(args.Length!=3) throw new ArgumentException("Pass the isolated cloud directory, the IWDEE install and an isolated output directory.");
            string root=Path.Combine(args[2],"containers-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var catalog=ResourceCatalog.Open(args[1],"en_US");
            RealSlots(args[0],catalog);
            var gam=Slot.ReadGam(Path.Combine(args[0],"1.cloud"));
            LocalCases(root,catalog,gam,Slot.ReadGam(Path.Combine(args[0],"11.cloud")),WorldReferences.Load(args[1],"en_US"));
            CloudCases(root,catalog,gam);
            return failures==0 ? 0 : 1;
        }
    }
}

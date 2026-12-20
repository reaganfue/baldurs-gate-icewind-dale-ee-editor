using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    // A saved stock entry supplies a location clue. It does not evaluate a dialogue trigger.
    internal sealed class IwdContainers
    {
        const int MaxSav = 64 * 1024 * 1024, MaxCloud = 128 * 1024 * 1024;
        const int MaxGam = 256 * 1024 * 1024, MaxArea = 32 * 1024 * 1024, MaxSto = 1024 * 1024;
        const int MaxTotalStock = 16 * MaxSto;
        const int MaxEntries = 4096, StoreHeader = 0x9c, StockEntry = 28;
        const string AreaName = "AR9717.ARE";
        static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
        readonly Dictionary<string,string> locations = new Dictionary<string,string>(Names);
        readonly Dictionary<string,string> parents = new Dictionary<string,string>(Names);
        internal bool ArchiveRead { get; private set; }
        internal bool Unknown { get; private set; }
        internal byte[] DungeonArea { get; private set; }

        internal string Find(string code)
        {
            string bag;
            if(code==null || !locations.TryGetValue(code,out bag)) return "";
            var path=new Stack<string>();
            string parent;
            while(parents.TryGetValue(bag,out parent))
            {
                path.Push(bag.ToUpperInvariant());
                if(parent.Length==0) return String.Join(" > ",path);
                bag=parent;
            }
            return "";
        }

        static bool IsBag(ItemInfo item)
        {
            return item!=null && (item.ItemType==0x24 || item.ItemType==0x3a);
        }

        internal static IwdContainers Read(SaveSession session,HashSet<string> held)
        {
            return Read(session,held,null);
        }

        internal static IwdContainers Read(SaveSession session,HashSet<string> held,ResourceCatalog catalog)
        {
            if(session==null) return new IwdContainers { Unknown=true };
            var result=new IwdContainers { Unknown=catalog==null || held==null };
            var candidates=new HashSet<string>(Names);
            if(catalog!=null && held!=null)
                foreach(string code in held)
                {
                    var item=catalog.Find(code);
                    if(item==null) result.Unknown=true;
                    else if(IsBag(item)) candidates.Add(code);
                }

            var files=new List<FileStream>();
            var direct=new HashSet<string>(Names);
            var savedRoots=new HashSet<string>(Names);
            try
            {
                if(!session.HoldForComparison(files)) return new IwdContainers { Unknown=true };
                var primary=files.Single(file=>Names.Equals(file.Name,session.Target));
                primary.Position=0;
                if(session.Cloud)
                {
                    if(primary.Length>MaxCloud) throw new InvalidDataException();
                    using(var zip=new ZipArchive(primary,ZipArchiveMode.Read,true,Encoding.UTF8))
                    {
                        if(zip.Entries.Count>MaxEntries) throw new InvalidDataException();
                        var archive=RootEntry(zip,"BALDUR.SAV");
                        var gam=RootEntry(zip,"BALDUR.GAM");
                        if(candidates.Count!=0)
                            using(var stream=gam.Open())
                                result.ConfirmBags(stream,gam.Length,session.Game,candidates,direct,savedRoots,catalog);
                        using(var stream=archive.Open()) result.ReadArchive(stream,archive.Length,candidates,direct,savedRoots,catalog);
                    }
                }
                else
                {
                    if(!Names.Equals(Path.GetFileName(session.Target),"BALDUR.GAM")) throw new InvalidDataException();
                    string sav=Path.Combine(Path.GetDirectoryName(session.Target),"BALDUR.SAV");
                    var archives=files.Where(file=>Names.Equals(file.Name,sav)).ToArray();
                    if(archives.Length!=1) throw new InvalidDataException();
                    if(candidates.Count!=0) result.ConfirmBags(primary,primary.Length,session.Game,candidates,direct,savedRoots,catalog);
                    archives[0].Position=0;
                    result.ReadArchive(archives[0],archives[0].Length,candidates,direct,savedRoots,catalog);
                }
                result.ArchiveRead=true;
                return session.ExternallyChanged() ? new IwdContainers { Unknown=true } : result;
            }
            catch(IOException) { return new IwdContainers { Unknown=true }; }
            catch(InvalidDataException) { return new IwdContainers { Unknown=true }; }
            catch(UnauthorizedAccessException) { return new IwdContainers { Unknown=true }; }
            catch(NotSupportedException) { return new IwdContainers { Unknown=true }; }
            finally { foreach(var file in files) file.Dispose(); }
        }

        static ZipArchiveEntry RootEntry(ZipArchive zip,string name)
        {
            var entries=zip.Entries.Where(entry=>Names.Equals(entry.FullName,name)).ToArray();
            if(entries.Length!=1) throw new InvalidDataException();
            return entries[0];
        }

        void ConfirmBags(Stream stream,long length,SaveData current,HashSet<string> candidates,HashSet<string> direct,
            HashSet<string> savedRoots,ResourceCatalog catalog)
        {
            try
            {
                var original=SaveData.Parse(ReadComplete(stream,length,MaxGam));
                var saved=CountHeldItems(original,catalog);
                var draft=CountHeldItems(current,catalog);
                direct.UnionWith(saved.Keys);
                direct.UnionWith(draft.Keys);
                foreach(string code in saved.Keys)
                    if(IsBag(catalog.Find(code))) savedRoots.Add(code);
                var rejected=candidates.Where(code=>!saved.ContainsKey(code) || saved[code]!=1 ||
                    !draft.ContainsKey(code) || draft[code]!=1).ToArray();
                candidates.ExceptWith(rejected);
                Unknown|=rejected.Length!=0;
            }
            catch(InvalidDataException) { candidates.Clear(); Unknown=true; }
        }

        static Dictionary<string,int> CountHeldItems(SaveData save,ResourceCatalog catalog)
        {
            var counts=new Dictionary<string,int>(Names);
            foreach(var actor in save.Actors)
                foreach(var item in new Inventory(actor.Creature).Entries)
                    if(item.Slots.Count!=0)
                    {
                        int count;
                        counts.TryGetValue(item.Code,out count);
                        var definition=catalog.Find(item.Code);
                        int quantity=IsBag(definition) ? Inventory.RemovalQuantity(item,definition) : 1;
                        counts[item.Code]=Math.Min(2,count+item.Slots.Count*quantity);
                    }
            return counts;
        }

        void ReadArchive(Stream stream,long length,HashSet<string> bags,HashSet<string> direct,HashSet<string> savedRoots,
            ResourceCatalog catalog)
        {
            byte[] archive=ReadComplete(stream,length,MaxSav);
            if(archive.Length<8 || Encoding.ASCII.GetString(archive,0,8)!="SAV V1.0")
                throw new InvalidDataException();
            var members=new Dictionary<string,int>(Names);
            int at=8, count=0;
            while(at<archive.Length)
            {
                if(++count>MaxEntries || archive.Length-at<12) throw new InvalidDataException();
                uint nameLength=BitConverter.ToUInt32(archive,at);
                if(nameLength<2 || nameLength>256 || nameLength>archive.Length-at-12)
                    throw new InvalidDataException();
                int nameAt=at+4;
                string name=Encoding.ASCII.GetString(archive,nameAt,(int)nameLength-1);
                if(archive[nameAt+(int)nameLength-1]!=0 || name.Any(c=>c<=32 || c>126 || c=='/' || c=='\\'))
                    throw new InvalidDataException();
                at=nameAt+(int)nameLength;
                uint compressed=BitConverter.ToUInt32(archive,at+4);
                if(compressed<6 || compressed>archive.Length-at-8) throw new InvalidDataException();
                if(Names.Equals(name,AreaName) || name.EndsWith(".STO",StringComparison.OrdinalIgnoreCase))
                    members[name]=members.ContainsKey(name) ? -1 : at;
                at+=8+(int)compressed;
            }
            DungeonArea=ReadMember(archive,members,AreaName,MaxArea);
            if(DungeonArea!=null && (DungeonArea.Length<8 || Encoding.ASCII.GetString(DungeonArea,0,8)!="AREAV1.0"))
                DungeonArea=null;
            if(bags.Count!=0) ReadBagStock(archive,members,bags,direct,savedRoots,catalog);
        }

        void ReadBagStock(byte[] archive,Dictionary<string,int> members,HashSet<string> roots,HashSet<string> direct,
            HashSet<string> savedRoots,ResourceCatalog catalog)
        {
            // An ambiguous saved root cannot supply a path, but its stock can still
            // disprove an apparently unique path through another root.
            var pending=new Queue<string>(savedRoots);
            var visited=new HashSet<string>(savedRoots,Names);
            var stockOwners=new Dictionary<string,string>(Names);
            var bagOwners=new Dictionary<string,string>(Names);
            var children=new Dictionary<string,List<string>>(Names);
            long totalSize=0;
            // Inspect reachable stores once before approving any paths. Counting edges
            // first prevents the first path to a shared bag from winning by scan order.
            while(pending.Count!=0)
            {
                string bag=pending.Dequeue(), name=bag+".STO";
                int offset;
                if(members.TryGetValue(name,out offset) && offset>=0)
                {
                    uint size=BitConverter.ToUInt32(archive,offset);
                    if(size<=MaxSto) totalSize+=size;
                }
                if(totalSize>MaxTotalStock) { Unknown=true; return; }
                var store=ReadMember(archive,members,name,MaxSto);
                var stock=store==null ? null : Stock(store);
                if(stock==null) { Unknown=true; continue; }
                var inside=new List<string>();
                children.Add(bag,inside);
                foreach(var entry in stock)
                {
                    string code=entry.Key;
                    bool bagItem=IsBag(catalog.Find(code));
                    if(!bagItem || !direct.Contains(code))
                    {
                        if(stockOwners.ContainsKey(code)) { stockOwners[code]=""; Unknown=true; }
                        else stockOwners.Add(code,bag);
                    }
                    if(!bagItem) continue;
                    inside.Add(code);
                    if(direct.Contains(code) || entry.Value!=1 || bagOwners.ContainsKey(code))
                    {
                        bagOwners[code]="";
                        Unknown=true;
                    }
                    else bagOwners.Add(code,bag);
                    if(visited.Add(code)) pending.Enqueue(code);
                }
            }

            // From a root with no incoming edge, only uniquely owned children are
            // eligible. A reachable cycle necessarily conflicts with an incoming edge.
            foreach(string root in roots)
                if(!bagOwners.ContainsKey(root))
                {
                    parents.Add(root,"");
                    pending.Enqueue(root);
                }
            while(pending.Count!=0)
            {
                string bag=pending.Dequeue();
                List<string> inside;
                if(!children.TryGetValue(bag,out inside)) continue;
                foreach(string child in inside)
                    if(Names.Equals(bagOwners[child],bag))
                    {
                        parents.Add(child,bag);
                        pending.Enqueue(child);
                    }
            }
            foreach(var owner in stockOwners)
                if(parents.ContainsKey(owner.Value) &&
                    (!bagOwners.ContainsKey(owner.Key) || parents.ContainsKey(owner.Key)))
                    locations.Add(owner.Key,owner.Value);
        }

        static byte[] ReadMember(byte[] archive,Dictionary<string,int> members,string name,int limit)
        {
            int at;
            if(!members.TryGetValue(name,out at) || at<0) return null;
            uint size=BitConverter.ToUInt32(archive,at);
            if(size>limit) return null;
            int compressed=(int)BitConverter.ToUInt32(archive,at+4);
            int data=at+8;
            byte method=archive[data], flags=archive[data+1];
            if((method&0x0f)!=8 || (method>>4)>7 || ((method<<8)|flags)%31!=0 || (flags&0x20)!=0)
                return null;
            try
            {
                byte[] plain;
                using(var raw=new MemoryStream(archive,data+2,compressed-6,false))
                using(var deflate=new DeflateStream(raw,CompressionMode.Decompress))
                    plain=ReadComplete(deflate,size,limit);
                uint a=1,b=0;
                foreach(byte value in plain) { a=(a+value)%65521; b=(b+a)%65521; }
                int end=data+compressed-4;
                uint adler=((uint)archive[end]<<24)|((uint)archive[end+1]<<16)|((uint)archive[end+2]<<8)|archive[end+3];
                return ((b<<16)|a)==adler ? plain : null;
            }
            catch(InvalidDataException) { return null; }
            catch(IOException) { return null; }
        }

        static byte[] ReadComplete(Stream stream,long length,int limit)
        {
            if(length<0 || length>limit) throw new InvalidDataException();
            var bytes=new byte[(int)length];
            int at=0;
            while(at<bytes.Length)
            {
                int read=stream.Read(bytes,at,bytes.Length-at);
                if(read==0) throw new InvalidDataException();
                at+=read;
            }
            if(stream.ReadByte()!=-1) throw new InvalidDataException();
            return bytes;
        }

        static Dictionary<string,int> Stock(byte[] store)
        {
            if(store.Length<StoreHeader || Encoding.ASCII.GetString(store,0,8)!="STORV1.0" ||
                BitConverter.ToUInt32(store,8)!=5) return null;
            var ranges=new List<Tuple<long,long>>();
            int[] offsets={0x2c,0x34,0x4c,0x70}, strides={4,StockEntry,20,12};
            for(int i=0;i<offsets.Length;i++)
            {
                long start=BitConverter.ToUInt32(store,offsets[i]);
                uint count=BitConverter.ToUInt32(store,offsets[i]+4);
                if(count==0) continue;
                long end=start+(long)count*strides[i];
                if(start<StoreHeader || end>store.Length || ranges.Any(r=>r.Item1<end && start<r.Item2))
                    return null;
                ranges.Add(Tuple.Create(start,end));
            }
            var stock=new Dictionary<string,int>(Names);
            uint rowCount=BitConverter.ToUInt32(store,0x38);
            if(rowCount==0) return stock;
            int first=(int)BitConverter.ToUInt32(store,0x34);
            for(int i=0;i<rowCount;i++)
            {
                int row=first+i*StockEntry;
                string code=Encoding.ASCII.GetString(store,row,8).TrimEnd('\0');
                if(code.Length==0 || code.Any(c=>c<=32 || c>126 || c=='/' || c=='\\')) return null;
                uint amount=BitConverter.ToUInt32(store,row+0x14);
                if(BitConverter.ToUInt32(store,row+0x18)!=0 || amount>Int32.MaxValue) return null;
                if(amount>0) stock[code]=amount==1 && !stock.ContainsKey(code) ? 1 : 2;
            }
            return stock;
        }
    }
}

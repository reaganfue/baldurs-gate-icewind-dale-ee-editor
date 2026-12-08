using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class ItemWorkspaceChecks
    {
        const BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;

        static void Require(bool condition,string label)
        {
            if(!condition)throw new InvalidOperationException(label);
        }
        static T Field<T>(object owner,string name)
        {
            return (T)owner.GetType().GetField(name,PrivateInstance).GetValue(owner);
        }
        static void Invoke(object owner,string method,params object[] args)
        {
            owner.GetType().GetMethod(method,PrivateInstance).Invoke(owner,args);
        }
        static byte[] Translate(byte[] source,int strref,string value)
        {
            Require(strref>=0 && strref<BitConverter.ToInt32(source,10),"invalid fixture string reference");
            byte[] bytes=Encoding.UTF8.GetBytes(value), result=new byte[source.Length+bytes.Length];
            source.CopyTo(result,0);bytes.CopyTo(result,source.Length);
            int entry=18+strref*26;
            result[entry]|=1;
            ItemBytes.PutU32(result,entry+18,(uint)(source.Length-BitConverter.ToInt32(source,14)));
            ItemBytes.PutU32(result,entry+22,(uint)bytes.Length);
            return result;
        }

        // Compile the executable in a fresh temp test root; provide an isolated
        // game copy beneath that root. The complete stock BIF data is read only.
        [STAThread]
        public static int Main(string[] args)
        {
            string temporary=AppDomain.CurrentDomain.BaseDirectory;
            Require(args.Length==2 && temporary.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase),
                "test executable must be in a dedicated temporary directory");
            string game=Path.GetFullPath(args[0]), language="zh_CN";
            Require(game.StartsWith(temporary,StringComparison.OrdinalIgnoreCase),"only an isolated game copy can be modified");
            var catalog=ResourceCatalog.Open(game,language);
            var weapon=catalog.Items.First(i=>i.Abilities.Count(a=>a.UseLocation==1 &&
                (a.AttackType==1 || a.AttackType==2 || a.AttackType==4))>=2);
            using(var view=new ItemsView())
            using(view.DesignPage)
            {
                view.SetContext("IWDEE",game,catalog);
                Invoke(view,"BeginDesign",weapon);
                var draft=Field<ItemDesign>(view,"draft");
                var editor=Field<ItemDesignEditor>(view,"editor");
                var attack=Field<ComboBox>(editor,"weapons");
                var price=Field<NumericUpDown>(editor,"price");
                var name=Field<TextBox>(editor,"designName");
                Invoke(view,"SaveActive");
                string saved=Path.Combine(ItemWorkshop.DesignsRoot("IWDEE"),draft.Code+".xml");
                byte[] original=File.ReadAllBytes(saved);
                Require(!view.HasUnsavedDesign,"save left design dirty");
                attack.SelectedIndex=1;
                // Populate the native editor text as during a pending keyboard edit.
                price.Controls.OfType<TextBox>().Single().Text="735";
                Require(view.HasUnsavedDesign && ItemBytes.U32(draft.Data,0x34)==735,"pending price was not committed");
                view.SetContext("IWDEE","",null);
                Require(Object.ReferenceEquals(draft,Field<ItemDesign>(view,"draft")),"temporary reset lost draft");
                view.SetContext("IWDEE",game,catalog);
                Require(attack.SelectedIndex==1 && price.Value==735 && view.HasUnsavedDesign,"reload lost edits or attack selection");
                name.Text="匯出的草稿";
                string export=Path.Combine(temporary,"export");Directory.CreateDirectory(export);
                Invoke(view,"ExportDraft",export);
                Require(File.ReadAllText(Directory.GetFiles(export,"strings.tra",SearchOption.AllDirectories).Single()).Contains(name.Text),
                    "export missed unsaved fields");
                Require(File.ReadAllBytes(saved).SequenceEqual(original) && view.HasUnsavedDesign,"export saved over the project");
                bool rejected=false;
                try { Invoke(view,"ExportDraft",export); }
                catch(TargetInvocationException ex) {if(!(ex.InnerException is IOException))throw;rejected=true;}
                Require(rejected && File.ReadAllBytes(saved).SequenceEqual(original),"failed export modified project");
                price.Controls.OfType<TextBox>().Single().Text="-";
                view.SetContext("IWDEE",game,catalog);
                Require(price.Text=="-" && view.HasUnsavedDesign,"reload discarded incomplete input");
                view.SetContext("IWDEE","",null);
                view.SetContext("IWDEE",Path.Combine(temporary,"different-install"),null);
                Require(Field<ItemDesign>(view,"draft")==null && !view.HasUnsavedDesign,"moved installation retained prior draft");
            }
            Console.WriteLine("PASS: pending number, attack selection, same install reset/reload, different install, isolated export and conflict");

            var template=catalog.Find("SW1H01");
            byte[] originalItm=template.CopyData();
            int nameRef=BitConverter.ToInt32(originalItm,12);
            if(nameRef<0)nameRef=BitConverter.ToInt32(originalItm,8);
            string tlk=Path.Combine(game,"lang",language,"dialog.tlk");
            string external=Path.Combine(temporary,"display.tlk");
            byte[] changed=Translate(File.ReadAllBytes(tlk),nameRef,"外部圖鑑劍名");
            File.WriteAllBytes(external,changed);
            var overlay=new ResourceCatalog(game,language,external);
            Require(overlay.Find(template.Code).Name=="外部圖鑑劍名","external TLK was not used");
            var d=ItemDesign.FromItem("IWDEE",overlay.Find(template.Code));
            d.Name="自製劍名";d.Description="自製敘述";
            ItemWorkshop.Apply(game,language,d.Copy(),args[1]);
            var actual=ResourceCatalog.Open(game,language);
            var installed=actual.Find(d.Code);
            Require(File.ReadAllBytes(external).SequenceEqual(changed),"application wrote to external TLK");
            Require(actual.Find(template.Code).Name==template.Name && actual.Find(template.Code).Description==template.Description &&
                actual.Find(template.Code).CopyData().SequenceEqual(originalItm),"applying a custom item modified stock template");
            Require(installed!=null && installed.Name==d.Name && installed.Description==d.Description,"generated item names unavailable");
            byte[] collision=Translate(File.ReadAllBytes(tlk),BitConverter.ToInt32(installed.CopyData(),12),"衝突翻譯");
            File.WriteAllBytes(external,Translate(collision,nameRef,"重新載入圖鑑劍名"));
            var changedOverlay=new ResourceCatalog(game,language,external);
            Require(changedOverlay.Find(template.Code).Name=="重新載入圖鑑劍名" && changedOverlay.Find(d.Code).Name==d.Name &&
                changedOverlay.Find(d.Code).Description==d.Description,"translation index collision lost an installed custom name");
            Console.WriteLine("PASS: external TLK and stock resource unchanged by apply, same strref in an external TLK preserves installed custom text");
            return 0;
        }
    }
}

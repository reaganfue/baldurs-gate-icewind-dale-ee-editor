using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;

namespace ThreeRealms
{
    // Compile with src\*.cs and /main:ThreeRealms.QuestSummaryChecks.
    internal static class QuestSummaryChecks
    {
        const string BG="BGEE",Amn="BG2EE",Ice="IWDEE";
        static readonly Dictionary<string,WorldReferences> indexes=new Dictionary<string,WorldReferences>();
        static readonly Dictionary<string,QuestFlow[]> books=new Dictionary<string,QuestFlow[]>();
        static int failures,checkedValues;
        static byte[] sample;
        static void Need(bool ok,string text) {if(!ok) throw new Exception(text);}
        static void Case(string name,Action run)
        {
            try {run(); Console.WriteLine("PASS "+name);}
            catch(Exception e) {failures++; Console.WriteLine("FAIL "+name+" "+e.Message);}
        }
        static GlobalVariables Fields(params string[] rows)
        {
            var bytes=new byte[GlobalVariables.RowSize*rows.Length];
            for(int i=0;i<rows.Length;i++)
            {
                var pair=rows[i].Split('=');
                int offset=i*GlobalVariables.RowSize;
                Encoding.ASCII.GetBytes(pair[0]).CopyTo(bytes,offset);
                BitConverter.GetBytes(Int32.Parse(pair[1])).CopyTo(bytes,offset+0x28);
            }
            return new GlobalVariables(bytes,0,rows.Length);
        }
        static QuestFlow Map(string game,string title)
        {
            return books[game].Single(f=>f.Title==title);
        }
        static QuestFact Expect(string game,string title,QuestResult result,string proof,params string[] rows)
        {
            var flow=Map(game,title);
            var fields=Fields(rows);
            var p=new QuestProgress(game,fields,null,indexes[game]);
            Need(p.Aggregate(flow),"no task rule for "+title);
            var fact=p.Read(flow,0,2);
            Need(fact==p.Read(flow,flow.Steps.Length-1,2),"selection changed task");
            Need(fact.Result==result && (result==QuestResult.Unknown ? !fact.Triggered.HasValue : fact.Triggered==true),
                title+" expected "+result+", got "+fact.Result+" "+fact.En);
            Need(fact.Zh.Length>0 && fact.En.Length>0 && fact.Zh.Contains(proof) && fact.En.Contains(proof),
                "missing evidence "+proof+" "+fact.En);
            Need(!fields.HasChanges,"lookup edited draft");
            if(fact.Terminal || fact.Conflict || result==QuestResult.Unknown)
                Need(!p.Suggestions(flow).Any(),"unreliable suggestion");
            return fact;
        }
        static void Pilot()
        {
            const QuestResult active=QuestResult.Active,done=QuestResult.Completed,unknown=QuestResult.Unknown;
            const string scroll="燭堡的法爾比｜找回卷軸",bank="龍矛｜蒂拉的押金",garden="重建斷手之塔植物園";
            const string baron="光輝之心騎士團｜男爵與農民的紛爭",escort="光輝之心騎士團｜提瑞安娜與真假教父";
            const string castle="從獨林鎮到瑪路拉德城堡",hobart="霍巴為何替誘惑大師帶路";
            Case("Scroll",delegate {
                Expect(BG,scroll,active,"SCRL75","HELPFIREBEAD=1");
                Expect(BG,scroll,done,"HELPFIREBEAD=2","HELPFIREBEAD=2");
                Expect(BG,scroll,unknown,"","HELPFIREBEAD=1","HELPFIREBEAD=2");
                Expect(BG,scroll,unknown,"");
            });
            Case("TeeraReceipt",delegate {
                var paid=Expect(BG,bank,active,"BD_TEERA_DEPOSITED=1","BD_TO_THE_BANK=1","BD_TEERA_DEPOSITED=1");
                Need(paid.EvidenceStep==null && !paid.En.Contains("reimbursed"),"guessed whose money");
                Expect(BG,bank,active,"BD_ZELMA_PICKPOCKETED=1","BD_TO_THE_BANK=1","BD_TEERA_DEPOSITED=1","BD_ZELMA_PICKPOCKETED=1");
                Need(Expect(BG,bank,done,"BD_TO_THE_BANK=2","BD_TO_THE_BANK=2","BD_TEERA_DEPOSITED=1").EvidenceStep==null,"guessed reply");
                Need(Expect(BG,bank,unknown,"","BD_TO_THE_BANK=3","BD_TEERA_DEPOSITED=1").Conflict,"impossible report");
                Expect(BG,bank,unknown,"","BD_TO_THE_BANK=1","BD_TEERA_DEPOSITED=0","BD_TEERA_DEPOSITED=1");
            });
            Case("PaladinScope",delegate {
                Expect(Amn,baron,active,"PALADINPLOT=8","PALADINPLOT=8");
                Expect(Amn,baron,unknown,"","PALADINPLOT=22");
                Expect(Amn,escort,unknown,"","PALADINPLOT=10");
            });
            Case("Escort",delegate {
                var common=Expect(Amn,escort,active,"PALADINPLOT=22","PALADINPLOT=22");
                Need(common.EvidenceStep==null && common.En.Contains("unconfirmed"),"assumed false guardian");
                Expect(Amn,escort,QuestResult.Failed,"PALADINGIRLDEAD=2","PALADINPLOT=22","PALADINGIRLDEAD=2");
                Expect(Amn,escort,done,"PALADINPLOT=21","PALADINPLOT=21");
            });
            Case("Keldorn",delegate {
                const string name="凱東｜三種隊內衝突";
                var f=Expect(Amn,name,active,"EDWINKELDORNFIGHT=1","VICONIAKELDORNFIGHT=2","EDWINKELDORNFIGHT=1");
                Need(f.En.Contains("VICONIAKELDORNFIGHT=2") && f.En.Contains("death"),"lost parallel outcome or ambiguity");
                Need(Expect(Amn,name,done,"ANOMENKELDORNFIGHT=2","ANOMENKELDORNFIGHT=2").EvidenceStep==null,"invented victor");
            });
            Case("Summon",delegate {
                const string name="巴爾王座｜召喚艾黎與重逢";
                Expect(Amn,name,active,"AERIESUMMONED=1","AERIESUMMONED=1");
                var f=Expect(Amn,name,done,"AERIESUMMONED=2","AERIESUMMONED=2");
                Need(f.EvidenceStep==null && f.En.Contains("party"),"guessed recruitment");
            });
            Case("Garden",delegate {
                string[] supplies={"ARBOR_WATER=1","ARBOR_BIRDS=1","ARBOR_SQUIRRELS=1","ARBOR_SEEDS=1"};
                for(int mask=0;mask<16;mask++)
                {
                    var rows=supplies.Where((s,i)=>(mask&(1<<i))!=0).Concat(new[]{"ARBORQUESTGIVEN=1"}).ToArray();
                    var f=Expect(Ice,garden,mask==15 ? done : active,(rows.Length-1)+"/4",rows);
                    foreach(string item in supplies.Except(rows)) Need(f.En.Contains(item.Split('=')[0]),"missing outstanding "+item);
                }
                Expect(Ice,garden,unknown,"","ARBOR_WATER=2","ARBOR_BIRDS=1");
            });
            Case("Well",delegate {
                var f=Expect(Ice,"井裡有人嗎？",done,"HAILEE_JOKE=4","HAILEE_JOKE=4");
                Need(f.EvidenceStep==null && f.En.Contains("unconfirmed"),"guessed parent");
            });
            Case("Arrival",delegate {
                Expect(Ice,castle,active,"MASTER_QUEST=1","MASTER_QUEST=1");
                Expect(Ice,castle,done,"MASTER_QUEST=2","MASTER_QUEST=2");
                Expect(Ice,castle,unknown,"","MASTER_QUEST=7");
            });
            Case("Hobart",delegate {
                Expect(Ice,hobart,active,"MASTER_QUEST=3","MASTER_QUEST=3");
                Expect(Ice,hobart,done,"HOBART_KEEP=1","MASTER_QUEST=3","HOBART_KEEP=1");
                Expect(Ice,hobart,unknown,"","MASTER_QUEST=1");
            });
            Case("Isolation",delegate {
                var f=Map(BG,scroll);
                var rows=Fields("HELPFIREBEAD=1");
                rows.Set("HELPFIREBEAD",2);
                var p=new QuestProgress(BG,rows,null,indexes[BG]);
                Need(p.Read(f,0,2).Result==active && rows.HasChanges && rows.Find("HELPFIREBEAD").Value==2,"draft changed progress");
                Need(!new QuestProgress(Amn,rows,null,indexes[Amn]).Aggregate(f),"foreign game");
                Need(!p.Aggregate(new QuestFlow(QuestBook.Expansion,f.Title,f.Summary,f.Steps)),"foreign book");
                foreach(var index in new[]{null,indexes[Amn]})
                {
                    var missing=new QuestProgress(BG,rows,null,index);
                    Need(missing.Read(f,0,2).Triggered==null && !missing.Suggestions(f).Any(),"missing local proof");
                }
            });
        }

        static void Single(string game,string title,string input,QuestResult result)
        {
            Case(input,delegate {
                var flow=Map(game,title);
                var key=input.Split('=')[0];
                var fact=Expect(game,title,result,input,input);
                if(result==QuestResult.Unknown) Need(fact.Eligible==true,"expected verified condition, not a guessed event");
                Expect(game,title,QuestResult.Unknown,"");
                Expect(game,title,QuestResult.Unknown,"",key+"=2147483647");
                var p=new QuestProgress(game,Fields(input),null,null);
                Need(!p.Read(flow,0,2).Triggered.HasValue && !p.Suggestions(flow).Any(),"index missing");
                Need(!p.Aggregate(new QuestFlow(QuestBook.Both,flow.Title,flow.Summary,flow.Steps)),"wrong campaign");
                var foreign=new QuestProgress(game,Fields(input),null,indexes[game==BG ? Amn : BG]);
                Need(!foreign.Read(flow,0,2).Triggered.HasValue && !foreign.Suggestions(flow).Any(),"wrong game index");
                foreach(var step in flow.Steps)
                {
                    string tag=key+"="+step.Value;
                    var rows=Fields(tag);
                    rows.Set(key,2147483647);
                    var reader=new QuestProgress(game,rows,null,indexes[game]);
                    var summary=reader.Read(flow,0,2);
                    Need(summary.Zh.Contains(tag) && summary.En.Contains(tag),tag+" lacks proof "+summary.En);
                    Need(rows.HasChanges && rows.Find(key).Value==2147483647,tag+" changed draft");
                    var targets=reader.Suggestions(flow);
                    Need(targets.Length<=1 && targets.All(i=>summary.Result==QuestResult.Active &&
                        flow.Steps[i]!=step && reader.VerifiedTarget(flow.Steps[i])),tag+" unsupported next step");
                    Need(summary.EvidenceStep==null || summary.EvidenceStep==step,tag+" wrong saved step");
                    checkedValues++;
                }
            });
        }
        static void Singles()
        {
            Single(BG,"龍矛｜雷德的搬箱差事","BD_SDD311_MOVING_CRATES=5",QuestResult.Completed);
            Single(BG,"龍矛｜赫夫達爾的幸運靴","BD_SDD328_LUCKYCHARM=4",QuestResult.Completed);
            Single(BG,"龍矛｜蒙施與哨衛放行","BD_MUNSCH_PLOT=6",QuestResult.Completed);
            Single(BG,"龍矛｜艾琳與失蹤的丈夫","BD_AILEENS_HUSBAND=4",QuestResult.Completed);
            Single(BG,"龍矛｜加拉森的難民委託","BD_REFUGEES=3",QuestResult.Completed);
            Single(BG,"龍矛｜塔吉克能否救馬","BD_210_TAJIK_HELP=2",QuestResult.Unknown);
            Single(BG,"龍矛｜坦帕斯神像的修復","BD_FOEHAMMER_BLESSING=2",QuestResult.Completed);
            Single(BG,"龍矛｜攔路者與買路錢","BD_URE10=1",QuestResult.Active);
            Single(BG,"龍矛｜佛西的工班與地道障礙","BD_PHOSSEY_PLOT=8",QuestResult.Completed);
            Single(BG,"龍矛｜行軍各營地的儲物箱","BD_PLAYERCHEST=2",QuestResult.Active);
            Single(BG,"龍矛｜維康妮亞的開場和招募","BD_VICONIA_JOIN=2",QuestResult.Active);
            Single(BG,"布朗溫｜市集的石像","BRANWEN_FREED=2",QuestResult.Completed);
            Single(BG,"那西凱｜喬瑟夫的綠岩戒指","HELPNASHKELLWOMAN=3",QuestResult.Completed);
            Single(BG,"本篇｜章節與魔寵對話","CHAPTER=3",QuestResult.Unknown);
            Single(BG,"狼人之島｜伊佛特尋找伊凡","EVALTQUEST=2",QuestResult.Completed);
            Single(BG,"瑟瑞拉｜道爾頓在塔中的下落","THERELLA=2",QuestResult.Active);
            Single(BG,"塔瑪｜石像與復原","TAMAH_FREED=2",QuestResult.Completed);
            Single(BG,"貝佛力克｜談不攏及再議","BREVLIKROBBED=1",QuestResult.Active);
            Single(BG,"加瑞克與喜兒可｜三個開場報價","SILKEPAYMENT=300",QuestResult.Active);
            Single(BG,"費加斯｜天使石戒指的委託","FERGUS1=2",QuestResult.Completed);
            Single(BG,"布寧｜清剿半食人魔","HELPBJORNIN=1",QuestResult.Completed);
            Single(BG,"蓋瑟｜以榍石交換預言","HELPGAXIR=2",QuestResult.Completed);
            Single(BG,"奧都林南｜找回失物護符","HELPORDULINIAN=2",QuestResult.Completed);
            Single(BG,"德莉恩｜帶回瀑布下的小貓","HELPDRIENNE=1",QuestResult.Completed);
            Single(BG,"橡樹旁的樹靈｜詢問救樹的回報","ASKEDDRYAD=2",QuestResult.Active);
            Single(BG,"柯達｜漁場與海妖女西爾","HELPCORDYR=2",QuestResult.Completed);
            Single(BG,"友善之臂｜接下並歸還金色泡褲","GOLDENPANTALOONS=2",QuestResult.Completed);
            Single(BG,"奈菲兒｜阿肯恩的血玉髓護身符","HELPNEMPHRE=2",QuestResult.Completed);
            Single(BG,"奎恩｜涅斯特留下的匕首","HELPQUINN=2",QuestResult.Completed);
            Single(BG,"雪拉｜蕾拉委託尋找的未知巨典","HELPSHAELLA=2",QuestResult.Completed);
            Single(BG,"胡瑞可｜清除法特怪並救下乳牛","XVARTSDEAD=8",QuestResult.Unknown);
            Single(BG,"那西凱與披風森林｜瓦羅的消息","NASHKELLADVENTURES=3",QuestResult.Completed);
            Single(BG,"齊馮與維康妮亞｜在隊衝突","KIVANFIGHT=1",QuestResult.Active);
            Single(BG,"提亞斯與奎里｜相見時的決裂","TIAXFIGHT=1",QuestResult.Active);
            Single(BG,"多茂子｜城中交涉到末段放行","TAMOKOMOVE=4",QuestResult.Completed);
            Single(BG,"里爾薩｜下葬與回報的兩條路","BURY_RILSA=4",QuestResult.Completed);
            Single(BG,"拉薩德｜那西凱初遇與暗月線索","RASAAD_PLOT=3",QuestResult.Active);
            Single(Amn,"巴爾王座｜拉薩德的關係對話","RASAADROMANCEACTIVE=2",QuestResult.Unknown);
            Single(Amn,"巴爾王座｜赫克塞特的戀愛談話","HEXXATTOBLOVETALKS=1",QuestResult.Active);
            Single(Amn,"巴爾王座｜多恩將哈瓦里安寫進神罰錄","OHD_INSCRIBED_SAEMON=2",QuestResult.Completed);
            Single(Amn,"巴爾王座｜仙黛祭司的交涉","TALKEDONCESENPRI=1",QuestResult.Completed);
            Single(Amn,"多恩｜騎士團、特普芬與庇護者","OHD_PLOT=-1",QuestResult.Failed);
            Single(Amn,"赫克塞特｜卡賓娜的兩次委託","OHH_CABRINA=11",QuestResult.Completed);
            Single(Amn,"瑪茲｜了解戈爾夫的決鬥","GORFMAZZYTALK1=1",QuestResult.Active);
            Single(Amn,"阿諾門｜自行赴騎士團受審","ANOMENTRIALONOWN=2",QuestResult.Active);
            Single(Amn,"幽暗地域｜替來客預先向杜爾加商人打招呼","DROWGUEST=1",QuestResult.Completed);
            Single(Amn,"布林羅島｜吉妮亞的離島請求","HELPGINIA=3",QuestResult.Completed);
            Single(Amn,"吉斯洋基銀劍｜庫魯因追索劍刃","KRUINTALKED=1",QuestResult.Completed);
            Single(Amn,"風矛之丘｜預先拆穿莎米亞的伏擊","SAMIAPREEMPTED=1",QuestResult.Completed);
            Single(Amn,"烏瑪丘陵｜洛伊德追問馬道夫的誤會","MADULFMISTAKE=2",QuestResult.Completed);
            Single(Amn,"跨代｜黃金泡褲的開場紀錄","BG1PANTALOONS=1",QuestResult.Completed);
            Single(Amn,"傑米恩｜尋找擬形怪之血","JERMIENJOB=2",QuestResult.Completed);
            Single(Amn,"涅拉｜海耶斯的遺物","OHN_HAYES_DROP=1",QuestResult.Completed);
            Single(Amn,"涅拉｜諾克托製作爐火護身符","OHN_KNOCKTOR_PLOT=4",QuestResult.Completed);
            Single(Amn,"涅拉｜避難所的侏儒國王","OHN_KING_PLOT=1",QuestResult.Completed);
            Single(Amn,"涅拉｜巴拉尋回八隻貓與第九隻丁斯","OHN_BARAD_PLOT=3",QuestResult.Active);
            Single(Amn,"涅拉｜梅勒斯的髮箍和木馬項鍊","OHN_MERETH_PLOT=4",QuestResult.Active);
            Single(Amn,"涅拉｜避難所攻擊與部分居民敵對","OHN_REFUGE_HOSTILE=1",QuestResult.Completed);
            Single(Amn,"涅拉｜被焚避難所的居民可否互動","OHN_REFUGE_INACTIVE=1",QuestResult.Completed);
            Single(Amn,"涅拉｜瑞金那的較量與饒命","OHN_REGI_PLOT=7",QuestResult.Completed);
            Single(Ice,"暗霜之地的黑冰鍛造","MADE_TIERNON_WEAPON=2",QuestResult.Completed);
            Single(Ice,"東避風港的商人委託","GASPAR_QUEST=3",QuestResult.Completed);
            Single(Ice,"東避風港的雕刻工坊","APSEL_QUEST=3",QuestResult.Completed);
            Single(Ice,"東避風港湖畔的夢境","SIREN_QUEST=2",QuestResult.Active);
            Single(Ice,"庫達哈山口的食人魔","GHEREG_HEAD=3",QuestResult.Completed);
            Single(Ice,"龍之眼營救鐵匠的兒子","SHEEMISH_ESCAPE=3",QuestResult.Completed);
            Single(Ice,"龍之眼的橋上決鬥","CDPRESIODUEL=2",QuestResult.Active);
            Case("Counter",delegate {
                const string title="胡瑞可｜清除法特怪並救下乳牛";
                foreach(int v in new[]{0,7,8,9})
                {
                    var result=Expect(BG,title,QuestResult.Unknown,"XVARTSDEAD="+v,"XVARTSDEAD="+v);
                    Need(result.Eligible==(v==9 ? (bool?)null : v==8),"threshold "+v);
                }
            });
            Case("ZeroAndReverse",delegate {
                Expect(BG,"奧都林南｜找回失物護符",QuestResult.Active,"HELPORDULINIAN=1","HELPORDULINIAN=1");
                Expect(BG,"齊馮與維康妮亞｜在隊衝突",QuestResult.Unknown,"KIVANFIGHT=0","KIVANFIGHT=0");
                Expect(BG,"提亞斯與奎里｜相見時的決裂",QuestResult.Unknown,"TIAXFIGHT=0","TIAXFIGHT=0");
                Expect(Amn,"傑米恩｜尋找擬形怪之血",QuestResult.Unknown,"JERMIENJOB=0","JERMIENJOB=0");
                Expect(BG,"布寧｜清剿半食人魔",QuestResult.Active,"HELPBJORNIN=2","HELPBJORNIN=2");
                Expect(BG,"龍矛｜赫夫達爾的幸運靴",QuestResult.Failed,"BD_SDD328_LUCKYCHARM=6","BD_SDD328_LUCKYCHARM=6");
            });
            Case("AllSingleValues",delegate {
                Need(checkedValues==219,"checked "+checkedValues+" of 219");
                var flow=Map(Ice,"東避風港的雕刻工坊");
                var p=new QuestProgress(Ice,Fields("APSEL_QUEST=2"),null,indexes[Ice]);
                Need(p.Suggestions(flow).SequenceEqual(new[]{1}) && flow.Steps[1].Value==1,"deferred request");
                Need(Expect(Ice,"東避風港湖畔的夢境",QuestResult.Completed,"SIREN_QUEST=4","SIREN_QUEST=4").EvidenceStep==null,"guessed route");
                var tamoko=Expect(BG,"多茂子｜城中交涉到末段放行",QuestResult.Active,"TAMOKOMOVE=2","TAMOKOMOVE=2");
                Need(tamoko.EvidenceStep==null && tamoko.Zh.Contains("TAMOKO3.DLG"),"guessed Tamoko dialogue");
            });
        }

        static SaveData Saved(string key,int n)
        {
            var data=SaveData.Parse((byte[])sample.Clone());
            data.Globals.Set(key,n);
            return SaveData.Parse(data.Bytes);
        }
        static SaveData Scroll(int n) {return Saved("HELPFIREBEAD",n);}
        static void ReverseScreen()
        {
            const string key="HELPBJORNIN";
            var data=Saved(key,2);
            data.Globals.Set(key,1);
            var before=data.Bytes.ToArray();
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(BG,data,null,null).ToArray(),NpcPortrait.For(BG));
            using(var font=new Font("Microsoft JhengHei UI",10f))
            using(var d=new QuestFlowDialog(font,BG,QuestFlow.For(BG),StoryCatalog.Story(BG).ToArray(),
                key,"Test",null,data.Globals,null,true,indexes[BG],actors,null,null,new UiLanguage(null)))
            {
                d.SetEvidence(data,indexes[BG]);
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new Point(-6000,-6000);
                d.ShowInTaskbar=false;d.Show(); Application.DoEvents();
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                var detail=d.Controls.Find("FlowDetail",true).Single();
                var next=(Button)d.Controls.Find("FlowNextHint",true).Single();
                var current=(Button)d.Controls.Find("FlowCurrent",true).Single();
                Need(current.Enabled && next.Enabled && detail.Text.Contains(key+"=2") &&
                    detail.Text.Contains("進行中"),"wrong reverse-stage progress "+detail.Text);
                var flow=Map(BG,"布寧｜清剿半食人魔");
                Need(d.Controls.Find("FlowNode1",true).Single().AccessibleDescription.Contains("沙漏"),"saved request shows unknown");
                var heading=d.SavedHeading(flow,flow.Steps[0]);
                Need(heading.Contains("已存任務") && heading.Contains("進行中") && !heading.Contains("待核對"),"conflicting guide "+heading);
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=0;
                Need(d.Controls.Find("FlowNode1",true).Single().AccessibleDescription.Contains("問號"),"changed step-level evidence");
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                next.PerformClick();
                Need(d.Selection.Value==1 && detail.Text.Contains(key+"=2"),"lost quest when inspecting reward");
                current.PerformClick();
                Need(d.Selection.Value==2,"wrong saved request");
                ((ComboBox)d.Controls.Find("UiLanguage",true).Single()).SelectedIndex=1;
                Application.DoEvents();
                Need(detail.Text.Contains("Bjornin") && next.Enabled,"English task missing");
                d.SetEvidence(Saved(key,1),indexes[BG]);
                Need(!next.Enabled && detail.Text.Contains("Completed") && detail.Text.Contains(key+"=1"),"reward still pending");
                Need(d.Controls.Find("FlowNode2",true).Single().AccessibleDescription.Contains("Check · Completed") &&
                    !d.Controls.Find("FlowNode1",true).Single().AccessibleDescription.Contains("Completed"),"wrong completed marker");
                d.SetEvidence(Saved(key,2),null);
                Need(!next.Enabled && !current.Enabled,"suggestion without index");
                d.SetEvidence(Saved(key,2),indexes[BG]);
                Need(next.Enabled && detail.Text.Contains(key+"=2"),"reverse-stage rollback");
                Need(before.SequenceEqual(data.Bytes) && data.Globals.HasChanges && data.Globals.Find(key).Value==1,"changed draft");
            }
        }
        static void Screen()
        {
            var data=Scroll(1);
            var actor=data.Actors.First(a=>new Inventory(a.Creature).Entries.Any(e=>e.Slots.Count>0));
            var entry=new Inventory(actor.Creature).Entries.First(e=>e.Slots.Count>0);
            int offset=BitConverter.ToInt32(actor.Creature,0x2bc)+20*entry.Index;
            Array.Clear(actor.Creature,offset,8);
            Encoding.ASCII.GetBytes("SCRL75").CopyTo(actor.Creature,offset);
            data=SaveData.Parse(data.Bytes);
            data.Globals.Set("HELPFIREBEAD",2);
            var before=data.Bytes.ToArray();
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(BG,data,null,null).ToArray(),NpcPortrait.For(BG));
            using(var font=new Font("Microsoft JhengHei UI",10f))
            using(var d=new QuestFlowDialog(font,BG,QuestFlow.For(BG),StoryCatalog.Story(BG).ToArray(),
                "HELPFIREBEAD","Test",null,data.Globals,null,true,indexes[BG],actors,null,null,new UiLanguage(null)))
            {
                d.SetEvidence(data,indexes[BG]);
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new Point(-6000,-6000);
                d.ShowInTaskbar=false;d.Show(); Application.DoEvents();
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                var detail=d.Controls.Find("FlowDetail",true).Single();
                var next=d.Controls.Find("FlowNextHint",true).Single();
                Need(detail.Text.Contains("進行中") && detail.Text.Contains("SCRL75"),"saved quest missing "+detail.Text);
                Need(d.Controls.Find("FlowNode1",true).Single().AccessibleDescription.Contains("沙漏"),"scroll marker unknown");
                Need(next.Enabled,"no scroll target");
                ((Button)next).PerformClick();
                Need(d.Selection.Value==2,"wrong next step");
                ((Button)d.Controls.Find("FlowCurrent",true).Single()).PerformClick();
                Need(d.Selection.Value==1,"wrong saved step");
                ((ComboBox)d.Controls.Find("UiLanguage",true).Single()).SelectedIndex=1;
                Application.DoEvents();
                Need(detail.Text.Contains("In progress") && detail.Text.Contains("SCRL75"),"English summary");
                d.SetEvidence(Scroll(2),indexes[BG]);
                Need(detail.Text.Contains("Completed") && !next.Enabled,"stale direction");
                d.SetEvidence(Scroll(1),indexes[BG]);
                Need(detail.Text.Contains("In progress") && data.Globals.HasChanges,"rollback or draft lost");
                Need(before.SequenceEqual(data.Bytes) && data.Globals.Find("HELPFIREBEAD").Value==2,"draft edited by view");
            }
        }
        static bool Has(string game,string title)
        {
            return new QuestProgress(game,Fields(),null,indexes[game]).Aggregate(Map(game,title));
        }
        static void Existing()
        {
            Need(Has(Amn,"艾黎｜戀愛資格與關係"),"lost AERIEMATCH");
            Need(Has(Amn,"賈希拉｜戀愛資格與豎琴手事件"),"lost JAHEIRAMATCH");
            Need(Has(Amn,"維康妮亞｜暫別、名聲與戀愛"),"lost VICONIAMOVE");
            Need(Has(Amn,"阿諾門｜受審前後的戀愛對話"),"lost ANOMENMATCH");
            Need(Has(Amn,"海爾達利與艾黎｜兩位同伴的感情"),"lost HAERDALISROMANCEACTIVE");
            Need(Has(Amn,"涅拉｜一代回憶與二代重逢"),"lost NEERA_ROMANCE");
            Need(Has(Amn,"涅拉｜安姆關係與避難所話題"),"lost NEERAROMANCEACTIVE");
            Need(Has(Amn,"拉薩德｜一代戀愛的重逢"),"lost RASAAD_ROMANCE");
            Need(Has(Amn,"拉薩德｜感情進展與傾訴"),"lost RASAADROMANCEACTIVE");
            Need(Has(Amn,"多恩｜一代的熟識與安姆的感情"),"lost DORN_ROMANCE_2");
            Need(Has(Amn,"赫克塞特｜安姆的戀愛對話"),"lost HEXXATROMANCEACTIVE");
            Need(Has(Amn,"地獄試煉｜傲慢與守護者召龍"),"lost PLAYER1PRIDE");
            Need(Has(Amn,"地獄試煉｜自私與代價的承受者"),"lost PLAYER1SELFISH");
            Need(Has(Amn,"地獄終局｜五滴巴爾之淚與艾瑞尼卡斯決戰"),"lost TEARDOOR");
            Need(Has(Amn,"賈希拉｜普羅耶的詛咒"),"lost JAHEIRACURSED");
            Need(Has(Amn,"凱東｜宅邸會面與暫別"),"lost KELDORNPASSESHOUSE");
            Need(Has(Amn,"涅拉｜避難所從開放到被焚"),"lost OHN_PLOT");
            Need(Has(Amn,"布林羅島｜見海盜首領與法術要塞"),"lost ASYLUMPLOT");
            Need(Has(Amn,"救援愛蒙｜影賊或芭荻"),"lost SHADOWWORK");
            Need(Has(Amn,"阿諾門｜騎士團審判"),"lost ANOMENGOESTRIAL");
            Need(Has(Amn,"觀察者堡壘｜深淵魔王與奧德倫"),"lost ZGARODR1JOB");
            Need(Has(BG,"披風森林｜撤離與淹沒礦坑"),"lost FLOODED");
            Need(Has(Amn,"巴爾王座｜仙黛與阿巴濟戈的兩次結算"),"lost ENCLAVE");
            Need(Has(Amn,"巴爾王座｜村長求援與亞珊娜行刑"),"lost ASANAPLOT");
            Need(Has(Amn,"巴爾王座｜袖珍位面第一場試煉"),"lost BEGINCHALLENGE1");
            Need(Has(Amn,"巴爾王座｜袖珍位面其餘試煉與總結算"),"lost BEGINCHALLENGE2");
            Need(Has(Amn,"巴爾王座｜熾天神侍會談與最終選擇"),"lost TALKEDTOSOLAR");
            Need(Has(Ice,"湖邊的怪物與達米恩的魚"),"lost DAMIEN_QUEST");
            Need(Has(Ice,"東避風港的老傑德"),"lost DRUNK_QUEST");
            Need(Has(Ice,"領主的往事、洞窟傳送門與王座廳"),"lost MASTER_QUEST");
            Need(Has(Ice,"寒冬之心｜從庫達哈到太古巨龍島"),"lost HJOLLDER_QUEST");
            Need(Has(BG,"龍矛｜橋頭堡開戰與結算"),"lost BD_BF_ATTACK");
            Need(Has(BG,"龍矛｜離開一代主線後的龍矛開場"),"lost SOD_FROMIMPORT");
            Need(Has(BG,"龍矛｜公爵宮殿致詞與行軍"),"lost BD_FINAL_SPEECH");
            Need(Has(BG,"龍矛｜凱拉與拜萊菲特的最後抉擇"),"lost BD_CAELAR_FATE");
            Need(Has(BG,"龍矛｜卡立德給賈希拉的項鏈"),"lost BD_SDD223");
            Need(Has(BG,"龍矛｜科溫的同行與戀愛對話"),"lost BD_CORWIN_ROMANCEACTIVE");
            Need(Has(BG,"龍矛｜多恩的同行與戀愛對話"),"lost BD_DORN_ROMANCEACTIVE");
            Need(Has(BG,"龍矛｜格林特的戀愛資格與回答"),"lost BD_GLINT_ROMANCECHECK");
            Need(Has(BG,"龍矛｜涅拉的戀愛資格與回答"),"lost BD_NEERA_ROMANCECHECK");
            Need(Has(BG,"龍矛｜拉薩德的戀愛資格與回答"),"lost BD_RASAAD_ROMANCECHECK");
            Need(Has(BG,"龍矛｜莎法娜的戀愛資格與回答"),"lost BD_SAFANA_ROMANCECHECK");
            Need(Has(BG,"龍矛｜沃格林的戀愛資格與回答"),"lost BD_VOGHILN_ROMANCECHECK");
            Need(Has(BG,"龍矛｜維康妮亞的戀愛對話與抉擇"),"lost BD_VICONIA_ROMANCEACTIVE");
            Need(Has(BG,"法希與崔門｜尋回卡森與復甦"),"lost HELPVARCI");
            Need(Has(BG,"燭堡命案｜指控、逮捕與泰斯拖立爾"),"lost IRONTHRONEMURDER");
            Need(Has(BG,"公爵宮殿到地下神殿｜沙洛佛克的對決"),"lost NOBLEDOPPLE");
            Need(Has(BG,"多恩｜結伴伏擊、克瑞爾與西莫昂"),"lost DORNPLOT");
            Need(Has(BG,"涅拉｜旅途中的戀愛對話"),"lost NEERA_ROMANCE");
            Need(Has(BG,"拉薩德｜月影、索雷姆與兄弟的私人話題"),"lost RASAAD_ROMANCE");
            Need(Has(Amn,"涅拉｜米倫達指定的魯倫麥酒"),"lost OHN_MIRONDA_PLOT");
            Need(Has(Amn,"芭荻｜被擄戀人的墓室救援"),"lost ROMANCEVAMPIRE");
        }
        [STAThread]
        static int Main(string[] args)
        {
            if(args.Length!=5 || (args[4]!="pilot" && args[4]!="all"))
                throw new ArgumentException("BGEE BG2EE IWDEE 4.cloud pilot|all");
            bool all=args[4]=="all";
            var bytes=File.ReadAllBytes(args[3]);
            sample=Slot.ReadGam(args[3]);
            int i=0;
            foreach(string game in new[]{BG,Amn,Ice})
            {
                var ix=WorldReferences.Load(args[i++],"en_US");
                Need(ix.Readable && !ix.Incomplete,"index "+game);
                indexes.Add(game,ix);
                books.Add(game,QuestFlow.For(game));
            }
            Pilot();
            Case("Existing52",Existing);
            Case("QuestScreen",Screen);
            if(all)
            {
                Singles();
                Case("ReverseScreen",ReverseScreen);
            }
            Case("Coverage",delegate {
                int total=0;
                foreach(string game in new[]{BG,Amn,Ice})
                {
                    var reader=new QuestProgress(game,Fields(),null,indexes[game]);
                    int count=books[game].Count(reader.Aggregate);
                    Need(count==(game==BG ? 59 : game==Amn ? 55 : 15),game+" wrong count "+count);
                    Need(books[game].Length==(game==BG ? 213 : game==Amn ? 179 : 53),"catalog size "+game);
                    Console.WriteLine(game+" "+count+"/"+books[game].Length);
                    total+=count;
                }
                Need(total==129,"unexpected total "+total);
            });
            Need(bytes.SequenceEqual(File.ReadAllBytes(args[3])),"input changed");
            Console.WriteLine("Failures "+failures);
            return failures;
        }
    }
}

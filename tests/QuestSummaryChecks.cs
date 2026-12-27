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

        static int repeatedValues;
        static void Repeated(string game,string title,string input,QuestResult expected)
        {
            Case(title,delegate {
                var flow=Map(game,title);
                string key=input.Split('=')[0];
                var active=key.StartsWith("BD_SOD_IMPORT_") ? Expect(game,title,expected,input,input,"BD_HAVE_SOD=1") :
                    Expect(game,title,expected,input,input);
                if(expected==QuestResult.Unknown) Need(active.Eligible==true,"missing condition");
                if(key.StartsWith("BD_SOD_IMPORT_"))
                {
                    var zero=Expect(game,title,QuestResult.Unknown,key+"=0",key+"=0","BD_HAVE_SOD=1");
                    Need(zero.Eligible==null && zero.EvidenceStep==null,"opening item not checked");
                    var blocked=Expect(game,title,QuestResult.Unknown,key+"=0",key+"=0","BD_HAVE_SOD=0");
                    Need(blocked.Blocked && blocked.Eligible==false,"common flag missing");
                    var processed=Expect(game,title,QuestResult.Completed,key+"=2",key+"=2","BD_HAVE_SOD=1");
                    Need(processed.EvidenceStep==null && processed.En.Contains("possession"),"item or node assumed");
                    Expect(game,title,QuestResult.Unknown,"",input);
                }
                Expect(game,title,QuestResult.Unknown,"");
                Expect(game,title,QuestResult.Unknown,"",key+"=2147483647");
                var noIndex=new QuestProgress(game,Fields(input),null,null);
                Need(!noIndex.Read(flow,0,2).Triggered.HasValue && !noIndex.Suggestions(flow).Any(),"no index");
                var wrong=new QuestProgress(game,Fields(input),null,indexes[game==BG ? Amn : BG]);
                Need(!wrong.Read(flow,0,2).Triggered.HasValue && !wrong.Suggestions(flow).Any(),"foreign index");
                Need(!wrong.Aggregate(new QuestFlow(flow.Book,title,flow.Summary,flow.Steps)),"substitute map");
                foreach(var group in flow.Steps.Where(s=>s.Value.HasValue).GroupBy(s=>s.Value.Value))
                {
                    string tag=key+"="+group.Key;
                    var rows=key.StartsWith("BD_SOD_IMPORT_") ? Fields(tag,"BD_HAVE_SOD=1") : Fields(tag);
                    rows.Set(key,2147483647);
                    var p=new QuestProgress(game,rows,null,indexes[game]);
                    var f=p.Read(flow,0,2);
                    Need(f==p.Read(flow,flow.Steps.Length-1,2) && f.Zh.Contains(tag) && f.En.Contains(tag),tag+" "+f.En);
                    Need(rows.HasChanges && rows.Find(key).Value==2147483647,tag+" lost draft");
                    if(group.Count()>1) Need(f.EvidenceStep==null,tag+" guessed a route");
                    foreach(int i in p.Suggestions(flow))
                        Need(!f.Terminal && !f.Conflict && f.Triggered==true && p.VerifiedTarget(flow.Steps[i]) &&
                            flow.Steps[i].Value!=group.Key && flow.Steps.Count(s=>s.Value==flow.Steps[i].Value)==1,tag+" invalid next");
                    repeatedValues++;
                }
            });
        }
        static void MultipleSources()
        {
            Repeated(BG,"泰龍｜掘地蟲殼護甲","MAKEARMOR=1",QuestResult.Active);
            Repeated(BG,"燭堡｜富勒的弩矢差事","HELPFULLER=1",QuestResult.Completed);
            Repeated(BG,"燭堡｜菲莉蒂雅的書","HELPPHLYDIA=1",QuestResult.Completed);
            Repeated(BG,"葛克｜找回斗篷","HELPGURKE=2",QuestResult.Completed);
            Repeated(BG,"莎法娜｜海盜的寶藏與同行","PIRATETREASURE=1",QuestResult.Active);
            Repeated(BG,"納達林｜碼頭倉庫的石化蜥蜴","NADARIN=2",QuestResult.Completed);
            Repeated(BG,"莎兒－蒂爾與亞多士｜隊內衝突","ELDOTHFIGHT=1",QuestResult.Active);
            Repeated(BG,"多恩與莎兒－蒂爾｜決鬥","DORN_SHARTEEL_FIGHT=5",QuestResult.Completed);
            Repeated(BG,"燭堡序章｜葛立安的出發話題","TALKEDTOGORION=1",QuestResult.Active);
            Repeated(BG,"科朗與貝蕾芭拿｜女兒的身世","BD_BRIEL_CORAN=1",QuestResult.Completed);
            Repeated(BG,"潔蒂｜掘地蟲狩獵與酬金","HELPGERDE=2",QuestResult.Completed);
            Repeated(BG,"艾伯特｜找回來福","RUFIE=3",QuestResult.Completed);
            Repeated(BG,"布朗與威爾頓｜幫助農家的捐贈","GAVEANKHEG=1",QuestResult.Completed);
            Repeated(BG,"傑瑞德｜北極熊的遭遇","HELPJARED=1",QuestResult.Completed);
            Repeated(BG,"泰藍提爾｜法師傳聞與等待頭骨時的交易","RUMORTALKTHALAN=1",QuestResult.Active);
            Repeated(BG,"火酒橋與烏卡斯特｜古代盔甲的兩條去處","BD_KNIGHT_QUEST=1",QuestResult.Completed);
            Repeated(BG,"奧波雷克｜冒領灰狼賞金及後續對質","GREYWOLF=1",QuestResult.Active);
            Repeated(BG,"龍矛｜路上遇到問路旅人","BD_URE7=4",QuestResult.Completed);
            Repeated(BG,"龍矛｜汩汩與線線的通行交涉","BD_SDD700_GF=3",QuestResult.Completed);
            Repeated(BG,"龍矛｜森德林、梅洛穆與兩匹馬","BD_210_STATUS=3",QuestResult.Active);
            Repeated(BG,"龍矛｜多恩獲釋後的同行與營地安排","BD_DORN_JOIN=1",QuestResult.Active);
            Repeated(BG,"龍矛｜提亞斯初談與科溫的後續話題","BD_SPOKEN_TIAX=1",QuestResult.Completed);
            Repeated(BG,"龍矛｜阿莎蒂爾的單挑","BD_ASHA_DUEL=-1",QuestResult.Failed);
            Repeated(BG,"龍矛｜斯特倫克與召出的海仙女","BD_PC_MET_STRUNK=1",QuestResult.Active);
            Repeated(BG,"龍矛｜城堡內劫掠的處置","BD_SDD1248_PLOT=3",QuestResult.Completed);
            Repeated(Amn,"明斯克與艾德溫｜隊內衝突","EDWINMINSCFIGHT=2",QuestResult.Completed);
            Repeated(Amn,"安姆｜從使魔的建議查章節","CHAPTER=3",QuestResult.Unknown);
            Repeated(Amn,"跨代｜龍矛物品的共同條件","BD_HAVE_SOD=1",QuestResult.Unknown);
            Repeated(Amn,"跨代｜虛空之劍 +3的龍矛紀錄","BD_SOD_IMPORT_01=1",QuestResult.Active);
            Repeated(Amn,"跨代｜虛空之錘 +3的龍矛紀錄","BD_SOD_IMPORT_02=1",QuestResult.Active);
            Repeated(Amn,"跨代｜烈焰紅袍的龍矛紀錄","BD_SOD_IMPORT_03=1",QuestResult.Active);
            Repeated(Amn,"跨代｜靈巧之刃腰帶的龍矛紀錄","BD_SOD_IMPORT_04=1",QuestResult.Active);
            Repeated(Amn,"跨代｜射手之眼的龍矛紀錄","BD_SOD_IMPORT_05=1",QuestResult.Active);
            Repeated(Amn,"跨代｜杜馬松之盔的龍矛紀錄","BD_SOD_IMPORT_06=1",QuestResult.Active);
            Repeated(Amn,"跨代｜詩人之帽的龍矛紀錄","BD_SOD_IMPORT_07=1",QuestResult.Active);
            Repeated(Amn,"跨代｜嚙咬者 +2的龍矛紀錄","BD_SOD_IMPORT_08=1",QuestResult.Active);
            Repeated(Amn,"跨代｜糾結的琴弦的龍矛紀錄","BD_SOD_IMPORT_09=1",QuestResult.Active);
            Repeated(Amn,"跨代｜焰拳盾牌 +2的龍矛紀錄","BD_SOD_IMPORT_10=1",QuestResult.Active);
            Repeated(Amn,"跨代｜龍刃 +3的龍矛紀錄","BD_SOD_IMPORT_11=1",QuestResult.Active);
            Repeated(Amn,"明斯克與艾黎｜守護的約定","MINSCWITCH=1",QuestResult.Active);
            Repeated(Amn,"艾德溫｜耐色之卷與墓穴巫妖","EDWINSEESNEVAZIAH=1",QuestResult.Completed);
            Repeated(Amn,"主角據點｜邀請資格與持有紀錄","PLAYERHASSTRONGHOLD=1",QuestResult.Completed);
            Repeated(Amn,"德阿尼斯要塞｜城內領務與羅諾爾圍城","KEEPPLOT=16",QuestResult.Active);
            Repeated(Amn,"碼頭影賊｜蓋蘭交接與影主聯絡處","LINVAIL=1",QuestResult.Active);
            Repeated(Amn,"法術要塞｜敵對善最與成就判斷","YOSHIMO_KILLED_SPELLHOLD=1",QuestResult.Completed);
            Repeated(Amn,"地獄試煉｜貪婪與精靈之劍","PLAYER1GREED=2",QuestResult.Active);
            Repeated(Amn,"地獄試煉｜憤怒與殺戮者化身","PLAYER1WRATH=2",QuestResult.Active);
            Repeated(Amn,"風矛之丘｜蓋倫帶路與重回小屋","GARTRIG=1",QuestResult.Active);
            Repeated(Amn,"墓園｜把玩具交還威林","WELLYNPEACE=1",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜從開場到最終過場","CHAPTER=9",QuestResult.Active);
            Repeated(Amn,"巴爾王座｜黃金泡褲與三件長褲鍛造","PANTARMORDONE=1",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚阿諾門與重逢","ANOMENSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚瑟恩與重逢","CERNDSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚艾德溫與重逢","EDWINSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚海爾達利與重逢","HAERDALISSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚賈希拉與重逢","JAHEIRASUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚姚恩與重逢","JANSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚凱東與重逢","KELDORNSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚寇根與重逢","KORGANSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚瑪茲與重逢","MAZZYSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚明斯克與重逢","MINSCSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚娜里亞與重逢","NALIASUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚瓦里格與重逢","VALYGARSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚維康妮亞與重逢","VICONIASUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚多恩與重逢","OHD_DORNSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚涅拉與重逢","OHN_NEERASUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚拉薩德與重逢","OHR_RASAADSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜召喚威爾遜與重逢","OHR_WILSONSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜向命運之靈詢問善最","YOSHIMOSUMMONED=2",QuestResult.Completed);
            Repeated(Amn,"巴爾王座｜艾黎離隊前的態度","AERIEHARDENED=1",QuestResult.Active);
            Repeated(Amn,"巴爾王座｜泰瑟爾軍官宣判與士兵反應","TETHYRBATTLESTART=1",QuestResult.Active);
            Repeated(Amn,"巴爾王座｜墓穴過場與守衛退場","AMGUARDLEAVE=1",QuestResult.Active);
            Repeated(Ice,"多恩地窟下層｜礦坑與避難所","BEORN_QUEST=3",QuestResult.Active);
            Repeated(Ice,"庫達哈的冬狼皮披風與雪猿皮甲","CDPELTS=1",QuestResult.Active);
            Repeated(Ice,"青年的憤怒之斧｜替戰斧安息亡靈","CDYOUNG=8",QuestResult.Completed);
            Repeated(Ice,"獨林鎮的陷阱獵人與守林人","KNOW_EMMERICH=1",QuestResult.Completed);
            Case("SharedEvidence",delegate {
                var armor=Expect(BG,"泰龍｜掘地蟲殼護甲",QuestResult.Unknown,"MAKEARMOR=2","MAKEARMOR=2");
                Need(armor.EvidenceStep==null,"delivery versus expiry");
                Expect(BG,"奧波雷克｜冒領灰狼賞金及後續對質",QuestResult.Unknown,"GREYWOLF=0","GREYWOLF=0");
                foreach(int n in new[]{3,4})
                    Need(Expect(BG,"多恩與莎兒－蒂爾｜決鬥",QuestResult.Unknown,"DORN_SHARTEEL_FIGHT="+n,
                        "DORN_SHARTEEL_FIGHT="+n).Eligible==true,"duel check");
                Need(Expect(Amn,"德阿尼斯要塞｜城內領務與羅諾爾圍城",QuestResult.Unknown,"KEEPPLOT=5",
                    "KEEPPLOT=5").Eligible==true,"land claim check");
                Expect(BG,"莎兒－蒂爾與亞多士｜隊內衝突",QuestResult.Unknown,"ELDOTHFIGHT=0","ELDOTHFIGHT=0");
                Expect(Amn,"巴爾王座｜召喚明斯克與重逢",QuestResult.Active,"MINSCSUMMONED=1","MINSCSUMMONED=1");
                Expect(Amn,"巴爾王座｜向命運之靈詢問善最",QuestResult.Unknown,"","YOSHIMOSUMMONED=1");
                Expect(Amn,"安姆｜從使魔的建議查章節",QuestResult.Unknown,"","CHAPTER=9");
                Expect(Amn,"巴爾王座｜從開場到最終過場",QuestResult.Unknown,"","CHAPTER=3");
                Need(Expect(Amn,"跨代｜虛空之劍 +3的龍矛紀錄",QuestResult.Unknown,"","BD_SOD_IMPORT_01=1","BD_HAVE_SOD=0").Conflict,"missing import conflict");
                Need(repeatedValues==192,"checked "+repeatedValues+" of 192");
            });
        }

        static readonly HashSet<QuestFlow> routeMaps=new HashSet<QuestFlow>();
        static void CheckRoute(string game,string name,string recorded)
        {
            Case(name,delegate {
                var flow=Map(game,name);
                Need(routeMaps.Add(flow),"duplicate route");
                string key=recorded.Split('=')[0];
                var rows=Fields(recorded);
                rows.Set(key,Int32.MaxValue);
                var reader=new QuestProgress(game,rows,null,indexes[game]);
                Need(reader.Aggregate(flow),"missing multi-key rule");
                var f=reader.Read(flow,0,2);
                Need(f==reader.Read(flow,flow.Steps.Length-1,2) && f.Triggered==true && f.Result!=QuestResult.Unknown,
                    "no recorded progress "+recorded+" "+f.En);
                Need(f.Zh.Contains(recorded) && f.En.Contains(recorded) && f.Zh!=f.En,"no bilingual explanation "+recorded);
                Need(rows.Find(key).Value==Int32.MaxValue && rows.HasChanges,"draft overwritten");
                Expect(game,name,QuestResult.Unknown,"");
                Expect(game,name,QuestResult.Unknown,"",key+"=2147483647");
                Expect(game,name,QuestResult.Unknown,"",recorded,recorded);
                foreach(var index in new[]{null,indexes[game==BG ? Ice : BG]})
                {
                    var unknown=new QuestProgress(game,rows,null,index);
                    Need(unknown.Read(flow,0,2).Triggered==null && unknown.Suggestions(flow).Length==0,"invalid index");
                }
                foreach(int i in reader.Suggestions(flow))
                    Need(!f.Terminal && !f.Conflict && reader.VerifiedTarget(flow.Steps[i]),"unproven destination");
            });
        }
        static void Combined()
        {
            CheckRoute(BG,"崔斯特｜海岸的豺狼人","DRIZZTFIGHT=1");
            CheckRoute(BG,"霍根·石刃｜匕首與教派","HURGANQUEST=1");
            CheckRoute(BG,"農夫布朗｜南森的下落","BRUNQUEST=1");
            CheckRoute(BG,"史卡｜七太陽商盟調查","CHECKEDSEVENSUNS=1");
            CheckRoute(BG,"燭堡｜卓平的病牛與解毒藥","TALKEDTODREPPIN=1");
            CheckRoute(BG,"加瑞克與喜兒可｜街頭委託","TALKEDTOGARRICK=1");
            CheckRoute(BG,"莎兒－蒂爾｜單挑及招募","SHARTEELFIGHT=1");
            CheckRoute(BG,"科朗｜翼龍狩獵與凱達斯賞金","CORANWYVERN=1");
            CheckRoute(BG,"路雪琳｜對史萊姆的賭約","HELPLUSSELYN=1");
            CheckRoute(BG,"阿肯恩｜下水道的委託","BD_ARKION_QUEST=1");
            CheckRoute(BG,"那西凱礦坑｜從鎮長、入口到木拉","TALKEDTOMAYOR=1");
            CheckRoute(BG,"劍灣旅途｜三地的抵達標記","ENTEREDBEREGOST=1");
            CheckRoute(BG,"強盜營地｜泰文、萊肯與塔佐克的引介","JOINEDBANDITS=1");
            CheckRoute(BG,"齊馮｜追查塔佐克與復仇動機","BD_KIVANS_REVENGE=1");
            CheckRoute(BG,"卡立德、賈希拉與薩爾｜初遇及那西凱之約","SPOKETOKHALID=1");
            CheckRoute(BG,"亞斯力克｜淹礦期限與隊內異議","MINEFLOOD=1");
            CheckRoute(BG,"史卡｜城門問話與七陽商盟","SPOKENTOSCAR=1");
            CheckRoute(BG,"艾德斯與瑟尼雅｜獵人和德魯伊的爭端","TALKEDTOALDETH=1");
            CheckRoute(BG,"商人協會｜艾德斯引介與布嵐迪拉的調查","ALDETHMOVE=2");
            CheckRoute(BG,"羅山達與馬禮克｜水后神殿和解藥","LOTHANDERMOVE=3");
            CheckRoute(BG,"阿拉托斯與那倫｜盜賊公會的委託與報復","TALKEDTOALATOS=1");
            CheckRoute(BG,"戴瑟爾與伊爾坦｜旅店問話及港務官安置","DELTHYRMOVE=1");
            CheckRoute(BG,"霍山｜港區會面與刺客的回報","HUSAMMOVE=1");
            CheckRoute(BG,"多恩與塔里斯｜隊中約定和港區線索","DORNCDEV=1");
            CheckRoute(BG,"涅拉｜初遇解圍與隊中請求","NEERA_START=1");
            CheckRoute(BG,"涅拉｜阿多伊與洞穴中的紅袍法師","ADOY_MET_PARTY=1");
            CheckRoute(BG,"拉薩德｜索雷姆帶路、伏襲與字條","SORREM_SEVEN_SUNS=3");
            CheckRoute(BG,"拉薩德｜暗月祈求者的選擇","APPLICANTS_CHARGE=1");
            CheckRoute(BG,"銀盾宅邸｜亞多士和史姬的會合","ELDOTHMOVE=1");
            CheckRoute(BG,"艾德溫、戴娜黑與明斯克｜招募、對立及事後交涉","MINSC_WITH_DYNAHEIR=1");
            CheckRoute(BG,"曼達斯｜海圖、登船與返航","METMENDAS=1");
            CheckRoute(BG,"狼人之島｜凱莎的調查與村民的回應","KAISHAS1=1");
            CheckRoute(BG,"狼人之島｜德拉迪爾的船難與魔法書","DRATALK=1");
            CheckRoute(BG,"狼人之島｜尋找皮拉丹","MARAQUEST=1");
            CheckRoute(BG,"狼人之島｜法欣的娃娃","FARTALK=1");
            CheckRoute(BG,"杜拉格之塔｜塔外影片、伊克導覽與結界石","ENTEREDDURLAG=1");
            CheckRoute(BG,"杜拉格之塔｜石棺傳送、石像問答與返回","DURTOMB=1");
            CheckRoute(BG,"拉瑪西斯與瑞其法斯特｜水妖精阿貝拉的去留","HELPRAMAZITH=1");
            CheckRoute(BG,"坦雅與漁民｜祭器爭端與再訪神殿","TENYAHIT=2");
            CheckRoute(BG,"賈藍沙｜以女神經文換解除卷軸","HELPJALANTHA=1");
            CheckRoute(BG,"挖掘場｜查爾斯頓與加勒的選擇","CHARLESTONMOVED=1");
            CheckRoute(BG,"亞麗安娜｜賽狄麥克的委託與反向勒索","AREANAAMOUNT=500");
            CheckRoute(BG,"凱達斯｜巴西勒斯聖徽與翼龍賞金","BASSILUSDEAD=2");
            CheckRoute(BG,"菲爾卡斯｜艾吉儂的斗篷","STARTEDPHEIRKASQUEST=1");
            CheckRoute(BG,"韓桃德｜墓穴匕首及亡者的追討","HELPHENTOLD=1");
            CheckRoute(BG,"龍矛｜遠古石碑與兩位幽靈","BD_124_STATUS=1");
            CheckRoute(BG,"龍矛｜多西婭與營區病患","BD_SDD302_UNCOMMON_COLD=1");
            CheckRoute(BG,"龍矛｜薇達與街頭鬥毆","BD_ROUSERS=1");
            CheckRoute(BG,"龍矛｜夜獵索拉克與塔科斯的盾","BD_123_STATUS=1");
            CheckRoute(BG,"龍矛｜圖林把守的雜居區","BD_SDD705_TURIN=1");
            CheckRoute(BG,"龍矛｜黏液病的治療與補給站謝禮","BD_SDD315=1");
            CheckRoute(BG,"龍矛｜詹姆文的種子及費魯斯克的委託","BD_SDD307=2");
            CheckRoute(BG,"龍矛｜石手、瓦扎布與盜賊的援軍","BD_SDD305_DEN_OF_THIEVES=1");
            CheckRoute(BG,"龍矛｜貝洛斯的表演與米金","BD_BAELOTH_INTRO=1");
            CheckRoute(BG,"龍矛｜格林特重遇普里查德與民兵的委託","BD_SDD215_PRITCHARD=2");
            CheckRoute(BG,"龍矛｜波利歐斯投降與沙洛佛克的劍","BD_PORIOS_SURRENDER=1");
            CheckRoute(BG,"龍矛｜克拉茲墓穴的木乃伊與幽靈","BD_MUMMY_PLOT=1");
            CheckRoute(BG,"龍矛｜都城的密謀與科溫查問","BD_HEARD_SEDITIOUS_TALK=1");
            CheckRoute(BG,"龍矛｜歐菲利斯與存款去向","BD_MET_OPHYLLIS=1");
            CheckRoute(BG,"龍矛｜史姬的身世話題、離營與審訊","BD_SKIE_ENTAR_CAELAR=1");
            CheckRoute(BG,"龍矛｜聯軍與聖戰軍的談判及地下警戒","BD_PC_WILLING_SURRENDER=1");
            CheckRoute(BG,"龍矛｜海夫南與克魯因的秘密","BD_SDD350_DISCOVERED_CABAL=1");
            CheckRoute(BG,"龍矛｜哈拉塔斯拉爾與幽魂罐","BD_HALATA_RELEASED=1");
            CheckRoute(BG,"龍矛｜明斯克和戴娜黑的再會","BD_MINSC_FOLLOWUP=1");
            CheckRoute(BG,"龍矛｜艾德溫的招募交涉與海夫南舊事","BD_EDWIN_JOIN=1");
            CheckRoute(BG,"龍矛｜橋頭堡重遇賈希拉、卡立德與沃格林","BD_VOGHILN_JOIN=1");
            CheckRoute(BG,"龍矛｜莎法娜與科溫的營地相處","BD_SPOKEN_SAFANA=1");
            CheckRoute(BG,"龍矛｜拉薩德重遇與邀請","BD_SPOKEN_RASAAD=1");
            CheckRoute(BG,"龍矛｜格林特的親族消息與霍奇的修靴委託","BD_GLINT_PLOT=1");
            CheckRoute(BG,"龍矛｜米澤娜、她的護身符與父親烏羅德","BD_TALKED_TO_MIZHENA=1");
            CheckRoute(BG,"龍矛｜涅拉的蛛巢線索與材料門檻","BD_FOUND_SPIDER_CAVE=1");
            CheckRoute(BG,"龍矛｜穆爾斯的勇士、同盟與斯勒格","BD_MURSCHAMPION=1");
            CheckRoute(BG,"龍矛｜米金與地精幽魂的召喚、遺物及蛛巢","BD_SDD221=1");
            CheckRoute(BG,"龍矛｜米金與克朗圖的護甲","BD_SDD221_KRUNTUR=1");
            CheckRoute(BG,"龍矛｜米金與巴圖克斯把守的路障","BD_SDD251=1");
            CheckRoute(BG,"龍矛｜斯瑞克斯的謎題與靈魂賭注","BD_THRIX_PLOT=1");
            CheckRoute(BG,"龍矛｜序幕、章節與來源","DREAM=7");
            CheckRoute(BG,"龍矛｜橋頭堡的防禦計畫","BD_BRIDGEFORT_PLOT=5");
            CheckRoute(BG,"龍矛｜犬魔、瑪麗與吊橋","BD_BARGHEST_PLOT=1");
            CheckRoute(BG,"龍矛｜哨衛、巡邏隊與凱赫雷姆","BD_SDD201_MISSING_PATROL=1");
            CheckRoute(BG,"龍矛｜達朗與挖掘場的倖存者","BD_KNOW_DARAN=1");
            CheckRoute(BG,"龍矛｜深脈與冷爐的援軍","BD_DEEPVEIN_TROOPS=1");
            CheckRoute(BG,"龍矛｜綠龍與龍鱗鍛造","BD_GREEN_DRAGON_AWAKE=1");
            CheckRoute(BG,"龍矛｜傑格的虛空之石","BD_205_FORGE_VOIDSTONES=1");
            CheckRoute(BG,"龍矛｜外殼與米金的護甲","BD_205_FORGE_CARAPACE=1");
            CheckRoute(BG,"龍矛｜埋伏鐵匠鋪","BD_JEGG_PLOT=1");
            CheckRoute(BG,"龍矛｜特里姆與驚怖魔","BD_208_STATUS=1");
            CheckRoute(BG,"龍矛｜朱妮婭與死者的身分","BD_SDD222=1");
            CheckRoute(BG,"龍矛｜塔蘭迪斯與妹妹的項鍊","BD_SDD222=4");
            CheckRoute(BG,"龍矛｜半獸人非正規軍與卡瓦","BD_SDD225=1");
            CheckRoute(BG,"龍矛｜營地病患的診察","BD_PATIENT_XERRA=1");
            CheckRoute(BG,"龍矛｜索拉利斯與石魔像","BD_SORALIS_TALK=1");
            CheckRoute(BG,"龍矛｜石碑鳴響與符文","BDMENHI2_RUNE=1");
            CheckRoute(BG,"龍矛｜德·蘭斯的交代與城堡任務","BD_EXPLOSIVES_PLOT=1");
            CheckRoute(Amn,"崔斯特｜返程重逢與芭荻之戰","DRIZZTENCOUNTER=1");
            CheckRoute(Amn,"卓爾城｜救援、眼魔與索勞紛","PLAYERLOOKSLIKEDROW=1");
            CheckRoute(Amn,"娜里亞｜葬禮、拘捕與舉證","NALIAWENTTOFUNERAL=1");
            CheckRoute(Amn,"交易集市｜提瑞斯尋找萊莎","TIRISREFUSED=1");
            CheckRoute(Amn,"海爾達利｜劇團與位面監獄","HAERDALISPLOTSTARTED=1");
            CheckRoute(Amn,"賈希拉｜豎琴手召見與特明斯艾爾","JAHEIRABANDITPLOT=2");
            CheckRoute(Amn,"瑟恩｜舊居、孩子與回到聖林","CERNDIGAROL=1");
            CheckRoute(Amn,"善最｜雷諾爾會面、法術要塞與心臟","YOSHIMOSHADOWTROUBLE=1");
            CheckRoute(Amn,"姚恩｜從被捕到莉薩母女","JANMOVE=1");
            CheckRoute(Amn,"艾德溫｜耐色之卷與迪加丹","EDWINWANTSSCROLL=1");
            CheckRoute(Amn,"神殿區｜調查盲目之眼","BEHOLDERPLOT=1");
            CheckRoute(Amn,"涅拉｜在旅店接應達克薩斯","OHN_TELANA_PLOT=1");
            CheckRoute(Amn,"拉薩德｜雙聖真理與威爾遜","OHR_PLOT=1");
            CheckRoute(Amn,"瑪茲｜帕拉中毒與解藥","PALA=1");
            CheckRoute(Amn,"瑪茲｜戈爾夫的銅冠決鬥","GORFBYSTANDER=3");
            CheckRoute(Amn,"瓦里格｜次元球體與拉沃克回鄉","VALYGARHOME=1");
            CheckRoute(Amn,"寇根｜被洗劫的墓穴與失落書卷","KORGANTOMB=1");
            CheckRoute(Amn,"銅冠旅店｜韓達克和奴隸販子","HENDAKTOLD=1");
            CheckRoute(Amn,"烏瑪丘陵｜村長、狼與影之王","UMARPLOT=1");
            CheckRoute(Amn,"烏瑪丘陵｜馬道夫與村民的聯盟","TALKEDTOMADULF=1");
            CheckRoute(Amn,"風矛之丘｜蓋倫與被擄的孩子","DOMAINPALADINBATTLE=1");
            CheckRoute(Amn,"沙華魚人｜國王平叛或王子的反抗","SAHKNGJOB=1");
            CheckRoute(Amn,"精靈哨站｜神燈、索丹尼斯拉與生命之樹","ELHANFINISHEDSPEAKING=1");
            CheckRoute(Amn,"橋區｜艾吉亞女士的綁架與贖金","TALKEDTOSETHLE=1");
            CheckRoute(Amn,"碼頭區｜康葛斯的石棺和遺骨","USEDCRYPT0331=1");
            CheckRoute(Amn,"德阿尼斯堡｜要塞會合與回報","NALIAMOVE=1");
            CheckRoute(Amn,"碼頭區｜雷諾爾、麥瓦和公會文件","RENALJOB=1");
            CheckRoute(Amn,"法師據點｜泰奧斯、學徒與伏擊","METTEOS=1");
            CheckRoute(Amn,"阿諾門｜收到召回家中的消息","SAERKPLOT=1");
            CheckRoute(Amn,"光輝之心騎士團｜應邀、失格與後續差事","PALADINORDER=1");
            CheckRoute(Amn,"德魯伊聖林｜接掌、平衡委託與援救羅倫","DRUIDSTRONGHOLD=1");
            CheckRoute(Amn,"商貿鎮｜兩家委託的拒絕紀錄","ALIBAKKARREFUSED=1");
            CheckRoute(Amn,"橋區｜許願術冒險與丹尼斯的鑼","WISHQUEST=1");
            CheckRoute(Amn,"娜里亞｜葬禮信使和自行赴約","NALIAMESSAGE=1");
            CheckRoute(Amn,"幽暗地域｜索勞紛的期限與營救過場","SOLNOTALK1=1");
            CheckRoute(Amn,"幽暗地域｜赴眼魔平台與菲里的提醒","UDMOVETOBEHOLDER=1");
            CheckRoute(Amn,"幽暗地域｜向索勞紛表明身分與召喚儀式翻臉","SOLAUFEINLIKES=1");
            CheckRoute(Amn,"幽暗地域｜向深地侏儒借法典、求通行","ASKEDFORBOOK=1");
            CheckRoute(Amn,"幽暗地域｜卓爾看守放人與囚奴去向","DROWSLAVESFREE=1");
            CheckRoute(Amn,"涅拉｜基里克失蹤與母子重逢","OHN_AMANIS_PLOT=1");
            CheckRoute(Amn,"巴爾王座｜雅加－蘇拉與兩顆心臟","MELISSANJOB=1");
            CheckRoute(Amn,"巴爾王座｜馬洛與瑪拉的靈魂","MARLOWEJOB=1");
            CheckRoute(Amn,"巴爾王座｜仙黛巢穴的守衛與終戰","SENDAICUTSCENE1=1");
            CheckRoute(Amn,"巴爾王座｜阿巴濟戈巢穴的眼梗與卷軸","IYCANTHQUEST=1");
            CheckRoute(Amn,"巴爾王座｜巴爾薩札的會面與修道院通路","GUARDBROUGHTBALTHAZAR=1");
            CheckRoute(Amn,"巴爾王座｜阿姆凱薩的走私商店","MONKSPAWNEDSMUGGLERPLOT=1");
            CheckRoute(Amn,"巴爾王座｜薩拉都什的馬提歐案與阿迪克","INFORMERPLOT=1");
            CheckRoute(Amn,"巴爾王座｜赫克塞特與卡賓娜、巫妖的交涉","OHH_CABRINA25=1");
            CheckRoute(Amn,"巴爾王座｜涅拉與薩札斯的競技場交涉","OHN_SZASS_PLOT=1");
            CheckRoute(Amn,"巴爾王座｜梅麗珊在薩拉都什的三次話題","TALKEDSARMEL01=1");
            CheckRoute(Amn,"巴爾王座｜凱瑟指認馬提歐與宅邸的反應","INFORMPLOTCUTACTIVE=1");
            CheckRoute(Amn,"巴爾王座｜阿姆凱薩的弓箭手與傭兵敵對","ARCHERTALK=1");
            CheckRoute(Ice,"東避風港的遠征與失蹤商隊","JOIN_POSSE=3");
            CheckRoute(Ice,"初訪東避風港的坦帕斯神殿","KNOW_EVERARD=1");
            CheckRoute(Ice,"庫達哈旅店與伊丹的遺戒","ALDWIN_STORY=1");
            CheckRoute(Ice,"陰影山谷與克瑞梭雷克之墓","VALE_QUEST=1");
            CheckRoute(Ice,"從被遺忘之神的神殿追往龍之眼","TEMPLE_QUEST=1");
            CheckRoute(Ice,"龍之眼的塔洛娜俘虜","EGENIA_TALKED=1");
            CheckRoute(Ice,"龍之眼的蛇人與心之石","CDTALKEDALBION=1");
            CheckRoute(Ice,"斷手之塔的星盤與心之石","ASTRO1=1");
            CheckRoute(Ice,"凱勒莎的士兵與星盤零件","KAYLESSAQUEST=1");
            CheckRoute(Ice,"多恩地窟上層的學徒與熔爐","BANDOTH_QUEST=1");
            CheckRoute(Ice,"龍牙冰川的逃亡者","GET_KEY=1");
            CheckRoute(Ice,"多恩地窟的督鐸·阿那沙之聲","VOICE_QUEST=1");
            CheckRoute(Ice,"多恩地窟的犀甲蟲盾","LLEW_SHIELD=1");
            CheckRoute(Ice,"六枚徽章與封印","KRILAG_BADGE=1");
            CheckRoute(Ice,"重返東避風港與最終傳送門","POQUELIN_HOSTILE=1");
            CheckRoute(Ice,"十鎮使者與刺殺計畫","KNOW_ASSASSIN=1");
            CheckRoute(Ice,"獨林鎮命案與埃瑪奇的夢魘","KNOW_DOOGAL_STORY=1");
            CheckRoute(Ice,"杜恩一家與製桶生計","AMBERE_FAMILY=1");
            CheckRoute(Ice,"基藍·奈伊與失蹤的阿拉坎德","KNOW_MIRROR_DOOR=1");
            CheckRoute(Ice,"獻給奧克尼公主的冰川玫瑰","MURDAUGH_QUEST=2");
            CheckRoute(Ice,"煩惱思想｜古墓盔甲的交易與真名","KNOW_VEXING=1");
            CheckRoute(Ice,"提爾農的兩件舊裝備","TIERNON_MAKES_SHIELD=2");
            CheckRoute(Ice,"從海莉的線索追查瑟羅家命案","KNOW_PURVIS=1");
            CheckRoute(Ice,"向莫道夫打聽獨林鎮的旅店與神殿","KNOW_KIERAN=1");
            CheckRoute(Ice,"四座高塔與守望騎士墓穴","KNOW_LUREMASTER=1");
            CheckRoute(Ice,"塔中的兩批舊訪客","HARALD_STORY=1");
            CheckRoute(Ice,"瑞凱沙所知的城堡與出路","AR9800_VISITED=1");
            CheckRoute(Ice,"勇氣試煉的六個箱子","AR9705_VISITED=1");
            CheckRoute(Ice,"探索瑪路拉德城堡庭院","AR9700_VISITED=1");
            CheckRoute(Ice,"逐一核對四位守望騎士的石棺","SPAWN_ERRIS=1");
            CheckRoute(Ice,"西南塔的風之謎語","AR9701_VISITED=1");
            CheckRoute(Ice,"東南塔同伴在王座廳的幽影","AR9708_VISITED=1");
            Case("RouteOutcomes",delegate {
                const QuestResult done=QuestResult.Completed,active=QuestResult.Active,unknown=QuestResult.Unknown;
                Expect(BG,"劍灣旅途｜三地的抵達標記",active,"2/3","ENTEREDBEREGOST=1","ENTEREDBALDURSGATE=1");
                Expect(BG,"劍灣旅途｜三地的抵達標記",done,"3/3","ENTEREDBEREGOST=1","ENTEREDBALDURSGATE=1","ENTEREDBANDITCAMP=1");
                Expect(BG,"龍矛｜營地病患的診察",active,"2/3","BD_PATIENT_XERRA=2","BD_PATIENT_YESTIMELL=1","BD_PATIENT_ZIDRAND=2");
                Expect(BG,"龍矛｜營地病患的診察",done,"3/3","BD_PATIENT_XERRA=2","BD_PATIENT_YESTIMELL=2","BD_PATIENT_ZIDRAND=2");
                Expect(Amn,"娜里亞｜葬禮、拘捕與舉證",active,"NALIAARRESTED=1","NALIAWENTTOFUNERAL=1","NALIAARRESTED=1");
                Expect(Amn,"娜里亞｜葬禮、拘捕與舉證",done,"NALIAISAEAPLOTDONE=1","NALIAARRESTED=1","NALIAISAEAPLOTDONE=1");
                Expect(Amn,"商貿鎮｜兩家委託的拒絕紀錄",active,"1/2","ALIBAKKARREFUSED=1","LURRAXOLREFUSED=0");
                Expect(Amn,"商貿鎮｜兩家委託的拒絕紀錄",done,"2/2","ALIBAKKARREFUSED=1","LURRAXOLREFUSED=1");
                Expect(Ice,"提爾農的兩件舊裝備",active,"1/2","TIERNON_MAKES_SHIELD=2","TIERNON_MAKES_SWORD=1");
                Expect(Ice,"提爾農的兩件舊裝備",done,"2/2","TIERNON_MAKES_SHIELD=1","TIERNON_MAKES_SWORD=1");
                Expect(Ice,"六枚徽章與封印",active,"2/6","KRILAG_BADGE=1","JORIL_BADGE=1","GOT_JORIL_BADGE=1");
                Need(Expect(Ice,"基藍·奈伊與失蹤的阿拉坎德",unknown,"","KIERAN_PROTECTED=2","KIERAN_BETRAYED=2").Conflict,"contradictory outcomes");
            });
        }

        static void Branches()
        {
            CheckRoute(BG,"布雷吉｜謎語、神殿與賞金","METBRAGE=1");
            CheckRoute(BG,"貝爾苟斯特的法爾比｜找書與回禮","TALKEDTOFIREBEAD=1");
            CheckRoute(BG,"燭堡｜霍爾的佩劍","OHHULLINPROGRESS=1");
            CheckRoute(BG,"帕度｜尋回失竊的劍","HELPPERDUE=1");
            CheckRoute(BG,"梅立坎｜請泰藍提爾解除變形","TALKEDTOCHICKEN=1");
            CheckRoute(BG,"凱根｜失蹤商隊與約定報酬","KAGAIN_HEARDOFFER=1");
            CheckRoute(BG,"明斯克｜戴娜黑的救援與期限","HELPMINSC=1");
            CheckRoute(BG,"艾德溫｜尋找戴娜黑與死訊","FINDDYNAHEIR=1");
            CheckRoute(BG,"坦雅與漁民｜交還祭器或分道揚鑣","HELPJEBADOH=1");
            CheckRoute(BG,"貝佛力克｜玄奇大廳的委託","REFUSEBREVLIK=1");
            CheckRoute(BG,"伊爾坦｜查鐵王座及前往燭堡","HELPELTAN=1");
            CheckRoute(BG,"布理森與歐布雷克｜翡翠雕像及懸賞","PRISM_WORK_IS_COMPLETE=1");
            CheckRoute(BG,"貝蕾芭拿｜替孩子解除詛咒","BRIELBARAMOVE=1");
            CheckRoute(BG,"娜汀與尤瑞克｜送幸運護符","GIVENEURICQUEST=1");
            CheckRoute(BG,"裘拉克｜取頭骨解除詛咒","HELPGHORAK=1");
            CheckRoute(BG,"佩德林的貓｜帶回戒指或告知死訊","HELPPETRINE=2");
            CheckRoute(BG,"傳茲克｜營地線索、放行與死亡","BD_TRANZIG_LET_GO=1");
            CheckRoute(BG,"拉薩德與加麥茲｜對質與山地收尾","GAMAZ_DEFEATED=1");
            CheckRoute(BG,"狼人之島｜迪藍尼、杜立里與離村密道","DELAINYTALK=1");
            CheckRoute(BG,"杜拉格之塔｜交給「愛」檢查的三道謎題","AVARICE=1");
            CheckRoute(BG,"杜拉格之塔｜受困者與瑞吉羅的交易","DEALWITHBITCH=1");
            CheckRoute(BG,"蕾塔與路易絲｜找出窗外怪影","TALKEDTOLAERTA=1");
            CheckRoute(BG,"秀兒｜親吻、求饒及杜洛司","SHOALHIT=1");
            CheckRoute(BG,"馬格里布｜地精事件與里爾薩","MAGREB_PC=1");
            CheckRoute(BG,"龍矛｜替羅貝爾找飲料","BD_DRY_CRIER=1");
            CheckRoute(BG,"龍矛｜伊琳娜的紅寶石葡萄酒","BD_SDD119_PLAY=1");
            CheckRoute(BG,"龍矛｜龍的託話與達洛斯","BD_DARIOS=1");
            CheckRoute(BG,"龍矛｜薩法娜的營地間諜調查","SDD303=1");
            CheckRoute(BG,"龍矛｜涅拉的藥水材料與結果","BD_NEERA_PLOT=5");
            CheckRoute(BG,"龍矛｜護石、卡姆與守軍","BD_BF_WARDSTONE_PLOT=1");
            CheckRoute(BG,"龍矛｜深脈、塞馬爾與冷爐","BD_DOD_FIND_GURN=1");
            CheckRoute(BG,"龍矛｜羅阿克的傷勢與對質","BD_205_STATUS=1");
            CheckRoute(BG,"龍矛｜索拉克退入墓穴","BD_123_TSOLAK_DEAD=1");
            CheckRoute(BG,"龍矛｜食人魔的領導權與援軍","BD_PCFORCHIEF=1");
            CheckRoute(BG,"龍矛｜貝爾本與地下升降平台","BD_PC_HEARD_OF_BELBEN=1");
            CheckRoute(Amn,"深地侏儒｜貝德蘭的下落","TALKEDTOSVIRFDAD=1");
            CheckRoute(Amn,"卓爾城｜真假龍蛋與召喚儀式","PHAEREJOB=10");
            CheckRoute(Amn,"豎琴手基地｜蒙塔羅與鳥","LYROSJOB=1");
            CheckRoute(Amn,"艾黎｜馬戲團與奎里的回訪","AERIETRANSFORM=1");
            CheckRoute(Amn,"商貿鎮｜德魯伊襲擊與燈神撤離","LOGANJOB1=1");
            CheckRoute(Amn,"商貿鎮｜爭奪渥金斗篷","ALIBAKKARJOB=1");
            CheckRoute(Amn,"墓園｜芭荻戰前求援","ORDERFIGHTBODHI=1");
            CheckRoute(Amn,"瑪茲｜獲釋、失蹤同伴與祭壇悼念","MAZZYFREED=1");
            CheckRoute(Amn,"阿諾門｜追尋塞爾克與家族交戰","ANOMENSAERK=1");
            CheckRoute(Amn,"德阿尼斯要塞｜接管與管家交接","NALIAKEEPCONTROL=1");
            CheckRoute(Amn,"烏瑪丘陵｜討伐暗影之王與守護小屋","SHADOWLORDDEAD=1");
            CheckRoute(Amn,"五酒壺旅店｜劇院交接、選角與投資","PLAYHOUSE=1");
            CheckRoute(Amn,"橋區命案｜揭發皮匠與地下室線索","TANNEREXPOSED=1");
            CheckRoute(Amn,"墓園｜影賊援軍、芭荻棺木與愛蒙反應","ARKANISFIGHTBODHI=1");
            CheckRoute(Amn,"法術要塞｜戴斯的求助、棺木與安息","JOYEMOVE=1");
            CheckRoute(Amn,"地獄試煉｜恐懼與淚滴生成","PLAYER1FEAR=1");
            CheckRoute(Amn,"位面監獄｜劇團開門、塔格特求助與控制球","RAELISOPENPORTAL=1");
            CheckRoute(Amn,"神殿雕像｜安排見沙雷斯與追查伊利希銀","SARLESSPAWN=1");
            CheckRoute(Amn,"娜里亞｜德阿尼斯堡解圍後的家事","NALIATORGALDIES=1");
            CheckRoute(Amn,"巴爾王座｜沙洛佛克的復活提案","TALKEDTOSAREVOK=1");
            CheckRoute(Amn,"巴爾王座｜命運之靈與愛蒙重逢","TALKEDTOFATESP=1");
            CheckRoute(Amn,"巴爾王座｜召喚赫克塞特與袖珍位面登場","OHH_HEXXATSUMMONED=1");
            CheckRoute(Amn,"巴爾王座｜阿姆凱薩街道與酒館的消息","KNOWMARLOWE=1");
            CheckRoute(Amn,"巴爾王座｜馮格瑟初談、瑪拉死訊與洞穴離場","TALKEDTOLICH=1");
            CheckRoute(Amn,"巴爾王座｜哈瓦里安離開走私洞穴與傭兵衝突","SAEMONLEAVE=1");
            CheckRoute(Ice,"灰袍歐瑞克與塔裡的維諾","KNOW_ORRICK=1");
            CheckRoute(Ice,"埋骨島的漁人與狼族薩滿","KNOW_EDION=1");
            Case("BranchOutcomes",delegate {
                const QuestResult done=QuestResult.Completed,active=QuestResult.Active,unknown=QuestResult.Unknown;
                Need(Expect(BG,"明斯克｜戴娜黑的救援與期限",active,"HELPMINSC=2","HELPMINSC=2").EvidenceStep==null,"rescue or timeout");
                Need(Expect(BG,"梅立坎｜請泰藍提爾解除變形",active,"TRANSFORMEDCHICKEN=1","TRANSFORMEDCHICKEN=1").EvidenceStep==null,"assumed survival");
                Expect(BG,"杜拉格之塔｜交給「愛」檢查的三道謎題",active,"2/3","AVARICE=2","FEAR=2","PRIDE=1");
                Expect(BG,"杜拉格之塔｜交給「愛」檢查的三道謎題",done,"3/3","AVARICE=2","FEAR=2","PRIDE=2");
                Need(Expect(BG,"龍矛｜替羅貝爾找飲料",unknown,"","BD_GOTDRINK_QUICKLY=1","BD_GOTDRINK_SLOWLY=1").Conflict,"two delivery promises");
                Expect(BG,"龍矛｜索拉克退入墓穴",unknown,"","BD_123_TSOLAK_DEFEATED=1");
                Expect(BG,"龍矛｜索拉克退入墓穴",done,"BD_123_TSOLAK_DEAD=1","BD_123_TSOLAK_DEAD=1");
                Expect(Amn,"烏瑪丘陵｜討伐暗影之王與守護小屋",QuestResult.Failed,"RANGERPROTECTOR=6","RANGERPROTECTOR=6","IGENPLOT=2");
                Need(Expect(Amn,"巴爾王座｜命運之靈與愛蒙重逢",done,"IMOENSUMMONED=2","IMOENSUMMONED=2").EvidenceStep==null,"assumed reunion");
                Need(Expect(Amn,"巴爾王座｜命運之靈與愛蒙重逢",done,"IMOENSUMMONED=2","TALKEDTOFATESP=1",
                    "IMOENSUMMONED=2").EvidenceStep==null,"pinned the opener for an ambiguous ending");
                const string nalia="娜里亞｜葬禮、拘捕與舉證";
                var report=Expect(Amn,nalia,done,"NALIAISAEAPLOTDONE=1","NALIAARRESTED=1","NALIAISAEAPLOTDONE=1");
                Need(report.EvidenceStep!=null && report.EvidenceStep.Key=="NALIAISAEAPLOTDONE","missing Nalia resolution");
                Expect(Ice,"埋骨島的漁人與狼族薩滿",done,"KNOW_EDION_WIZARD=1","KNOW_EDION_WIZARD=1");
            });
            Case("PotionTargets",delegate {
                var flow=Map(BG,"龍矛｜涅拉的藥水材料與結果");
                foreach(int count in new[]{-1,0,4,5})
                {
                    var p=new QuestProgress(BG,Fields("BD_NEERA_PLOT=13","BD_NEERA_ITEMS="+count),null,indexes[BG]);
                    var targets=p.Suggestions(flow).Select(i=>flow.Steps[i]).ToArray();
                    Need(count<0 ? targets.Length==0 : targets.Length==1 && targets[0].Value==(count<5 ? 14 : 15) &&
                        targets[0].Source=="BDNEERAJ.DLG","potion count "+count);
                }
            });
        }

        static void AllNodes()
        {
            int nodes=0,known=0,routeNodes=0,positive=0;
            Need(routeMaps.Count==240,"missing combined or branching routes");
            foreach(string game in new[]{BG,Amn,Ice})
            {
                var index=indexes[game];
                foreach(var flow in books[game])
                for(int i=0;i<flow.Steps.Length;i++)
                {
                    nodes++;
                    var s=flow.Steps[i];
                    string tag=s.Key.ToUpperInvariant()+"="+s.Value;
                    var fields=s.Value.HasValue ? Fields(tag) : Fields();
                    var p=new QuestProgress(game,fields,null,index);
                    var task=p.Read(flow,i,2);
                    string label=flow.Title+" "+tag;
                    Need(p.Aggregate(flow) && task==p.Read(flow,0,2) && task==p.Read(flow,flow.Steps.Length-1,2),label+" selection");
                    Need(p.Read(flow,i,0)!=null && p.Read(flow,i,1)!=null,label+" missing step");
                    if(task.Triggered==true) known++;
                    var hints=p.Suggestions(flow);
                    Need(!fields.HasChanges && (!task.Terminal && !p.HasConflict(flow) || hints.Length==0),label+" stale suggestion or edit");
                    foreach(int j in hints) Need(j>=0 && j<flow.Steps.Length && p.VerifiedTarget(flow.Steps[j]),label+" unbound suggestion");
                    if(!routeMaps.Contains(flow)) continue;
                    routeNodes++;
                    var same=flow.Steps.Where(a=>a.Value==s.Value && String.Equals(a.Key,s.Key,StringComparison.OrdinalIgnoreCase)).ToArray();
                    var sources=s.Value.HasValue ? BranchEvidence.ForValue(index,s.Key,s.Value.Value,true)
                        .Where(b=>b.Exact && b.Actions.Any(a=>String.Equals(a.Name,s.Key,StringComparison.OrdinalIgnoreCase) &&
                            a.Instruction.Kind=="寫入" && !a.Instruction.IsIncrement && a.Instruction.Value==s.Value))
                        .Select(b=>b.Source).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() : new string[0];
                    bool direct=s.Value.HasValue && s.Value!=0 && same.Any(a=>sources.Contains(a.Source,StringComparer.OrdinalIgnoreCase));
                    if(direct)
                    {
                        positive++;
                        Need(task.Triggered==true && task.Zh.Contains(tag) && task.En.Contains(tag),label+" missing write "+task.En);
                        if(same.Length>1 || sources.Length>1) Need(task.EvidenceStep==null,label+" ambiguous position");
                    }
                    else Need(!task.Triggered.HasValue && !task.Terminal && hints.Length==0,label+" read or reset treated as history");
                }
            }
            Console.WriteLine("NODES "+nodes+" positive summaries "+known+" multi-key "+routeNodes+" confirmed "+positive);
            Need(nodes==2478,"node count "+nodes);
        }

        static void ShieldTimers()
        {
            var flow=Map(Ice,"多恩地窟的犀甲蟲盾");
            foreach(string prefix in new[]{"LLEW","NYM"})
            {
                string key=prefix+"_SHIELD";
                var data=Saved(key,1);
                int time=checked((int)(data.SavedGameTime*15L));
                Need(time>1,"timer fixture");
                foreach(int delta in new[]{1,0,-1})
                {
                    var rows=Fields(key+"=1",prefix+"_TIMER="+(time+delta));
                    var p=new QuestProgress(Ice,rows,data,indexes[Ice]);
                    var f=p.Read(flow,0,2);
                    Need(f.Result==QuestResult.Active && f.Eligible==(delta<0) && f.Blocked==(delta>=0),prefix+" timer "+delta);
                    Need(p.Suggestions(flow).Length==(delta<0 ? 1 : 0),prefix+" early or missing collection");
                }
                foreach(var fields in new[]{Fields(key+"=1"),Fields(key+"=1",prefix+"_TIMER="+(time-1),
                    "SPRITE_IS_DEAD"+(prefix=="NYM"?"NYM":"DIRTLLEW")+"=1")})
                {
                    var p=new QuestProgress(Ice,fields,data,indexes[Ice]);
                    Need(p.Read(flow,0,2).Eligible==null && !p.Suggestions(flow).Any(),prefix+" no confirmed availability");
                }
            }
        }

        static void RouteScreen()
        {
            const string key="KNOW_ORRICK",follow="ORRICK_HELP";
            var data=Saved(key,1);
            data.Globals.Set(follow,1);
            var before=data.Bytes.ToArray();
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(Ice,data,null,null).ToArray(),NpcPortrait.For(Ice));
            using(var font=new Font("Microsoft JhengHei UI",10f))
            using(var d=new QuestFlowDialog(font,Ice,QuestFlow.For(Ice),StoryCatalog.Story(Ice).ToArray(),
                key,"Test",null,data.Globals,null,true,indexes[Ice],actors,null,null,new UiLanguage(null)))
            {
                d.SetEvidence(data,indexes[Ice]);
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new Point(-6000,-6000);
                d.ShowInTaskbar=false;d.Show();Application.DoEvents();
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                var detail=d.Controls.Find("FlowDetail",true).Single();
                var next=(Button)d.Controls.Find("FlowNextHint",true).Single();
                var current=(Button)d.Controls.Find("FlowCurrent",true).Single();
                Need(!current.Enabled && next.Enabled && detail.Text.Contains(key+"=1"),"shared clue or draft");
                next.PerformClick();
                Need(d.Selection==Map(Ice,"灰袍歐瑞克與塔裡的維諾").Steps[2] && detail.Text.Contains(key+"=1"),"wrong handoff");
                ((ComboBox)d.Controls.Find("UiLanguage",true).Single()).SelectedIndex=1;
                d.SetEvidence(SaveData.Parse(before),indexes[Ice]);
                Need(!next.Enabled && detail.Text.Contains("Completed") && detail.Text.Contains(follow+"=1"),"stale completion");
                Need(current.Enabled && d.Controls.Find("FlowNode3",true).Single().AccessibleDescription.Contains("Check · Completed") &&
                    d.Controls.Find("FlowNode1",true).Single().AccessibleDescription.Contains("Unconfirmed") &&
                    d.Controls.Find("FlowNode2",true).Single().AccessibleDescription.Contains("Unconfirmed"),"lost unique ending after shared clue");
                d.SetEvidence(data,null);
                Need(!current.Enabled && !next.Enabled,"stale index");
                d.SetEvidence(data,indexes[Ice]);
                Need(next.Enabled && !current.Enabled && detail.Text.Contains("Orrick") && data.Globals.HasChanges &&
                    data.Globals.Find(follow).Value==1 && before.SequenceEqual(data.Bytes),"rollback or edit");
            }
        }

        static SaveData Saved(string key,int n)
        {
            var data=SaveData.Parse((byte[])sample.Clone());
            data.Globals.Set(key,n);
            return SaveData.Parse(data.Bytes);
        }
        static SaveData Scroll(int n) {return Saved("HELPFIREBEAD",n);}
        static void SharedScreen()
        {
            const string key="MAKEARMOR";
            var data=Saved(key,1);
            data.Globals.Set(key,2);
            var before=data.Bytes.ToArray();
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(BG,data,null,null).ToArray(),NpcPortrait.For(BG));
            using(var font=new Font("Microsoft JhengHei UI",10f))
            using(var d=new QuestFlowDialog(font,BG,QuestFlow.For(BG),StoryCatalog.Story(BG).ToArray(),
                key,"Test",null,data.Globals,null,true,indexes[BG],actors,null,null,new UiLanguage(null)))
            {
                d.SetEvidence(data,indexes[BG]);
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new Point(-6000,-6000);
                d.ShowInTaskbar=false;d.Show();Application.DoEvents();
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                var detail=d.Controls.Find("FlowDetail",true).Single();
                var current=d.Controls.Find("FlowCurrent",true).Single();
                var next=d.Controls.Find("FlowNextHint",true).Single();
                Need(current.Enabled && detail.Text.Contains(key+"=1") && !next.Enabled,"picked a delivery route");
                d.SetEvidence(Saved(key,2),indexes[BG]);
                Need(!current.Enabled && !next.Enabled && detail.Text.Contains("逾期") &&
                    detail.Text.Contains("待核對"),"expiry misreported as delivery");
                ((ComboBox)d.Controls.Find("UiLanguage",true).Single()).SelectedIndex=1;
                Need(detail.Text.Contains("Unconfirmed") && detail.Text.Contains(key+"=2"),"lost ambiguity after translation");
                d.SetEvidence(Saved(key,1),indexes[BG]);
                Need(current.Enabled && detail.Text.Contains("In progress") && !next.Enabled,"lost earlier order");
                ((Button)current).PerformClick();
                Need(d.Selection.Value==1 && before.SequenceEqual(data.Bytes) && data.Globals.HasChanges &&
                    data.Globals.Find(key).Value==2,"order or draft changed");
            }
        }
        static void SharedNavigation()
        {
            var rescue=Map(Ice,"多恩地窟下層｜礦坑與避難所");
            var guide=new QuestProgress(Ice,Fields("BEORN_QUEST=3"),null,indexes[Ice]);
            Need(guide.Read(rescue,0,2).EvidenceStep==null &&
                rescue.Steps[guide.Suggestions(rescue).Single()].Value==4,"ambiguous origin, unique next");
            var data=Saved("RUFIE",1);
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(BG,data,null,null).ToArray(),NpcPortrait.For(BG));
            using(var font=new Font("Microsoft JhengHei UI",10f))
            using(var d=new QuestFlowDialog(font,BG,QuestFlow.For(BG),StoryCatalog.Story(BG).ToArray(),
                "RUFIE","Test",null,data.Globals,null,true,indexes[BG],actors,null,null,new UiLanguage(null)))
            {
                d.SetEvidence(data,indexes[BG]);
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new Point(-6000,-6000);
                d.ShowInTaskbar=false;d.Show();Application.DoEvents();
                ((ComboBox)d.Controls.Find("FlowLevel",true).Single()).SelectedIndex=2;
                var current=(Button)d.Controls.Find("FlowCurrent",true).Single();
                var next=(Button)d.Controls.Find("FlowNextHint",true).Single();
                Need(next.Enabled && current.Enabled,"missing Rufie guidance");
                next.PerformClick();
                Need(d.Selection.Value==2 && d.Selection.Key=="RUFIE","wrong Rufie target");
                current.PerformClick();
                Need(d.Selection.Value==1,"wrong Rufie assignment");
                d.SetEvidence(Saved("RUFIE",3),indexes[BG]);
                Need(!current.Enabled && !next.Enabled && current.Text.Contains("已完成"),"assumed a specific ending");
            }
        }
        static void ImportInventory()
        {
            var flow=Map(Amn,"跨代｜虛空之劍 +3的龍矛紀錄");
            foreach(bool carried in new[]{false,true})
            {
                var data=Saved("BD_HAVE_SOD",1);
                data.Globals.Set("BD_SOD_IMPORT_01",0);
                if(carried)
                {
                    var actor=data.Actors.First(a=>new Inventory(a.Creature).Entries.Any(e=>e.Slots.Count>0));
                    var entry=new Inventory(actor.Creature).Entries.First(e=>e.Slots.Count>0);
                    Encoding.ASCII.GetBytes("BDSW1H06").CopyTo(actor.Creature,BitConverter.ToInt32(actor.Creature,0x2bc)+20*entry.Index);
                }
                data=SaveData.Parse(data.Bytes);
                var p=new QuestProgress(Amn,data.Globals,data,indexes[Amn]);
                var f=p.Read(flow,0,2);
                Need(f.Eligible==carried && f.Triggered==null && !p.Suggestions(flow).Any(),"opening possession "+carried+" "+f.En);
            }
        }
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
                MultipleSources();
                Case("SharedScreen",SharedScreen);
                Case("SharedNavigation",SharedNavigation);
                Case("ImportInventory",ImportInventory);
                Combined();
                Branches();
                Case("ShieldTimers",ShieldTimers);
                Case("RouteScreen",RouteScreen);
                Case("AllNodes",AllNodes);
                Case("ReverseScreen",ReverseScreen);
            }
            Case("Coverage",delegate {
                int total=0;
                foreach(string game in new[]{BG,Amn,Ice})
                {
                    var reader=new QuestProgress(game,Fields(),null,indexes[game]);
                    int count=books[game].Count(reader.Aggregate);
                    Need(count==books[game].Length,game+" wrong count "+count);
                    Need(books[game].Length==(game==BG ? 213 : game==Amn ? 179 : 53),"catalog size "+game);
                    Console.WriteLine(game+" "+count+"/"+books[game].Length);
                    total+=count;
                }
                Need(total==445,"unexpected total "+total);
            });
            Need(bytes.SequenceEqual(File.ReadAllBytes(args[3])),"input changed");
            Console.WriteLine("Failures "+failures);
            return failures;
        }
    }
}

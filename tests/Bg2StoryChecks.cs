using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class Bg2StoryChecks
    {
        internal static int Main(string[] args)
        {
            try
            {
                Run();
                Console.WriteLine("BG2 story checks passed.");
                if (args.Length == 2 && args[0] == "--installed") CheckInstalled(args[1]);
                else Expect(args.Length == 0, "Use --installed with the BG2EE game directory.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        internal static void Run()
        {
            var type = typeof(Bg2StoryChecks).Assembly.GetType("ThreeRealms.Bg2Story");
            Expect(type != null, "BG2 story rules are missing.");
            var rules = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (object rule in (IEnumerable)Read(type, null, "Rules"))
            {
                string key = Get<string>(rule, "Key");
                Expect(Regex.IsMatch(key, @"\A[A-Z0-9_]{1,32}\z") && !rules.ContainsKey(key), "Invalid or duplicate BG2 story key: " + key);
                rules.Add(key, rule);
                Expect(!String.IsNullOrWhiteSpace(Get<string>(rule, "Title")) &&
                    !String.IsNullOrWhiteSpace(Get<string>(rule, "Description")), "Missing BG2 story explanation: " + key);

                int[] values = Choices(rule).Select(choice => Get<int>(choice, "Value")).ToArray();
                Expect(values.Length > 1 && values.Distinct().Count() == values.Length, "Duplicate or missing choices: " + key);
                Expect(Choices(rule).All(choice => !String.IsNullOrWhiteSpace(Get<string>(choice, "Label"))),
                    "Missing choice label: " + key);
                foreach (string related in Get<string[]>(rule, "Related"))
                    Expect(related != key && Regex.IsMatch(related, @"\A[A-Z0-9_]{1,32}\z"), "Invalid related key: " + key);
            }

            AssertRule(rules, "AERIEROMANCEACTIVE", "戀愛與感情", "BAERIE.DLG", 0, 1, 2, 3);
            AssertRule(rules, "AERIEMATCH", "戀愛與感情", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "HEXXATROMANCEACTIVE", "戀愛與感情", "HEXXATJ.DLG", 0, 1, 2, 3);
            AssertRule(rules, "NEERA_ROMANCE", "跨代相關", "NEERA.BCS", 0, 3);
            AssertRule(rules, "DORN_ROMANCE_2", "跨代相關", "DORN.BCS", 0, 2);
            AssertRule(rules, "RASAAD_ROMANCE", "跨代相關", "RASAAD.DLG", 0, 3);
            AssertRule(rules, "BD_HAVE_SOD", "跨代相關", "AR0808.BCS", 0, 1);
            AssertRule(rules, "BODHIJOB", "勢力與陣營", "BODHI.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "WORKINGFORARAN", "勢力與陣營", "GAELAN.DLG", 0, 1);
            AssertRule(rules, "JAHEIRACURSED", "任務進度", "JAHEIRAJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 10);
            AssertRule(rules, "OHH_CABRINA", "任務進度", "OHHCABRI.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
            AssertRule(rules, "OHH_HEXXATMORTAL", "同伴與關係", "OHHMORTL.BCS", 0, 1, 2, 3);
            AssertRule(rules, "IMOENGIVESOUL", "同伴與關係", "SAREV25A.DLG", 0, 1, 2);
            AssertRule(rules, "SAREVOKALIVE", "同伴與關係", "SAREV25A.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "JANLISSAPLOT", "任務進度", "JANJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 20, 21);
            AssertRule(rules, "EDWINJOB", "任務進度", "EDWIN.DLG", 1, 3, 4, 5, 7, 8);
            AssertRule(rules, "KEEPPLOT", "勢力與陣營", "KPDOMO01.DLG", 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 20);
            AssertRule(rules, "PALADINORDER", "勢力與陣營", "HPRELATE.DLG", 0, 1, 2, 3);
            AssertRule(rules, "PALADINPLOT", "勢力與陣營", "DEMSON.DLG", 1, 8, 9, 10, 11, 12, 20, 21, 22, 30, 60, 99);
            AssertRule(rules, "RANGERPROTECTOR", "勢力與陣營", "UHMAY01.DLG", 0, 1, 2, 3, 4, 6);
            AssertRule(rules, "DRUIDQUEST2", "任務進度", "DRSHSP01.DLG", 0, 1, 2);
            AssertRule(rules, "PLAYINVESTMENT", "勢力與陣營", "BDHIGG01.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "TANNERPLOT2", "任務進度", "TRSKIN01.DLG", 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "OHH_CABRINA25", "任務進度", "OHHCAB25.DLG", -1, 0, 1, 2, 3);
            AssertRule(rules, "OHN_TELANA_PLOT", "任務進度", "OHNTELAN.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "PLAYERLOOKSLIKEDROW", "地區與事件", "UDSILVER.DLG", 0, 1);
            AssertRule(rules, "KIDNAP", "任務進度", "GARREN.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "HAERDALISGEMQUEST", "任務進度", "HAERDAJ.DLG", 0, 1, 2, 3, 4, 5, 20);
            AssertRule(rules, "JAHEIRACURSEDDEAD", "同伴與關係", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "PALADINGIRLDEAD", "任務進度", "AR0415.BCS", 0, 1, 2);
            AssertRule(rules, "BODHIDEAD", "任務進度", "BCOFFIN.BCS", 0, 1);
            AssertRule(rules, "UNSEEINGEYE", "任務進度", "GAALSHT.BCS", 0, 1, 2);
            AssertRule(rules, "DEMOGORGONWARNED", "地區與事件", "GORDEMO.DLG", 0, 1, 2);
            AssertRule(rules, "PALA", "任務進度", "DANNO1.DLG", 0, 1, 2, 3, 10);
            AssertRule(rules, "PALACUREFOUND", "任務進度", "MAZZYJ.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "PALACURED", "任務進度", "AR2002.BCS", 0, 1);
            AssertRule(rules, "CERNDSPAWNAFTERBABYDELIVERED", "同伴與關係", "AR1901.BCS", 0, 1, 2);
            AssertRule(rules, "MARCUSSPAWN", "任務進度", "AR0313.BCS", 1, 2);
            AssertRule(rules, "DEMOGORGONCHANGE", "地區與事件", "GORDEMO.DLG", 0, 1);
            AssertRule(rules, "AERIEVAMPIRE", "同伴與關係", "VAMPAER.BCS", 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "OHR_BGEEROMANCE", "戀愛與感情", "RASAADJ.DLG", 0, 1, 2, 3);
            AssertRule(rules, "ASYLUMPLOT", "任務進度", "PPIRENI2.DLG",
                0, 1, 2, 5, 10, 12, 20, 21, 25, 40, 43, 44, 50, 53, 55, 56, 60, 66, 80, 200, 201);
            AssertRule(rules, "PIRATEOPEN", "任務進度", "PPDOOR.DLG", 0, 1, 2, 3);
            AssertRule(rules, "SENITYILIJOB", "勢力與陣營", "SAHPR1.DLG", 0, 1, 2);
            AssertRule(rules, "ELVENCITYTREE", "任務進度", "C6ELHAN.DLG", 0, 1, 2);
            AssertRule(rules, "PARASITE1", "任務進度", "PARASIT1.BCS", 0, 1, 2, 3);
            AssertRule(rules, "PLAYER1FEAR", "任務進度", "HELLFEAR.DLG", 0, 1, 2);
            AssertRule(rules, "PLAYER1SELFISH", "任務進度", "HELLSELF.DLG", 0, 1, 2);
            AssertRule(rules, "TEARDOOR", "地區與事件", "AR2900.BCS", 5, 6);
            AssertRule(rules, "YAGASHURAHEART", "任務進度", "YAGA01.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "ENCLAVE", "任務進度", "SENDAI.DLG", 1, 2);
            AssertRule(rules, "KORGANTOMB", "任務進度", "AR0802.BCS", 0, 1);
            AssertRule(rules, "PIMLICODEAD", "任務進度", "AR0802.BCS", 0, 1);
            AssertRule(rules, "KORGANNOKILLSHAG", "任務進度", "KORGANJ.DLG", 0, 1);
            AssertRule(rules, "VICONIAMOVE", "同伴與關係", "VICONI.DLG", 0, 1);
            AssertRule(rules, "AERIEMOVE", "同伴與關係", "AERIE.DLG", 0, 1);
            AssertRule(rules, "QUAYLERAELIS", "同伴與關係", "AERIEJ.DLG", 0, 1, 2);
            AssertRule(rules, "HAERDALISPLOTSTARTED", "任務進度", "RAELIS.DLG", 0, 1);
            AssertRule(rules, "MAZZYFREED", "同伴與關係", "MAZZY.DLG", 0, 1);
            AssertRule(rules, "KELDORNFAMILYGONE", "同伴與關係", "AR1003.BCS", 0, 1, 2);
            AssertRule(rules, "VICONIAKELDORNFIGHT", "同伴與關係", "KELVSVIC.BCS", 0, 1, 2);
            AssertRule(rules, "EDWINKELDORNFIGHT", "同伴與關係", "EDVSKEL.BCS", 0, 1, 2);
            AssertRule(rules, "ISAEANALIA", "同伴與關係", "ISAEA.DLG", 0, 1);
            AssertRule(rules, "ROENALCONVICT", "任務進度", "CORGEIG.DLG", 0, 1);
            AssertRule(rules, "BETRAYEDVALYGAR", "同伴與關係", "TOLGER.DLG", 0, 1);
            AssertRule(rules, "TALKEDLAVOK", "任務進度", "LAVOK.DLG", 0, 1, 2);
            AssertRule(rules, "GAALJOB", "任務進度", "GAAL.DLG", 0, 1);
            AssertRule(rules, "SLAVINGJERK", "勢力與陣營", "LEHTIN.DLG", 0, 1, 2);
            AssertRule(rules, "FREESLAVES", "任務進度", "GIRL2.DLG", 0, 1);
            AssertRule(rules, "UMARPLOT", "任務進度", "AR1401.BCS", 0, 1, 2);
            AssertRule(rules, "LOGANJOB1", "任務進度", "CELOGAN.DLG", 0, 1, 2);
            AssertRule(rules, "LOGANJOB2", "任務進度", "TRGENI01.DLG", 0, 1, 2);
            AssertRule(rules, "GENIESGONE", "地區與事件", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "APPRENTIOVER", "勢力與陣營", "MGTEOS01.DLG", 0, 1, 2, 3);
            AssertRule(rules, "APPRENTIGRAD", "勢力與陣營", "MGTEOS01.DLG", 0, 2, 3);
            AssertRule(rules, "HELPGINIA", "任務進度", "PIRCOR02.DLG", 0, 1, 2, 3);
            AssertRule(rules, "WHEELCANTURNFINALSEAL", "地區與事件", "FSWHEEL.BCS", 0, 1, 2);
            AssertRule(rules, "CLOSEDEMOGORGONTEMPLE", "任務進度", "GORODR1.DLG", 0, 1, 2);
            AssertRule(rules, "DEATHOFGROMNIR", "任務進度", "BALDUR25.BCS", 0, 1);
            AssertRule(rules, "NYALEEHEART", "任務進度", "HGNYA01.DLG", 0, 1);
            AssertRule(rules, "METBAL", "地區與事件", "BALTH.DLG", 0, 1);
            AssertRule(rules, "MARLOWEJOB", "任務進度", "MARLOWE.DLG", 0, 1, 3);
            AssertRule(rules, "LICHJOB", "任務進度", "AMLICH01.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "BEGINCHALLENGE1", "任務進度", "AR4500.BCS", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12);
            AssertRule(rules, "BEGINCHALLENGE2", "任務進度", "AR4500.BCS", 0, 1, 2, 3);
            AssertRule(rules, "BEGINCHALLENGE3", "任務進度", "AR4500.BCS", 0, 1, 2, 3);
            AssertRule(rules, "BEGINCHALLENGE4", "任務進度", "AR4500.BCS", 0, 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "BEGINCHALLENGE5", "任務進度", "AR4500.BCS", 0, 1, 2, 3, 4);
            AssertRule(rules, "CHALLENGESDONE", "任務進度", "AR4500.BCS", 0, 1);
            AssertRule(rules, "TALKEDTOSOLAR", "地區與事件", "SOLAR.DLG", 0, 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "DRIZZTENCOUNTER", "地區與事件", "AR2601.BCS", 0, 1);
            AssertRule(rules, "DRIZZTFIGHTBODHI", "任務進度", "C6DRIZZ1.DLG", 0, 1);
            AssertRule(rules, "ATTACKEDDRIZZT", "同伴與關係", "C6BRUEN2.BCS", 0, 1);
            AssertRule(rules, "HARPERJOB", "任務進度", "RYLOCK.DLG", 0, 1, 2, 3);
            AssertRule(rules, "LYROSJOB", "任務進度", "LYROS.DLG", 0, 1, 2, 3);
            AssertRule(rules, "HARPERFIGHT", "勢力與陣營", "HARPFGT.BCS", 0, 1);
            AssertRule(rules, "JAHEIRABANDITPLOT", "任務進度", "JAHEIRAJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9);
            AssertRule(rules, "JAHEIRARETURNS", "同伴與關係", "BALDUR.BCS", 0, 1, 2);
            AssertRule(rules, "TERMINSELSPAWN", "任務進度", "JAHEIRA.BCS", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "ELMINSTERFORGIVES", "任務進度", "JATERMIN.DLG", 0, 1);
            AssertRule(rules, "KANGAXXQUEST", "任務進度", "HLSKULL.DLG", 0, 1);
            AssertRule(rules, "USEDCRYPT0331", "地區與事件", "CRYPT331.BCS", 0, 1, 2);
            AssertRule(rules, "KRUINTALKED", "地區與事件", "GITHSPWN.BCS", 0, 1);
            AssertRule(rules, "TALKEDTOSAREVOK", "同伴與關係", "SAREV25A.DLG", 0, 1);
            AssertRule(rules, "SAREVOKTOLDPROPOSAL", "同伴與關係", "SAREV25A.DLG", 0, 1);
            AssertRule(rules, "IMOENSUMMONED", "同伴與關係", "IMOEN25A.DLG", 0, 1, 2);
            AssertRule(rules, "IMOENSPAWNPLANE", "地區與事件", "AR4500.BCS", 0, 1);
            AssertRule(rules, "SENDAICUTSCENE1", "任務進度", "TP6109.BCS", 0, 1, 2);
            AssertRule(rules, "SENDAICUTSCENE2", "任務進度", "TP6110A.BCS", 0, 1, 2, 3);
            AssertRule(rules, "SENDAICUTSCENE3", "任務進度", "SENDAI.DLG", 0, 1, 2, 3);
            AssertRule(rules, "SENDAIFINALBATTLE", "任務進度", "AR6108.BCS", 0, 1);
            AssertRule(rules, "TALKEDCOR", "同伴與關係", "COR.DLG", 0, 1);
            AssertRule(rules, "ANOMENGOESTRIAL", "任務進度", "AR0903.BCS", 0, 1, 2);
            AssertRule(rules, "ANOMENCOR", "任務進度", "COR.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "ANOMENSAERK", "任務進度", "AR0505.BCS", 0, 1, 2, 3);
            AssertRule(rules, "ANOMENFINALFIGHT", "任務進度", "BANOMEN.DLG", 0, 1);
            AssertRule(rules, "ANOMENKELDORNFIGHT", "同伴與關係", "KELVSAN.BCS", 0, 1, 2);
            AssertRule(rules, "TIRISJOB", "任務進度", "TRSKIN02.DLG", 0, 1, 2);
            AssertRule(rules, "TIRISREFUSED", "任務進度", "TRSKIN02.DLG", 0, 1);
            AssertRule(rules, "ZAHRAAJOB", "任務進度", "TRGENI01.DLG", 0, 1, 2);
            AssertRule(rules, "GROVEPOISONED", "地區與事件", "DRUIDGRV.BCS", 0, 1);
            AssertRule(rules, "VILLAGESAVED", "任務進度", "UHMAY01.DLG", 0, 1);
            AssertRule(rules, "TALKEDTOMADULF", "任務進度", "UHOGRE01.DLG", 0, 1);
            AssertRule(rules, "IGENPLOT", "任務進度", "AR1100.BCS", 0, 1, 2);
            AssertRule(rules, "IYCANTHQUEST", "任務進度", "BAZEYE01.DLG", 0, 1, 2);
            AssertRule(rules, "PATSYJOB", "任務進度", "CUT244A.BCS", 0, 1, 2, 3);
            AssertRule(rules, "PROMISEDBONDARIGOLD", "任務進度", "BAZPAT01.DLG", 0, 1);
            AssertRule(rules, "ANOMENTRIALONOWN", "任務進度", "ANOMEN.BCS", 0, 1, 2, 3);
            AssertRule(rules, "ZAHRAAREFUSED", "任務進度", "TRGENI01.DLG", 0, 1);
            AssertRule(rules, "CERNDGONE", "同伴與關係", "AR2009.BCS", 0, 1, 2);
            AssertRule(rules, "MADULFLEFT", "地區與事件", "AR1100.BCS", 0, 1);
            AssertRule(rules, "TALKEDTOMARLOWE", "任務進度", "MARLOWE.DLG", 0, 1, 2);
            AssertRule(rules, "MALLADEAD", "任務進度", "AR5507.BCS", 0, 1);
            AssertRule(rules, "PCKILLEDMALLA", "任務進度", "MARLOWE.DLG", 0, 1);
            AssertRule(rules, "SARADUSHSACKED", "地區與事件", "SARMEL01.DLG", 0, 1);
            foreach (var pair in new[] { new[] { "TALKEDCOR", "SAERKPLOT" },
                new[] { "ANOMENGOESTRIAL", "ANOMENISKNIGHT" }, new[] { "ANOMENGOESTRIAL", "ANOMENISNOTKNIGHT" },
                new[] { "ANOMENCOR", "ANOMENFINALFIGHT" }, new[] { "ANOMENSAERK", "ANOMENFINALFIGHT" },
                new[] { "TIRISJOB", "TIRISREFUSED" }, new[] { "TIRISJOB", "TANNERPLOT2" },
                new[] { "ZAHRAAJOB", "GENIESGONE" }, new[] { "GROVEPOISONED", "LOGANJOB1" },
                new[] { "VILLAGESAVED", "UMARPLOT" }, new[] { "VILLAGESAVED", "TALKEDTOMADULF" },
                new[] { "IGENPLOT", "RANGERPROTECTOR" }, new[] { "PATSYJOB", "IYCANTHQUEST" },
                new[] { "PATSYJOB", "PROMISEDBONDARIGOLD" }, new[] { "ANOMENTRIALONOWN", "ANOMENGOESTRIAL" },
                new[] { "ZAHRAAREFUSED", "ZAHRAAJOB" }, new[] { "CERNDGONE", "LOGANJOB1" },
                new[] { "MADULFLEFT", "TALKEDTOMADULF" }, new[] { "TALKEDTOMARLOWE", "MARLOWEJOB" },
                new[] { "MALLADEAD", "MARLOWEJOB" }, new[] { "MALLADEAD", "PCKILLEDMALLA" },
                new[] { "SARADUSHSACKED", "MELISSANYAGAKILLJOB" } })
                Expect(Get<string[]>(rules[pair[0]], "Related").Contains(pair[1]) &&
                    Get<string[]>(rules[pair[1]], "Related").Contains(pair[0]),
                    "Missing related BG2 quest routes: " + pair[0] + " / " + pair[1]);
            foreach (var pair in new[] { new[] { "HARPERJOB", "LYROSJOB" },
                new[] { "JAHEIRAHARPERPLOT", "JAHEIRABANDITPLOT" },
                new[] { "JAHEIRAHARPERPLOT", "JAHEIRARETURNS" },
                new[] { "TERMINSELSPAWN", "ELMINSTERFORGIVES" },
                new[] { "KANGAXXQUEST", "USEDCRYPT0331" },
                new[] { "TALKEDTOSAREVOK", "SAREVOKTOLDPROPOSAL" },
                new[] { "IMOENSUMMONED", "IMOENSPAWNPLANE" },
                new[] { "SENDAICUTSCENE2", "SENDAICUTSCENE3" },
                new[] { "SENDAICUTSCENE3", "SENDAIFINALBATTLE" },
                new[] { "SENDAIFINALBATTLE", "ENCLAVE" } })
                Expect(Get<string[]>(rules[pair[0]], "Related").Contains(pair[1]) &&
                    Get<string[]>(rules[pair[1]], "Related").Contains(pair[0]),
                    "Eighth-round stages must link in both directions: " + String.Join(" / ", pair));
            Expect(Get<string[]>(rules["DRIZZTFIGHTBODHI"], "Related").Contains("BG1DRIZZTITEM") &&
                Get<string[]>(rules["DRIZZTFIGHTBODHI"], "Related").Contains("DRIZZTENCOUNTER") &&
                Get<string[]>(rules["DRIZZTFIGHTBODHI"], "Related").Contains("ATTACKEDDRIZZT"),
                "Drizzt's agreement must link to the encounter, imported gear and actual hostility as separate conditions.");
            for (int stage = 1; stage <= 5; stage++)
            {
                string key = "BEGINCHALLENGE" + stage;
                Expect(Get<string[]>(rules[key], "Related").Contains("CHALLENGESDONE") &&
                    Get<string[]>(rules["CHALLENGESDONE"], "Related").Contains(key),
                    "Pocket Plane individual and aggregate progress must link both ways: " + key);
            }
            foreach (var pair in new[] { new[] { "FREESLAVES", "SPRITE_IS_DEADHAEGAN" },
                new[] { "SLAVINGJERK", "SPRITE_IS_DEADHENDAK" },
                new[] { "DEATHOFGROMNIR", "SPRITE_IS_DEADGROMNIR" },
                new[] { "MARLOWEJOB", "SPRITE_IS_DEADMALLA01" },
                new[] { "BEGINCHALLENGE2", "SPRITE_IS_DEADCHALPC01" } })
                Expect(Get<string[]>(rules[pair[0]], "Related").Contains(pair[1]), "Missing seventh-round death link: " + pair[0]);
            Expect(Get<string[]>(rules["SAHKNGJOB"], "Related").Contains("VILLYNATYJOB") &&
                Get<string[]>(rules["VILLYNATYJOB"], "Related").Contains("SAHKNGJOB"),
                "The king and prince story routes must remain separate and linked.");
            Expect(Get<string[]>(rules["TEARDOOR"], "Related").Contains("PLAYER1SELFISH") &&
                Get<string[]>(rules["ELVENSPIRITS"], "Related").Contains("PARASITE3"),
                "Late-game gates must expose their separate branch or scene counters.");
            Expect(Get<string[]>(rules["ASYLUMPLOT"], "Related").Contains("YOSHIMOANDHISBETRAYAL") &&
                Get<string[]>(rules["YOSHIMOANDHISBETRAYAL"], "Related").Contains("ASYLUMPLOT"),
                "Spellhold and Yoshimo's betrayal must remain separately addressable and linked.");
            Expect(Get<string[]>(rules["MAZZYNOCURE"], "Related").Contains("PALACUREFOUND") &&
                Get<string[]>(rules["PALACUREFOUND"], "Related").Contains("MAZZYNOCURE"),
                "Mazzy's refusal and cure branches must link in both directions.");
            foreach (var pair in new[] { new[] { "KIDNAP", "SPRITE_IS_DEADFIRKRA02" },
                new[] { "DEMOGORGONISDEAD", "SPRITE_IS_DEADDEMOGOR2" },
                new[] { "PALADINGIRLDEAD", "SPRITE_IS_DEADPLGIRL01" },
                new[] { "EDWINJOB", "SPRITE_IS_DEADRAYIC" },
                new[] { "NALIAKEEPPLOT", "SPRITE_IS_DEADTORGAL" } })
                Expect(Get<string[]>(rules[pair[0]], "Related").Contains(pair[1]), "Missing decision-related death record: " + pair[0]);
            Expect(Get<string[]>(rules["KEEPPLOT"], "Related").Contains("KPREVOLT"),
                "The castle events must expose unrest separately from stage.");
            Expect(Get<string[]>(rules["DROWCITYHOSTILE"], "Related").Contains("PLAYERLOOKSLIKEDROW"),
                "The drow city's hostility must expose disguise as a separate condition.");
            foreach (string key in new[] { "JANLISSAPLOT", "KEEPPLOT", "PALADINORDER", "TANNERPLOT2", "OHH_CABRINA25",
                "KIDNAP", "HAERDALISGEMQUEST", "PALADINGIRLDEAD", "UDDROWPLOT", "ASYLUMPLOT", "ELVENCITYTREE", "YAGASHURAHEART",
                "QUAYLERAELIS", "SLAVINGJERK", "LOGANJOB2", "CLOSEDEMOGORGONTEMPLE", "MARLOWEJOB", "CHALLENGESDONE", "TALKEDTOSOLAR",
                "DRIZZTENCOUNTER", "DRIZZTFIGHTBODHI", "ATTACKEDDRIZZT",
                "HARPERJOB", "LYROSJOB", "HARPERFIGHT", "JAHEIRABANDITPLOT", "JAHEIRARETURNS",
                "TERMINSELSPAWN", "ELMINSTERFORGIVES", "KANGAXXQUEST", "USEDCRYPT0331", "KRUINTALKED",
                "TALKEDTOSAREVOK", "SAREVOKTOLDPROPOSAL", "IMOENSUMMONED", "IMOENSPAWNPLANE",
                "SENDAICUTSCENE1", "SENDAICUTSCENE2", "SENDAICUTSCENE3", "SENDAIFINALBATTLE",
                "TALKEDCOR", "ANOMENGOESTRIAL", "ANOMENCOR", "ANOMENSAERK", "ANOMENFINALFIGHT", "ANOMENKELDORNFIGHT",
                "TIRISJOB", "TIRISREFUSED", "ZAHRAAJOB", "GROVEPOISONED", "VILLAGESAVED", "TALKEDTOMADULF", "IGENPLOT",
                "IYCANTHQUEST", "PATSYJOB", "PROMISEDBONDARIGOLD", "ANOMENTRIALONOWN", "ZAHRAAREFUSED", "CERNDGONE",
                "MADULFLEFT", "TALKEDTOMARLOWE", "MALLADEAD", "PCKILLEDMALLA", "SARADUSHSACKED" })
                Expect(StoryCatalog.Story("BG2EE").Any(rule => rule.Key == key) &&
                    !StoryCatalog.Story("BGEE").Any(rule => rule.Key == key) &&
                    !StoryCatalog.Story("IWDEE").Any(rule => rule.Key == key),
                    "Expanded story rule must appear only in the BG2 catalog: " + key);
            Expect(Get<string[]>(rules["WORKINGFORARAN"], "Related").Contains("WORKINGFORBODHI"),
                "Aran's faction choice must show Bodhi's flag as a related condition.");
            Expect(Get<string[]>(rules["AERIEROMANCEACTIVE"], "Related").Contains("AERIEMATCH"),
                "Aerie's eligibility must be shown separately from the active romance flag.");
            CheckExpandedBranches(rules);
            CheckRecruitmentAndQuestBranches(rules);
            CheckUnderdarkAndCompanionBranches(rules);
            CheckNpcLinks();
        }

        private static void CheckExpandedBranches(Dictionary<string, object> rules)
        {
            AssertRule(rules, "KISERJOB", "任務進度", "SARKIS01.DLG", 0, 1, 2, 3);
            AssertRule(rules, "INFORMERPLOT", "任務進度", "SARJAI01.DLG", 0, 1);
            AssertRule(rules, "INFORMPLOTCUTACTIVE", "地區與事件", "AR5014.BCS", 0, 1, 2);
            AssertRule(rules, "MATEOJOB", "任務進度", "SARMAT01.DLG", 0, 1);
            AssertRule(rules, "COUNTESSJOB", "任務進度", "SARCNT01.DLG", 0, 1);
            AssertRule(rules, "ERRARDCASTDIVINATIONSPELL", "任務進度", "SARMAG01.DLG", 0, 1);
            AssertRule(rules, "ERRARDJOB", "任務進度", "SARMAG01.DLG", 0, 1, 2);
            AssertRule(rules, "KISEREVIL", "任務進度", "SARKIS01.DLG", 0, 1);
            AssertRule(rules, "KISERSPAWN5014", "地區與事件", "AR5014.BCS", 0, 1);
            AssertRule(rules, "SARKIS01FIGHT", "地區與事件", "SARKIS01.DLG", 0, 1);
            AssertRule(rules, "SAEMONLEAVE", "地區與事件", "AMSAEMON.BCS", 0, 1, 2);
            AssertRule(rules, "SAEMONPLOT", "任務進度", "AMSAEMON.DLG", 0, 1);
            AssertRule(rules, "MONKSPAWNEDSMUGGLERPLOT", "任務進度", "AR5504.BCS", 0, 1, 2);
            AssertRule(rules, "TALKEDTOLICH", "任務進度", "AMLICH01.DLG", 0, 1);
            AssertRule(rules, "MALLAGONE", "地區與事件", "AR5507.BCS", 0, 1, 2);
            AssertRule(rules, "FEUDPLOT", "任務進度", "CUT35K.BCS", 0, 1, 2, 3);
            AssertRule(rules, "ALIBAKKARJOB", "勢力與陣營", "CUT35K.BCS", 0, 1, 2);
            AssertRule(rules, "LURRAXOLJOB", "勢力與陣營", "CUT35L.BCS", 0, 1, 2);
            AssertRule(rules, "ALIBAKKARREFUSED", "勢力與陣營", "TRFUED05.DLG", 0, 1);
            AssertRule(rules, "LURRAXOLREFUSED", "勢力與陣營", "TRFUED01.DLG", 0, 1);
            AssertRule(rules, "OPENEDAR2000TOMB", "地區與事件", "AR2000.BCS", 0, 1, 2);
            AssertRule(rules, "LOGANMANTLE", "任務進度", "CELOGAN.DLG", 0, 1, 2);
            AssertRule(rules, "MADULFJOB", "任務進度", "UHOGRE01.DLG", 0, 1);
            AssertRule(rules, "OGREALLIANCE", "勢力與陣營", "AR1104.BCS", 0, 1);
            AssertRule(rules, "TAGGET", "任務進度", "PTAGGET.DLG", 0, 1);
            AssertRule(rules, "THRALLORB", "任務進度", "BRAZIER.BCS", 0, 1, 2);
            AssertRule(rules, "RAELISOPENPORTAL", "地區與事件", "CUT17A.BCS", 0, 1);
            AssertRule(rules, "SAMIAPREEMPTED", "任務進度", "SAMIA.DLG", 0, 1);
            AssertRule(rules, "TALKEDTOSETHLE", "任務進度", "SETHLE.DLG", 0, 1);
            AssertRule(rules, "AMSIHOUSE", "任務進度", "AMSI.BCS", 0, 1, 2, 3, 4);
            AssertRule(rules, "WELLYNPEACE", "任務進度", "WELLYN.DLG", 0, 1);
            AssertRule(rules, "ARDICSAVED", "任務進度", "SARSON01.DLG", 0, 1);
            AssertRule(rules, "BYESARMAT01", "地區與事件", "SARMAT01.BCS", 0, 1);
            AssertRule(rules, "SAEMONDISGUISE", "任務進度", "AMMONK03.DLG", 0, 1, 2, 3);
            AssertRule(rules, "SAEMONFAHEED", "任務進度", "AMSAEMON.DLG", 0, 1);
            AssertRule(rules, "ZAKEEFAHEED", "任務進度", "AMBAR01.DLG", 0, 1);
            AssertRule(rules, "AMMONKENEMY", "勢力與陣營", "AMMGRD.BCS", 0, 1);
            AssertRule(rules, "GUARDBROUGHTBALTHAZAR", "地區與事件", "AMMGRD.BCS", 0, 1);
            AssertRule(rules, "AMRETURNOFELMINSTER", "地區與事件", "AR6100.BCS", 0, 1);
            AssertRule(rules, "HADBHAAL25DREAM5", "地區與事件", "AR5505.BCS", 0, 1);
            AssertRule(rules, "OHH_HEXXATSUMMONED", "同伴與關係", "FATESP.DLG", 0, 1, 2);
            AssertRule(rules, "OHH_HEXXATSPAWNPLANE", "地區與事件", "AR4500.BCS", 0, 1);
            AssertRule(rules, "OHN_DAXUS_ESCAPES", "任務進度", "OHNDAXUS.DLG", 0, 1);
            AssertRule(rules, "OHN_DAXUS_EXIT_INN", "任務進度", "OHNDAXUS.DLG", 0, 1, 2);
            AssertRule(rules, "OHN_HAYES_BETRAYAL", "任務進度", "OHNKNOCK.DLG", 0, 1);
            AssertRule(rules, "OHR_TFT_OUTCOME", "同伴與關係", "RASAADJ.DLG", 0, 1, 2);
            AssertRule(rules, "OHD_INSCRIBED_SAEMON", "任務進度", "OHDSCROL.DLG", 0, 1, 2);

            var first = new HashSet<string>(StoryCatalog.Story("BGEE").Select(rule => rule.Key));
            var second = new HashSet<string>(StoryCatalog.Story("BG2EE").Select(rule => rule.Key));
            var icewind = new HashSet<string>(StoryCatalog.Story("IWDEE").Select(rule => rule.Key));
            foreach (string key in new[] { "KISERJOB", "INFORMERPLOT", "MATEOJOB", "SAEMONLEAVE", "LOGANMANTLE", "THRALLORB",
                "WELLYNPEACE", "OHH_HEXXATSUMMONED", "OHN_DAXUS_ESCAPES", "OHR_TFT_OUTCOME", "OHD_INSCRIBED_SAEMON" })
                Expect(second.Contains(key) && !first.Contains(key) && !icewind.Contains(key),
                    "Expanded story rule must stay in the BG2 catalog: " + key);
        }

        private static void CheckRecruitmentAndQuestBranches(Dictionary<string, object> rules)
        {
            AssertRule(rules, "AERIESUMMONED", "同伴與關係", "AERIE25A.DLG", 0, 1, 2);
            AssertRule(rules, "ANOMENSUMMONED", "同伴與關係", "ANOME25A.DLG", 0, 1, 2);
            AssertRule(rules, "CERNDSUMMONED", "同伴與關係", "CERND25A.DLG", 0, 1, 2);
            AssertRule(rules, "EDWINSUMMONED", "同伴與關係", "EDWIN25A.DLG", 0, 1, 2);
            AssertRule(rules, "HAERDALISSUMMONED", "同伴與關係", "HAERD25A.DLG", 0, 1, 2);
            AssertRule(rules, "JAHEIRASUMMONED", "同伴與關係", "JAHEI25A.DLG", 0, 1, 2);
            AssertRule(rules, "JANSUMMONED", "同伴與關係", "JAN25A.DLG", 0, 1, 2);
            AssertRule(rules, "KELDORNSUMMONED", "同伴與關係", "KELDO25A.DLG", 0, 1, 2);
            AssertRule(rules, "KORGANSUMMONED", "同伴與關係", "KORGA25A.DLG", 0, 1, 2);
            AssertRule(rules, "MAZZYSUMMONED", "同伴與關係", "MAZZY25A.DLG", 0, 1, 2);
            AssertRule(rules, "MINSCSUMMONED", "同伴與關係", "MINSC25A.DLG", 0, 1, 2);
            AssertRule(rules, "NALIASUMMONED", "同伴與關係", "NALIA25A.DLG", 0, 1, 2);
            AssertRule(rules, "VALYGARSUMMONED", "同伴與關係", "VALYG25A.DLG", 0, 1, 2);
            AssertRule(rules, "VICONIASUMMONED", "同伴與關係", "VICON25A.DLG", 0, 1, 2);
            AssertRule(rules, "OHD_DORNSUMMONED", "同伴與關係", "DORN25A.DLG", 0, 1, 2);
            AssertRule(rules, "OHN_NEERASUMMONED", "同伴與關係", "NEERA25A.DLG", 0, 1, 2);
            AssertRule(rules, "OHR_RASAADSUMMONED", "同伴與關係", "RASAA25A.DLG", 0, 1, 2);
            AssertRule(rules, "OHR_WILSONSUMMONED", "同伴與關係", "WILSON.DLG", 0, 1, 2);
            AssertRule(rules, "TALKEDTOFATESP", "同伴與關係", "FATESP.DLG", 0, 1);
            AssertRule(rules, "YOSHIMOSUMMONED", "同伴與關係", "FATESP.DLG", 0, 2);
            AssertRule(rules, "ORDERFIGHTBODHI", "勢力與陣營", "HPRELATE.DLG", 0, 1, 2);
            AssertRule(rules, "SHADOWFIGHTBODHI", "勢力與陣營", "ARAN.DLG", 0, 1, 2);
            AssertRule(rules, "ATTACKEDORDER", "勢力與陣營", "C6ERIC.DLG", 0, 1, 2);
            AssertRule(rules, "ATTACKEDSHADOW", "勢力與陣營", "C6ARKAN.DLG", 0, 1, 2);
            AssertRule(rules, "ARKANISFIGHTBODHI", "地區與事件", "AR0808.BCS", 0, 1);
            AssertRule(rules, "DOMAINPALADINBATTLE", "任務進度", "GARREN.DLG", 0, 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "FOLLOWGARREN", "地區與事件", "GARREN.DLG", 0, 1);
            AssertRule(rules, "FOLLOWEDGARREN", "地區與事件", "GARREN.BCS", 0, 1);
            AssertRule(rules, "GARTRIG", "地區與事件", "GARTRIG.BCS", 0, 1);
            AssertRule(rules, "FIRBANFIGHT", "地區與事件", "FIRBAN02.DLG", 0, 1);
            AssertRule(rules, "FIRMAG01MOVE", "地區與事件", "FIRKRA02.DLG", 0, 1);
            AssertRule(rules, "HELPEDGARREN", "任務進度", "GARREN.DLG", 0, 1);
            AssertRule(rules, "TALKEDTODELON", "任務進度", "DELON.DLG", 0, 1);
            AssertRule(rules, "TALKEDTOLLOYD", "任務進度", "UHMAY01.DLG", 0, 1);
            AssertRule(rules, "MADULFMISTAKE", "任務進度", "UHMAY01.DLG", 0, 1, 2);
            AssertRule(rules, "TALKEDTOCERNDNANNY", "任務進度", "CENANNY.DLG", 0, 1);
            AssertRule(rules, "CAMRETIESCAPE", "地區與事件", "CAMITIS.DLG", 0, 1, 2);
            AssertRule(rules, "CAMRETIRUN", "地區與事件", "AR0500.BCS", 0, 1);
            AssertRule(rules, "GORFBYSTANDER", "任務進度", "GORF.BCS", 0, 1, 2, 3, 4, 6, 7);
            AssertRule(rules, "GORFDRUGGED", "任務進度", "BUNKIN.DLG", 0, 1);
            AssertRule(rules, "GORFHURRYUP", "任務進度", "BUNKIN.DLG", 0, 1);
            AssertRule(rules, "GORFMAZZYTALK1", "同伴與關係", "MAZZYJ.DLG", 0, 1, 2);
            AssertRule(rules, "ELGEAFREE", "任務進度", "ELGEA.DLG", 0, 1);
            AssertRule(rules, "ELGEAGONE", "任務進度", "WELTHER.DLG", 0, 1);
            AssertRule(rules, "SPAWNWELTHER", "地區與事件", "ELGEA.DLG", 0, 1);
            AssertRule(rules, "WISHQUEST", "任務進度", "WISH.DLG", 0, 1, 2);
            AssertRule(rules, "DENNISHASGONG", "任務進度", "LOUTCAPT.DLG", 0, 1);
            AssertRule(rules, "GORCHOPEN", "地區與事件", "GORCH.DLG", 0, 1, 2, 3);
            AssertRule(rules, "SARLESSPAWN", "地區與事件", "AR1006.BCS", 0, 1, 2);
            AssertRule(rules, "SCLJYSS", "任務進度", "SCLJYSS.DLG", 0, 1);
            Expect(Get<string[]>(rules["SCLJYSS"], "Related").Contains("SPRITE_IS_DEADSCLJYSS"),
                "Missing separate SCLJYSS death check in the butler's reply");
            AssertRule(rules, "AMASANADEAD", "任務進度", "AMASANA.BCS", 0, 1);
            AssertRule(rules, "AMGUARDLEAVE", "地區與事件", "UND5509.BCS", 0, 1);
            AssertRule(rules, "TALKEDTOAMBAR01", "任務進度", "AMBAR01.DLG", 0, 1);
            AssertRule(rules, "TALKEDTOSCDUR", "任務進度", "SCDUR.DLG", 0, 1, 2);
            AssertRule(rules, "TALKEDONCESENPRI", "任務進度", "SENPRI.DLG", 0, 1);
            AssertRule(rules, "OHN_ENTER_REFUGE", "地區與事件", "NEERA.BCS", 0, 1, 2);
            AssertRule(rules, "OHN_REFUGE_BURNED", "地區與事件", "OHNDAXUS.DLG", 0, 1);
            AssertRule(rules, "OHN_HAYES_DROP", "任務進度", "OHNHAYES.BCS", 0, 1);
            AssertRule(rules, "OHN_KNOCKTOR_PLOT", "任務進度", "OHNKNOCK.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "OHN_KING_PLOT", "任務進度", "OHNKING.DLG", 0, 1);
            AssertRule(rules, "OHN_BARAD_PLOT", "任務進度", "OHNBARAD.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "OHN_MIRONDA_PLOT", "任務進度", "TRINNK01.DLG", 0, 1, 2, 3, 4, 5);

            var first = new HashSet<string>(StoryCatalog.Story("BGEE").Select(rule => rule.Key));
            var second = new HashSet<string>(StoryCatalog.Story("BG2EE").Select(rule => rule.Key));
            var icewind = new HashSet<string>(StoryCatalog.Story("IWDEE").Select(rule => rule.Key));
            foreach (string key in new[] { "AERIESUMMONED", "KELDORNSUMMONED", "OHR_WILSONSUMMONED",
                "YOSHIMOSUMMONED", "TALKEDTOFATESP", "ORDERFIGHTBODHI", "DOMAINPALADINBATTLE",
                "GORFBYSTANDER", "WISHQUEST", "TALKEDTOSCDUR", "OHN_BARAD_PLOT" })
                Expect(second.Contains(key) && !first.Contains(key) && !icewind.Contains(key),
                    "This recruitment or quest condition should only be cataloged for BG2 and Throne of Bhaal: " + key);

            Expect(!Bg2Story.Rules.Single(rule => rule.Key == "YOSHIMOSUMMONED").Related
                .Any(key => key.StartsWith(StoryCatalog.Death, StringComparison.Ordinal)),
                "Yoshimo only advances the dialogue flag and has no death requirement in this offer.");
        }

        private static void CheckUnderdarkAndCompanionBranches(Dictionary<string, object> rules)
        {
            AssertRule(rules, "PHAEREJOB", "任務進度", "UDPHAE01.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
            AssertRule(rules, "SOLAUFEINJOB", "任務進度", "UDSOLA01.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9);
            AssertRule(rules, "SOLAUFEINLIKES", "同伴與關係", "UDSOLA01.DLG", 0, 1, 2, 3);
            AssertRule(rules, "EGGSDIE", "任務進度", "UDDEMON.DLG", 0, 1);
            AssertRule(rules, "EGGSREPLACED", "任務進度", "AR2201.BCS", 0, 1);
            AssertRule(rules, "MATRONHASFAKEEGGS", "任務進度", "UDARDUL.DLG", 0, 1);
            AssertRule(rules, "PHAEREHASFAKEEGGS", "任務進度", "UDPHAE01.DLG", 0, 1);
            AssertRule(rules, "DEMONHATESALL", "勢力與陣營", "UDPHAE01.DLG", 0, 1);
            AssertRule(rules, "DEMONWALKS", "地區與事件", "DEMLORD.BCS", 1, 2, 3, 4, 5);
            AssertRule(rules, "UDPHATIMERON", "地區與事件", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "UDSOLTIMERON", "地區與事件", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "UDMOVETOBEHOLDER", "地區與事件", "UDPHAE01.DLG", 0, 1, 2);
            AssertRule(rules, "PHAERESPEAKBEHOLD", "任務進度", "UDPHAE01.DLG", 0, 1);
            AssertRule(rules, "SOLNOTALK1", "同伴與關係", "UDSOLA01.DLG", 0, 1);
            AssertRule(rules, "ASKEDFORBOOK", "任務進度", "UDSVIR04.DLG", 0, 1, 2);
            AssertRule(rules, "PERMISSIONTOOPENDOOR", "地區與事件", "UDSVIR03.DLG", 0, 1);
            AssertRule(rules, "PLAYERRESCUEDASDROW", "地區與事件", "UDTRAP06.DLG", 0, 1);
            AssertRule(rules, "RESCUEDSVIRFCHILD", "任務進度", "UDTRAP06.DLG", 1, 2);
            var child = (StoryRule)rules["RESCUEDSVIRFCHILD"];
            Expect(child.Description.Contains("死訊") && child.Description.Contains("謝禮") &&
                !child.Choices.Single(c => c.Value == 2).Label.Contains("答謝"),
                "The father's two outcomes share value 2. It cannot establish a reward or a living child.");
            AssertRule(rules, "TALKEDTOSVIRFDAD", "任務進度", "UDSVIR04.DLG", 0, 1);
            AssertRule(rules, "SVIRHOSTILE", "勢力與陣營", "DWSVIR.BCS", 1, 10);
            AssertRule(rules, "DROWSLAVESFREE", "任務進度", "DASLAVE1.DLG", 0, 1, 2);
            AssertRule(rules, "SLAVERESULT", "任務進度", "DASLAVE1.DLG", 1, 2, 3, 4, 10);
            AssertRule(rules, "ASANAPLOT", "任務進度", "AMMAYOR.BCS", 0, 1, 2, 3, 4, 6, 10);
            AssertRule(rules, "ARCHERTALK", "同伴與關係", "AMARCH01.DLG", 0, 1, 2, 3);
            AssertRule(rules, "FIVETALK", "任務進度", "SARMEL01.DLG", 0, 1);
            AssertRule(rules, "HADBHAAL25DREAM1", "地區與事件", "AR5203.BCS", 0, 1);
            AssertRule(rules, "KNOWMARLOWE", "任務進度", "AMGRAV01.DLG", 0, 1);
            AssertRule(rules, "MALLACURED", "任務進度", "MALLA1.BCS", 0, 1);
            AssertRule(rules, "MEL01GROMNIRDEATH", "任務進度", "SARMEL01.DLG", 0, 1);
            AssertRule(rules, "MELISSANJAIL", "任務進度", "SARMEL01.DLG", 0, 1);
            AssertRule(rules, "SMUGGLERPLOT", "勢力與陣營", "AMCARRAS.DLG", 0, 1, 2);
            AssertRule(rules, "THFARREST", "勢力與陣營", "AMMONK02.DLG", 0, 1);
            AssertRule(rules, "AMARCHENEMY", "勢力與陣營", "AMARCH02.BCS", 0, 1);
            AssertRule(rules, "AMMERCENEMY", "勢力與陣營", "AMMERC.BCS", 0, 1);
            AssertRule(rules, "TETHYRBATTLESTART", "地區與事件", "AMTGEN01.DLG", 0, 1);
            AssertRule(rules, "PANTARMORDONE", "任務進度", "CUTPANTA.BCS", 0, 1);
            AssertRule(rules, "TALKEDSARMEL01", "同伴與關係", "SARMEL01.DLG", 0, 1);
            AssertRule(rules, "OHN_AMANIS_PLOT", "任務進度", "OHNAMANI.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "OHN_KIRIK_PLOT", "任務進度", "OHNKIRIK.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12);
            AssertRule(rules, "OHN_KIRIK_WM", "同伴與關係", "OHNAMANI.DLG", 0, 1);
            AssertRule(rules, "OHN_MERETH_PLOT", "任務進度", "OHNMERET.DLG", 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "OHN_REFUGE_HOSTILE", "勢力與陣營", "OHNREFUG.BCS", 0, 1);
            AssertRule(rules, "OHN_REFUGE_INACTIVE", "地區與事件", "OH6200.BCS", 0, 1);
            AssertRule(rules, "OHN_REGI_PLOT", "任務進度", "OHNREGI.DLG", 0, 1, 2, 3, 4, 5, 6, 7);
            AssertRule(rules, "OHN_SZASS_PLOT", "任務進度", "OHNSZASS.DLG", 0, 1, 2, 3);
            AssertRule(rules, "OH_ARENA_HOSTILE", "勢力與陣營", "OHNSZASS.BCS", 0, 1, 2);
            AssertRule(rules, "ARGRIMIMPRISON", "地區與事件", "AR1002.BCS", 0, 1);
            AssertRule(rules, "METTEOS", "同伴與關係", "MGTEOS01.DLG", 0, 1);
            AssertRule(rules, "SPAWNARGRIM", "地區與事件", "AR0022.BCS", 0, 1, 2);
            AssertRule(rules, "GETTINGAPPRENTICES", "任務進度", "MGTEOS01.DLG", 1, 2, 3);
            AssertRule(rules, "TALKEDDEGARDAN", "任務進度", "DEGARD.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "TURNEDINEDWIN", "任務進度", "EDWINJ.DLG", 0, 1);
            AssertRule(rules, "DEGARDANREWARDS", "任務進度", "DEGARD.BCS", 0, 1);
            AssertRule(rules, "ENTEREDAR1300", "地區與事件", "NALIA.DLG", 0, 1, 2, 3);
            AssertRule(rules, "TALKEDDALESON", "任務進度", "DALESON.DLG", 0, 1);
            AssertRule(rules, "NALIAMOVE", "地區與事件", "NALIAP.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "NALIAMESSAGE", "任務進度", "NALIAMES.DLG", 0, 1, 2, 3);
            AssertRule(rules, "NALIACASH", "任務進度", "NALIAJ.DLG", 0, 1);
            AssertRule(rules, "NALIAATKEEP", "地區與事件", "NALIA.DLG", 0, 1);
            AssertRule(rules, "DELCIALEAVE", "同伴與關係", "DELCIA.DLG", 0, 1, 2);
            AssertRule(rules, "DELCEAMOVE", "地區與事件", "DELCIA.DLG", 0, 1);
            AssertRule(rules, "NALIAGRAVECOMPLAIN", "同伴與關係", "NALIA.BCS", 0, 1, 2);
            AssertRule(rules, "NALIATORGALDIES", "任務進度", "NALIA.BCS", 0, 1);
            AssertRule(rules, "NALIAINLIBRARY", "地區與事件", "LBNALIA.BCS", 0, 1, 2);

            var first = new HashSet<string>(StoryCatalog.Story("BGEE").Select(rule => rule.Key));
            var second = new HashSet<string>(StoryCatalog.Story("BG2EE").Select(rule => rule.Key));
            var icewind = new HashSet<string>(StoryCatalog.Story("IWDEE").Select(rule => rule.Key));
            foreach (string key in new[] { "PHAEREJOB", "SOLAUFEINJOB", "MATRONHASFAKEEGGS", "SLAVERESULT",
                "ASANAPLOT", "SMUGGLERPLOT", "OHN_KIRIK_PLOT", "OHN_SZASS_PLOT", "ARGRIMIMPRISON", "NALIAMOVE" })
                Expect(second.Contains(key) && !first.Contains(key) && !icewind.Contains(key),
                    "These story conditions belong to BG2 and Throne of Bhaal: " + key);
        }

        private static readonly string[][] NewDeathLinks =
        {
            new[] { "AERIESUMMONED", "AERIE", "FATESP.DLG" },
            new[] { "ANOMENSUMMONED", "ANOMEN", "FATESP.DLG" },
            new[] { "CERNDSUMMONED", "CERND", "FATESP.DLG" },
            new[] { "EDWINSUMMONED", "EDWIN", "FATESP.DLG" },
            new[] { "HAERDALISSUMMONED", "HAERDALIS", "FATESP.DLG" },
            new[] { "JAHEIRASUMMONED", "JAHEIRA", "FATESP.DLG" },
            new[] { "JANSUMMONED", "JAN", "FATESP.DLG" },
            new[] { "KELDORNSUMMONED", "KELDORN", "FATESP.DLG" },
            new[] { "KORGANSUMMONED", "KORGAN", "FATESP.DLG" },
            new[] { "MAZZYSUMMONED", "MAZZY", "FATESP.DLG" },
            new[] { "MINSCSUMMONED", "MINSC", "FATESP.DLG" },
            new[] { "NALIASUMMONED", "NALIA", "FATESP.DLG" },
            new[] { "VALYGARSUMMONED", "VALYGAR", "FATESP.DLG" },
            new[] { "VICONIASUMMONED", "VICONIA", "FATESP.DLG" },
            new[] { "OHD_DORNSUMMONED", "DORN", "FATESP.DLG" },
            new[] { "OHN_NEERASUMMONED", "NEERA", "FATESP.DLG" },
            new[] { "OHR_RASAADSUMMONED", "RASAAD", "FATESP.DLG" },
            new[] { "OHR_WILSONSUMMONED", "WILSON", "FATESP.DLG" },
            new[] { "ORDERFIGHTBODHI", "C6BODHI", "HPRELATE.DLG" },
            new[] { "ORDERFIGHTBODHI", "BODHI", "C6SQUIRE.DLG" },
            new[] { "SHADOWFIGHTBODHI", "C6BODHI", "ARAN.DLG" },
            new[] { "WISHQUEST", "DENNIS", "WISH.DLG" },
            new[] { "DENNISHASGONG", "DENNIS", "WISH.DLG" },
            new[] { "TALKEDTOCERNDNANNY", "CERND", "CEGLUT.DLG" },
            new[] { "GORFDRUGGED", "BUNKIN", "GORF1.DLG" },
            new[] { "GORFDRUGGED", "SURLY", "GORF1.DLG" },
            new[] { "SCLJYSS", "SCLJYSS", "SCBUTLER.DLG" },
            new[] { "ATTACKEDORDER", "C6ERIC", "C6PALADN.BCS" },
            new[] { "ATTACKEDSHADOW", "C6ARKAN", "C6THIEF.BCS" },
            new[] { "DOMAINPALADINBATTLE", "PALKNI01", "AR1200.BCS" },
            new[] { "DOMAINPALADINBATTLE", "PALKNI02", "AR1200.BCS" },
            new[] { "DOMAINPALADINBATTLE", "PALKNI03", "AR1200.BCS" },
            new[] { "DOMAINPALADINBATTLE", "PALKNI04", "AR1200.BCS" },
            new[] { "DOMAINPALADINBATTLE", "PALKNI05", "AR1200.BCS" },
            new[] { "FIRBANFIGHT", "GARJUM", "AR1200.BCS" },
            new[] { "FIRMAG01MOVE", "FIRMAG01", "AR1202.BCS" },
            new[] { "GORFBYSTANDER", "GORF", "AR0406.BCS" },
            new[] { "GORFDRUGGED", "GORF", "AR0406.BCS" },
            new[] { "GORFHURRYUP", "GORF", "AR0406.BCS" },
            new[] { "SARLESSPAWN", "SARLES", "AR1006.BCS" },
            new[] { "OHN_HAYES_DROP", "OHNHAYES", "OHNHAYES.BCS" },
            new[] { "PHAEREJOB", "UDBEHO01", "UDSOLA01.BCS" },
            new[] { "SOLAUFEINJOB", "SOLAUFEIN", "UDPHAE01.BCS" },
            new[] { "SOLAUFEINJOB", "UDSVIR08", "UDSOLA01.BCS" },
            new[] { "UDPHATIMERON", "PHAERE", "BALDUR.BCS" },
            new[] { "UDSOLTIMERON", "SOLAUFEIN", "BALDUR.BCS" },
            new[] { "ASANAPLOT", "AMASANA", "AMMAYOR.BCS" },
            new[] { "ASANAPLOT", "AMMAYOR", "AMASANA.BCS" },
            new[] { "ASANAPLOT", "AMMERC03", "AMMAYOR.BCS" },
            new[] { "ASANAPLOT", "AMMERC04", "AMMAYOR.BCS" },
            new[] { "RESCUEDSVIRFCHILD", "UDTRAP06", "UDSVIR05.DLG" },
            new[] { "HADBHAAL25DREAM1", "YAGA01", "AR5203.BCS" },
            new[] { "MALLACURED", "AMLICH01", "MARLOWE.BCS" },
            new[] { "MALLACURED", "MALLA01", "MARLOWE.BCS" },
            new[] { "MEL01GROMNIRDEATH", "GROMNIR", "SARMEL01.DLG" },
            new[] { "MELISSANJAIL", "GROMNIR", "SARMEL01.DLG" },
            new[] { "OHN_REFUGE_INACTIVE", "NEERA", "OH6200.BCS" },
            new[] { "ARGRIMIMPRISON", "MGKET01", "AR1002.BCS" },
            new[] { "GETTINGAPPRENTICES", "MGTEOS01", "AR0411.BCS" },
            new[] { "TURNEDINEDWIN", "EDWIN", "DEGARD.BCS" },
            new[] { "DEGARDANREWARDS", "EDWIN", "DEGARD.BCS" },
            new[] { "ENTEREDAR1300", "NALIA", "BALDUR.BCS" },
            new[] { "DELCIALEAVE", "NALIA", "BALDUR.BCS" },
            new[] { "NALIATORGALDIES", "NALIA", "BALDUR.BCS" },
            new[] { "NALIATORGALDIES", "TORGAL", "BALDUR.BCS" },
            new[] { "NALIAINLIBRARY", "KPGLAI01", "LBNALIA.BCS" },
        };

        private static void CheckNpcLinks()
        {
            const int party = 0xB4, hero = party + 0x160, heroSize = 0x2D4;
            byte[] fixture = new byte[hero + heroSize];
            Encoding.ASCII.GetBytes("GAMEV2.0").CopyTo(fixture, 0);
            SaveData.PutUInt32(fixture, 0x20, party);
            SaveData.PutUInt32(fixture, 0x24, 1);
            SaveData.PutUInt32(fixture, party + 4, hero);
            SaveData.PutUInt32(fixture, party + 8, heroSize);
            Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(fixture, hero);
            SaveData save = SaveData.Parse(fixture);
            var bg2 = StoryCatalog.Npcs("BG2EE", save, null, null).ToDictionary(entry => entry.Key);
            foreach (var pair in new[] { new[] { "SPRITE_IS_DEADCOR", "ANOMENCOR" },
                new[] { "SPRITE_IS_DEADSAERK", "ANOMENSAERK" }, new[] { "SPRITE_IS_DEADKELDORN", "ANOMENKELDORNFIGHT" },
                new[] { "SPRITE_IS_DEADTRSKIN01", "TIRISJOB" }, new[] { "SPRITE_IS_DEADTREVIL02", "GROVEPOISONED" },
                new[] { "SPRITE_IS_DEADRIGEN01", "IGENPLOT" }, new[] { "SPRITE_IS_DEADBAZGAU01", "PATSYJOB" },
                new[] { "SPRITE_IS_DEADSARCNT01", "KISERJOB" }, new[] { "SPRITE_IS_DEADSARMAG01", "KISERJOB" },
                new[] { "SPRITE_IS_DEADSARKIS01", "KISERSPAWN5014" }, new[] { "SPRITE_IS_DEADAMSAEMON", "SAEMONLEAVE" },
                new[] { "SPRITE_IS_DEADAMCARRAS", "MONKSPAWNEDSMUGGLERPLOT" }, new[] { "SPRITE_IS_DEADTRFUED01", "ALIBAKKARJOB" },
                new[] { "SPRITE_IS_DEADTRFUED05", "LURRAXOLJOB" }, new[] { "SPRITE_IS_DEADMADULF", "OGREALLIANCE" },
                new[] { "SPRITE_IS_DEADPWARDEN", "THRALLORB" }, new[] { "SPRITE_IS_DEADSAMIA", "SAMIAPREEMPTED" },
                new[] { "SPRITE_IS_DEADSARKIS01", "ARDICSAVED" }, new[] { "SPRITE_IS_DEADBALTH", "SAEMONFAHEED" },
                new[] { "SPRITE_IS_DEADHEXXAT", "OHH_HEXXATSUMMONED" },
                new[] { "SPRITE_IS_DEADAMSAEMON", "OHD_INSCRIBED_SAEMON" } })
            {
                StoryRule npc;
                Expect(bg2.TryGetValue(pair[0], out npc) && npc.Related.Contains(pair[1]) &&
                    Bg2Story.Rules.Single(rule => rule.Key == pair[1]).Related.Contains(pair[0]),
                    "BG2 story and NPC death code must link both ways: " + pair[1]);
            }
            Expect(!bg2["SPRITE_IS_DEADCOR"].Related.Contains("ANOMENSAERK") &&
                !bg2["SPRITE_IS_DEADSAERK"].Related.Contains("ANOMENCOR"),
                "The two Anomen routes must keep their counterpart death codes separate.");
            var first = StoryCatalog.Npcs("BGEE", save, null, null).ToDictionary(entry => entry.Key);
            foreach (string[] link in NewDeathLinks)
            {
                string death = StoryCatalog.Death + link[1];
                StoryRule npc;
                Expect(bg2.TryGetValue(death, out npc) && npc.Related.Contains(link[0]) &&
                    Bg2Story.Rules.Single(rule => rule.Key == link[0]).Related.Contains(death),
                    "BG2 story and NPC death code must link both ways: " + link[0] + " " + death);
                Expect(!first.ContainsKey(death) || !first[death].Related.Contains(link[0]),
                    "Shared names must stay with the story catalog of their game: " + death);
            }
            Expect(!first.ContainsKey("SPRITE_IS_DEADAMSAEMON") && !first.ContainsKey("SPRITE_IS_DEADSARKIS01"),
                "BG2-only death links must not seed the BGEE NPC catalog.");
        }

        private static void CheckInstalled(string root)
        {
            WorldReferences references = WorldReferences.Load(root, "zh_CN");
            Expect(references.Readable && !references.Incomplete, "Could not read full BG2EE script index.");
            var names = new HashSet<string>(references.Names, StringComparer.OrdinalIgnoreCase);
            var drizztRules = new HashSet<string> { "DRIZZTENCOUNTER", "DRIZZTFIGHTBODHI", "ATTACKEDDRIZZT" };
            var creatures = ResourceCatalog.Open(root, "zh_CN");
            Expect(creatures.CreatureNames("DRIZZT").Contains("崔斯特") &&
                creatures.CreatureNames("C6DRIZZ2").Contains("崔斯特"),
                "The base Drizzt and chapter-six encounter must resolve to the same named character.");
            foreach (StoryRule rule in Bg2Story.Rules)
            {
                string[] sources = references.Sources(rule.Key);
                string[] cited = rule.Sources.Split('、');
                foreach (string name in cited)
                    Expect(sources.Contains(name, StringComparer.OrdinalIgnoreCase), "Missing direct BG2EE reference: " + rule.Key + " " + name);
                foreach (string key in rule.Related)
                {
                    // Dead("name") is indexed as a derived death record, outside the direct GLOBAL name list.
                    // These rules also expose the base character record for lookup. The encounter checks C6DRIZZ2.
                    if (key == "SPRITE_IS_DEADDRIZZT" && drizztRules.Contains(rule.Key)) continue;
                    if (key.StartsWith("SPRITE_IS_DEAD", StringComparison.Ordinal))
                        Expect(references.Details(key).Any(reference =>
                            cited.Contains(reference.Source, StringComparer.OrdinalIgnoreCase) && IsDeathCheck(reference)),
                            "Missing BG2EE death check in a cited resource: " + rule.Key + " " + key);
                    else Expect(names.Contains(key), "Missing related BG2EE condition: " + rule.Key + " " + key);
                }
                var numeric = references.Details(rule.Key).Where(reference =>
                    reference.Kind == "寫入" && reference.Expression.StartsWith("將本值設為 ", StringComparison.Ordinal) ||
                    reference.Kind == "判斷" && (reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal) ||
                        reference.Expression.StartsWith("判斷本值 ≠ ", StringComparison.Ordinal)));
                foreach (StoryChoice choice in rule.Choices.Where(choice => choice.Value != 0))
                    Expect(numeric.Any(reference => reference.Value == choice.Value),
                        "Missing exact BG2EE choice operand: " + rule.Key + " " + choice.Value);
            }
            AssertDeathCheck(references, "MAZZYWONFIGHT", "SPRITE_IS_DEADGORF", "MAZZY.BCS");
            AssertDeathCheck(references, "GORFWONFIGHT", "SPRITE_IS_DEADMAZZY", "GORF.BCS");
            AssertDeathCheck(references, "KIDNAP", "SPRITE_IS_DEADGARKID01", "ANOMEN.BCS");
            AssertDeathCheck(references, "KIDNAP", "SPRITE_IS_DEADGARKID02", "ANOMEN.BCS");
            AssertDeathCheck(references, "PALADINGIRLDEAD", "SPRITE_IS_DEADPLGIRL01", "AR0415.BCS");
            AssertDeathCheck(references, "DEMOGORGONISDEAD", "SPRITE_IS_DEADDEMOGOR2", "AR3020.BCS");
            AssertDeathCheck(references, "NALIAKEEPPLOT", "SPRITE_IS_DEADTORGAL", "NALIAJ.DLG");
            AssertDeathCheck(references, "UNSEEINGEYE", "SPRITE_IS_DEADUNSEEINGEYE", "GAALSHT.BCS");
            AssertDeathCheck(references, "SAHKNGJOB", "SPRITE_IS_DEADSAHPR2", "SAHKNG01.DLG");
            AssertDeathCheck(references, "VILLYNATYJOB", "SPRITE_IS_DEADSAHKNG01", "SAHPR2.DLG");
            AssertDeathCheck(references, "PLAYER1SELFISH", "SPRITE_IS_DEADHELLVICT", "HELLSELF.DLG");
            AssertDeathCheck(references, "MELISSANJOB", "SPRITE_IS_DEADGROMNIR", "SARMEL01.DLG");
            AssertDeathCheck(references, "SENDAISLAVEFIGHT", "SPRITE_IS_DEADSENGUA04", "AR6102.BCS");
            AssertDeathCheck(references, "ENCLAVE", "SPRITE_IS_DEADSENDAI", "ABAZIGAL.DLG");
            AssertDeathCheck(references, "ENCLAVE", "SPRITE_IS_DEADABAZIGAL", "SENDAI.DLG");
            AssertDeathCheck(references, "KORGANTOMB", "SPRITE_IS_DEADMUMMY", "KORGANJ.DLG");
            AssertDeathCheck(references, "KORGANNOKILLSHAG", "SPRITE_IS_DEADKORSHAG", "AR0400.BCS");
            AssertDeathCheck(references, "FREESLAVES", "SPRITE_IS_DEADHAEGAN", "SLAVER1.BCS");
            AssertDeathCheck(references, "SLAVINGJERK", "SPRITE_IS_DEADHENDAK", "LEHTIN.DLG");
            AssertDeathCheck(references, "DEATHOFGROMNIR", "SPRITE_IS_DEADGROMNIR", "BALDUR25.BCS");
            AssertDeathCheck(references, "MARLOWEJOB", "SPRITE_IS_DEADMALLA01", "MARLOWE.DLG");
            AssertDeathCheck(references, "BEGINCHALLENGE2", "SPRITE_IS_DEADCHALPC01", "AR4500.BCS");
            AssertDeathCheck(references, "DRIZZTFIGHTBODHI", "SPRITE_IS_DEADC6DRIZZ2", "AR0809.BCS");
            AssertDeathCheck(references, "ATTACKEDDRIZZT", "SPRITE_IS_DEADC6DRIZZ2", "AR0809.BCS");
            AssertDeathCheck(references, "HARPERJOB", "SPRITE_IS_DEADXAPPREN1", "RYLOCK.DLG");
            AssertDeathCheck(references, "HARPERJOB", "SPRITE_IS_DEADXAPPREN2", "RYLOCK.DLG");
            AssertDeathCheck(references, "JAHEIRABANDITPLOT", "SPRITE_IS_DEADERTOF", "JAHEIRA.BCS");
            AssertDeathCheck(references, "KRUINTALKED", "SPRITE_IS_DEADKRUIN", "GITHSPWN.BCS");
            AssertDeathCheck(references, "SAREVOKTOLDPROPOSAL", "SPRITE_IS_DEADIMOEN2", "SAREV25A.DLG");
            AssertDeathCheck(references, "IMOENSUMMONED", "SPRITE_IS_DEADIMOEN2", "FATESP.DLG");
            AssertDeathCheck(references, "SENDAICUTSCENE1", "SPRITE_IS_DEADSENKEN01", "TP6109.BCS");
            AssertDeathCheck(references, "SENDAICUTSCENE2", "SPRITE_IS_DEADSENLICH", "TP6110A.BCS");
            AssertDeathCheck(references, "SENDAIFINALBATTLE", "SPRITE_IS_DEADSENDAI4", "AR6108.BCS");
            AssertDeathCheck(references, "ANOMENCOR", "SPRITE_IS_DEADCOR", "AR1001.BCS");
            AssertDeathCheck(references, "ANOMENSAERK", "SPRITE_IS_DEADSAERK", "AR0505.BCS");
            AssertDeathCheck(references, "ANOMENKELDORNFIGHT", "SPRITE_IS_DEADKELDORN", "ANVSKEL.BCS");
            AssertDeathCheck(references, "TIRISJOB", "SPRITE_IS_DEADTRSKIN01", "TRSKIN02.DLG");
            AssertDeathCheck(references, "ZAHRAAJOB", "SPRITE_IS_DEADTRRAK01", "TRGENI01.DLG");
            AssertDeathCheck(references, "GROVEPOISONED", "SPRITE_IS_DEADTREVIL02", "AR1901.BCS");
            AssertDeathCheck(references, "IGENPLOT", "SPRITE_IS_DEADRIGEN01", "AR1100.BCS");
            AssertDeathCheck(references, "PATSYJOB", "SPRITE_IS_DEADBAZGAU01", "BAZPAT01.DLG");
            AssertDeathCheck(references, "PCKILLEDMALLA", "SPRITE_IS_DEADMALLA01", "MARLOWE.DLG");
            AssertDeathCheck(references, "KISERJOB", "SPRITE_IS_DEADSARCNT01", "SARKIS01.DLG");
            AssertDeathCheck(references, "KISERJOB", "SPRITE_IS_DEADSARMAG01", "SARKIS01.DLG");
            AssertDeathCheck(references, "KISERSPAWN5014", "SPRITE_IS_DEADSARKIS01", "AR5014.BCS");
            AssertDeathCheck(references, "SAEMONLEAVE", "SPRITE_IS_DEADAMSAEMON", "AR5504.BCS");
            AssertDeathCheck(references, "MONKSPAWNEDSMUGGLERPLOT", "SPRITE_IS_DEADAMCARRAS", "AR5504.BCS");
            AssertDeathCheck(references, "ALIBAKKARJOB", "SPRITE_IS_DEADTRFUED01", "TRFUED05.DLG");
            AssertDeathCheck(references, "LURRAXOLJOB", "SPRITE_IS_DEADTRFUED05", "TRFUED01.DLG");
            AssertDeathCheck(references, "OGREALLIANCE", "SPRITE_IS_DEADMADULF", "AR1100.BCS");
            AssertDeathCheck(references, "THRALLORB", "SPRITE_IS_DEADPWARDEN", "PTAGGET.DLG");
            AssertDeathCheck(references, "SAMIAPREEMPTED", "SPRITE_IS_DEADSAMIA", "AR1202.BCS");
            AssertDeathCheck(references, "ARDICSAVED", "SPRITE_IS_DEADSARKIS01", "SARSON01.DLG");
            AssertDeathCheck(references, "SAEMONFAHEED", "SPRITE_IS_DEADBALTH", "AMFAHEED.DLG");
            AssertDeathCheck(references, "OHH_HEXXATSUMMONED", "SPRITE_IS_DEADHEXXAT", "FATESP.DLG");
            AssertDeathCheck(references, "OHD_INSCRIBED_SAEMON", "SPRITE_IS_DEADAMSAEMON", "OHDSCROL.DLG");
            foreach (string[] link in NewDeathLinks)
            {
                AssertDeathCheck(references, link[0], StoryCatalog.Death + link[1], link[2]);
                Expect(creatures.CreatureNames(link[1]).Length > 0,
                    "Missing name for the installed BG2 NPC death code: " + link[1]);
            }
            Expect(creatures.CreatureNames("AMSAEMON").Contains("赛蒙·哈瓦里安") &&
                creatures.CreatureNames("PPSAEM").Contains("赛蒙·哈瓦里安") &&
                !Bg2Story.Rules.Single(rule => rule.Key == "SAEMONLEAVE").Related.Contains("SPRITE_IS_DEADPPSAEM"),
                "Saemon's same-name Spellhold and Amkethran instances must remain separate.");
            Expect(creatures.CreatureNames("BODHI").Contains("芭荻") && creatures.CreatureNames("C6BODHI").Contains("芭荻") &&
                !Bg2Story.Rules.Single(rule => rule.Key == "SHADOWFIGHTBODHI").Related.Contains("SPRITE_IS_DEADBODHI"),
                "Aran checks chapter-six Bodhi, distinct from the earlier character with the same name.");
            Expect(creatures.CreatureNames("AMMERC03").Contains("佣兵") && creatures.CreatureNames("AMMERC04").Contains("佣兵") &&
                Bg2Story.Rules.Single(rule => rule.Key == "ASANAPLOT").Related.Contains("SPRITE_IS_DEADAMMERC03") &&
                Bg2Story.Rules.Single(rule => rule.Key == "ASANAPLOT").Related.Contains("SPRITE_IS_DEADAMMERC04"),
                "The mayor uses separate death records for the two same-name mercenaries.");
            var outcomes = new[] { 7, 24 }.Select(state => references.DialogueState("UDSVIR05.DLG", state).Single()).ToArray();
            Expect(outcomes[0].Transition == 21 && outcomes[0].Ends && outcomes[1].Transition == 48 &&
                outcomes[1].NextState == 25 && outcomes.All(r => r.Actions.Any(a =>
                    a.Name.Equals("RESCUEDSVIRFCHILD", StringComparison.OrdinalIgnoreCase) && a.Instruction.Value == 2)),
                "The gift and the death report must both set the same child quest outcome.");
            WorldReference rescue = references.Details("ASANAPLOT").Single(reference =>
                reference.Source == "AMMAYOR.BCS" && reference.Kind == "寫入" && reference.Value == 3);
            Expect(references.WritingSections(rescue).Any(section =>
                new[] { "SPRITE_IS_DEADAMMERC03", "SPRITE_IS_DEADAMMERC04" }.All(death =>
                    section.Conditions.Any(condition => condition.Name.Equals(death, StringComparison.OrdinalIgnoreCase) &&
                        IsDeathCheck(condition.Instruction) && !condition.Instruction.Expression.Contains("對結果取否定")))),
                "The mayor's transition to branch 3 checks both mercenaries' deaths in the same rule.");
            Expect(Bg2Story.Rules.Single(rule => rule.Key == "DEMONWALKS").Label(0) == null &&
                Bg2Story.Rules.Single(rule => rule.Key == "ASANAPLOT").Label(5) == null,
                "Unmapped Underdark and Amkethran states must remain unknown.");
            WorldReference retreat = references.Details("ATTACKEDSHADOW").Single(reference =>
                reference.Source == "C6THIEF.BCS" && reference.Kind == "寫入" && reference.Value == 2);
            Expect(references.WritingSections(retreat).Any(section => section.Conditions.Any(condition =>
                condition.Name.Equals("SPRITE_IS_DEADC6ARKAN", StringComparison.OrdinalIgnoreCase) &&
                IsDeathCheck(condition.Instruction) && !condition.Instruction.Expression.Contains("對結果取否定"))),
                "The Shadow Thief retreat can write 2 when Arkanis is dead, independently of his dialogue.");
            Expect(creatures.CreatureNames("SENDAI4").Contains("仙黛") &&
                creatures.CreatureNames("SENDAI").Contains("仙黛") &&
                creatures.CreatureNames("IMOEN2").Contains("爱蒙"), "The named Sendai instances and Imoen death code must resolve.");
            Console.WriteLine("BG2 story references and exact nonzero choice operands verified for {0} rules.", Bg2Story.Rules.Length);
        }

        private static bool IsDeathCheck(WorldReference reference)
        {
            return reference.Kind == "判斷" && reference.Expression.Contains("死亡紀錄");
        }

        private static void AssertDeathCheck(WorldReferences references, string key, string death, string source)
        {
            StoryRule rule = Bg2Story.Rules.Single(item => item.Key == key);
            Expect(rule.Related.Contains(death) && references.Details(death).Any(reference =>
                reference.Source.Equals(source, StringComparison.OrdinalIgnoreCase) && IsDeathCheck(reference)),
                "Missing exact BG2EE death check: " + key + " " + death + " " + source);
        }

        private static IEnumerable<object> Choices(object rule)
        {
            return ((IEnumerable)Read(rule.GetType(), rule, "Choices")).Cast<object>();
        }

        private static void AssertRule(Dictionary<string, object> rules, string key, string category, string source, params int[] values)
        {
            object rule;
            Expect(rules.TryGetValue(key, out rule), "Missing BG2 story rule: " + key);
            Expect(Get<string>(rule, "Category") == category, "Unexpected classification: " + key);
            Expect(Get<string>(rule, "Sources").Contains(source), "Missing verified resource: " + key);
            Expect(Choices(rule).Select(choice => Get<int>(choice, "Value")).OrderBy(value => value).SequenceEqual(values),
                "Unexpected supported values: " + key);
        }

        private static T Get<T>(object target, string field)
        {
            return (T)Read(target.GetType(), target, field);
        }

        private static object Read(Type type, object target, string field)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var member = type.GetField(field, flags);
            if (member != null) return member.GetValue(target);
            var property = type.GetProperty(field, flags);
            if (property != null) return property.GetValue(target, null);
            throw new Exception("Missing story metadata member: " + field);
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        // Pin each authored route to its original entry resource as well as its
        // campaign. Different conversations can start with the same variable.
        static Func<RouteEvidence,QuestFact> RouteRule(string game,QuestFlow flow)
        {
            var first=flow.Steps[0];
            switch(game+"|"+flow.Book+"|"+first.Key.ToUpperInvariant()+"|"+first.Source.ToUpperInvariant())
            {
                case "BGEE|Main|DRIZZTFIGHT|DRIZZT.DLG":
                case "BGEE|Main|HURGANQUEST|HURGAN.DLG":
                case "BGEE|Main|BRUNQUEST|FARMBR.DLG":
                case "BGEE|Main|CHECKEDSEVENSUNS|SCAR.DLG":
                case "BGEE|Main|TALKEDTODREPPIN|DREPPI.DLG":
                case "BGEE|Main|TALKEDTOGARRICK|GARRCUT.BCS":
                case "BGEE|Main|SHARTEELFIGHT|SHARTE.DLG":
                case "BGEE|Main|CORANWYVERN|CORANJ.DLG":
                case "BGEE|Main|HELPLUSSELYN|LUSSEL.DLG":
                case "BGEE|Main|BD_ARKION_QUEST|ARKION.DLG":
                case "BGEE|Main|TALKEDTOMAYOR|BERRUN.DLG":
                case "BGEE|Main|ENTEREDBEREGOST|AR3300.BCS":
                case "BGEE|Main|JOINEDBANDITS|TEVEN.DLG":
                case "BGEE|Main|BD_KIVANS_REVENGE|KIVAN.DLG":
                case "BGEE|Main|SPOKETOKHALID|JAHEIR.DLG":
                case "BGEE|Main|MINEFLOOD|YESLIJ.DLG":
                case "BGEE|Main|SPOKENTOSCAR|SCAR.DLG":
                case "BGEE|Main|TALKEDTOALDETH|ALDETH.DLG":
                case "BGEE|Main|ALDETHMOVE|ALDETH.DLG":
                case "BGEE|Main|LOTHANDERMOVE|MAREK.DLG":
                case "BGEE|Main|TALKEDTOALATOS|ALATOS.DLG":
                case "BGEE|Main|DELTHYRMOVE|DELTHY.DLG":
                case "BGEE|Main|HUSAMMOVE|HUSAM.DLG":
                case "BGEE|Main|DORNCDEV|DORN.BCS":
                case "BGEE|Main|NEERA_START|NEERA.DLG":
                case "BGEE|Main|GOBLINS_KILLED|NEADOY.DLG":
                case "BGEE|Main|SORREM_SEVEN_SUNS|RSSORREM.DLG":
                case "BGEE|Main|APPLICANTS_CHARGE|RSDAPPSU.DLG":
                case "BGEE|Main|ELDOTHMOVE|ELDOTJ.DLG":
                case "BGEE|Main|MINSC_WITH_DYNAHEIR|DYNAHE.DLG":
                case "BGEE|Main|METMENDAS|MENDA1.DLG":
                case "BGEE|Main|KAISHAS1|KAISH.DLG":
                case "BGEE|Main|DRATALK|DRADEE.DLG":
                case "BGEE|Main|MARAQUEST|MARALE.DLG":
                case "BGEE|Main|FARTALK|FARTHI.DLG":
                case "BGEE|Main|ENTEREDDURLAG|AR0500.BCS":
                case "BGEE|Main|DURTOMB|DURTOMB.BCS":
                case "BGEE|Main|HELPRAMAZITH|RAMAZI.DLG":
                case "BGEE|Main|TENYAHIT|TENYA.DLG":
                case "BGEE|Main|HELPJALANTHA|JALANT.DLG":
                case "BGEE|Main|CHARLESTONMOVED|CHARLE.DLG":
                case "BGEE|Main|AREANAAMOUNT|NOBW8.DLG":
                case "BGEE|Main|BASSILUSDEAD|KELDDA.DLG":
                case "BGEE|Main|STARTEDPHEIRKASQUEST|PHEIRK.DLG":
                case "BGEE|Main|HELPHENTOLD|HENTOL.DLG":
                    return CoastRoute;
                case "BGEE|Expansion|BD_124_STATUS|BDPRIN.DLG":
                case "BGEE|Expansion|BD_SDD302_UNCOMMON_COLD|BDDOSIA.DLG":
                case "BGEE|Expansion|BD_ROUSERS|BDFFVIDA.DLG":
                case "BGEE|Expansion|BD_123_STATUS|BDISABEL.DLG":
                case "BGEE|Expansion|BD_SDD705_TURIN|BDTURIN.DLG":
                case "BGEE|Expansion|BD_SDD315|BDPCRUS.DLG":
                case "BGEE|Expansion|BD_SDD307|BDCHORST.DLG":
                case "BGEE|Expansion|BD_SDD305_DEN_OF_THIEVES|BDSTONEH.DLG":
                case "BGEE|Expansion|BD_BAELOTH_INTRO|BDBCRW.BCS":
                case "BGEE|Expansion|BD_SDD215_PRITCHARD|BDPRITCH.DLG":
                case "BGEE|Expansion|BD_PORIOS_SURRENDER|BDPORIOS.DLG":
                case "BGEE|Expansion|BD_MUMMY_PLOT|BDSARC02.BCS":
                case "BGEE|Expansion|BD_HEARD_SEDITIOUS_TALK|BDARAYA.DLG":
                case "BGEE|Expansion|BD_MET_OPHYLLIS|BDOPHYLL.DLG":
                case "BGEE|Expansion|BD_SKIE_ENTAR_CAELAR|BDSKIE.DLG":
                case "BGEE|Expansion|BD_PC_WILLING_SURRENDER|BDDELANC.DLG":
                case "BGEE|Expansion|BD_SDD350_DISCOVERED_CABAL|BDDM03.DLG":
                case "BGEE|Expansion|BD_HALATA_RELEASED|BDKHERR.BCS":
                case "BGEE|Expansion|BD_MINSC_FOLLOWUP|BDMINSC.DLG":
                case "BGEE|Expansion|BD_EDWIN_JOIN|BDEDWIN.DLG":
                case "BGEE|Expansion|BD_VOGHILN_JOIN|BDVOGHIL.DLG":
                case "BGEE|Expansion|BD_SPOKEN_SAFANA|BDSAFANA.DLG":
                case "BGEE|Expansion|BD_SPOKEN_RASAAD|BDRASAAD.DLG":
                case "BGEE|Expansion|BD_GLINT_PLOT|BDGLINT.DLG":
                case "BGEE|Expansion|BD_TALKED_TO_MIZHENA|BDMIZHEN.DLG":
                case "BGEE|Expansion|BD_FOUND_SPIDER_CAVE|BD0114.BCS":
                case "BGEE|Expansion|BD_MURSCHAMPION|BDMURS.DLG":
                case "BGEE|Expansion|BD_SDD221|BDDGOB.BCS":
                case "BGEE|Expansion|BD_SDD221_KRUNTUR|BD5300KR.BCS":
                case "BGEE|Expansion|BD_SDD251|BDBATTUK.DLG":
                case "BGEE|Expansion|BD_THRIX_PLOT|BDTHRIX.DLG":
                case "BGEE|Expansion|CHAPTER|FAMIL1.DLG":
                case "BGEE|Expansion|BD_BRIDGEFORT_PLOT|BDKHALID.DLG":
                case "BGEE|Expansion|BD_BARGHEST_PLOT|BDBARGHE.DLG":
                case "BGEE|Expansion|BD_SDD201_MISSING_PATROL|BDGUAR20.DLG":
                case "BGEE|Expansion|BD_KNOW_DARAN|BDDARAN.DLG":
                case "BGEE|Expansion|BD_DEEPVEIN_TROOPS|BDDEEP.DLG":
                case "BGEE|Expansion|BD_GREEN_DRAGON_AWAKE|BDEGGS.BCS":
                case "BGEE|Expansion|BD_205_FORGE_VOIDSTONES|BDJEGG.DLG":
                case "BGEE|Expansion|BD_205_FORGE_CARAPACE|BDJEGG.DLG":
                case "BGEE|Expansion|BD_JEGG_PLOT|BDJEGG.DLG":
                case "BGEE|Expansion|BD_208_STATUS|BDTHIRRI.BCS":
                case "BGEE|Expansion|BD_SDD222|BDJUNIA.DLG":
                case "BGEE|Expansion|BD_SDD222|BDTHARAN.DLG":
                case "BGEE|Expansion|BD_SDD225|BDOTILDA.DLG":
                case "BGEE|Expansion|BD_PATIENT_XERRA|BDXERRA.DLG":
                case "BGEE|Expansion|BD_SORALIS_TALK|BDSORALI.DLG":
                case "BGEE|Expansion|BDMENHI2_RUNE|BDMENHI2.DLG":
                case "BGEE|Expansion|BD_EXPLOSIVES_PLOT|BDDELANC.DLG":
                    return SiegeRoute;
                case "BG2EE|Main|DRIZZTENCOUNTER|AR2601.BCS":
                case "BG2EE|Main|PLAYERLOOKSLIKEDROW|UDSILVER.DLG":
                case "BG2EE|Main|NALIAWENTTOFUNERAL|NALIAJ.DLG":
                case "BG2EE|Main|TIRISJOB|TRSKIN02.DLG":
                case "BG2EE|Main|HAERDALISPLOTSTARTED|RAELIS.DLG":
                case "BG2EE|Main|JAHEIRABANDITPLOT|JAHEIRA.BCS":
                case "BG2EE|Main|CERNDIGAROL|CERND.BCS":
                case "BG2EE|Main|YOSHIMOSHADOWTROUBLE|RENAL.DLG":
                case "BG2EE|Main|JANMOVE|TRAX.DLG":
                case "BG2EE|Main|EDWINWANTSSCROLL|EDWINJ.DLG":
                case "BG2EE|Main|BEHOLDERPLOT|BHOISIG.DLG":
                case "BG2EE|Main|OHN_TELANA_PLOT|OHNTELAN.DLG":
                case "BG2EE|Main|OHR_PLOT|RASAAD.DLG":
                case "BG2EE|Main|PALA|DANNO1.DLG":
                case "BG2EE|Main|GORFBYSTANDER|MAZZYJ.DLG":
                case "BG2EE|Main|VALYGARHOME|VALYGAR.DLG":
                case "BG2EE|Main|KORGANTOMB|AR0802.BCS":
                case "BG2EE|Main|HENDAKTOLD|HENDAK.DLG":
                case "BG2EE|Main|UMARPLOT|BALDUR.BCS":
                case "BG2EE|Main|TALKEDTOMADULF|UHOGRE01.DLG":
                case "BG2EE|Main|DOMAINPALADINBATTLE|AR1200.BCS":
                case "BG2EE|Main|SAHKNGJOB|SAHKNG01.DLG":
                case "BG2EE|Main|ELHANFINISHEDSPEAKING|C6ELHAN2.DLG":
                case "BG2EE|Main|TALKEDTOSETHLE|SETHLE.DLG":
                case "BG2EE|Main|USEDCRYPT0331|CRYPT331.BCS":
                case "BG2EE|Main|NALIAMOVE|NALIA.DLG":
                case "BG2EE|Main|RENALJOB|RENAL.DLG":
                case "BG2EE|Main|METTEOS|MGTEOS01.DLG":
                case "BG2EE|Main|SAERKPLOT|TERL.DLG":
                case "BG2EE|Main|PALADINORDER|HPRELATE.DLG":
                case "BG2EE|Main|DRUIDSTRONGHOLD|CECHALLE.DLG":
                case "BG2EE|Main|ALIBAKKARREFUSED|TRFUED05.DLG":
                case "BG2EE|Main|DENNISHASGONG|WISH.DLG":
                case "BG2EE|Main|NALIAMESSAGE|NALIAMES.DLG":
                case "BG2EE|Main|UDSOLTIMERON|BALDUR.BCS":
                case "BG2EE|Main|UDMOVETOBEHOLDER|UDPHAE01.DLG":
                case "BG2EE|Main|SOLAUFEINLIKES|UDSOLA01.DLG":
                case "BG2EE|Main|ASKEDFORBOOK|UDSVIR04.DLG":
                case "BG2EE|Main|DROWSLAVESFREE|DADROW03.DLG":
                case "BG2EE|Main|OHN_AMANIS_PLOT|OHNAMANI.DLG":
                    return AmnRoute;
                case "BG2EE|Expansion|MELISSANJOB|SARMEL01.DLG":
                case "BG2EE|Expansion|MARLOWEJOB|MARLOWE.DLG":
                case "BG2EE|Expansion|SENDAICUTSCENE1|TP6109.BCS":
                case "BG2EE|Expansion|IYCANTHQUEST|BAZEYE01.DLG":
                case "BG2EE|Expansion|GUARDBROUGHTBALTHAZAR|AMMGRD.BCS":
                case "BG2EE|Expansion|MONKSPAWNEDSMUGGLERPLOT|AR5504.BCS":
                case "BG2EE|Expansion|INFORMERPLOT|SARCPT01.DLG":
                case "BG2EE|Expansion|OHH_CABRINA25|HEXXA25.BCS":
                case "BG2EE|Expansion|OHN_SZASS_PLOT|OHNSZASS.DLG":
                case "BG2EE|Expansion|TALKEDSARMEL01|SARMEL01.DLG":
                case "BG2EE|Expansion|INFORMPLOTCUTACTIVE|AR5015.BCS":
                case "BG2EE|Expansion|ARCHERTALK|AMARCH01.DLG":
                    return AmnRoute;
                case "IWDEE|Main|JOIN_POSSE|DHROTH.DLG":
                case "IWDEE|Main|KNOW_EVERARD|DEVERARD.DLG":
                case "IWDEE|Main|ALDWIN_STORY|DAMELIA.DLG":
                case "IWDEE|Main|VALE_QUEST|DARUNDEL.DLG":
                case "IWDEE|Main|TEMPLE_QUEST|DARUNDEL.DLG":
                case "IWDEE|Main|EGENIA_TALKED|DEGENIA.DLG":
                case "IWDEE|Main|CDTALKEDALBION|DALBION.DLG":
                case "IWDEE|Main|ASTRO1|DGELARIT.DLG":
                case "IWDEE|Main|KAYLESSAQUEST|DKAYLESS.DLG":
                case "IWDEE|Main|BANDOTH_QUEST|DBANDOTH.DLG":
                case "IWDEE|Main|GET_KEY|DGARETH.DLG":
                case "IWDEE|Main|VOICE_QUEST|DNYM.DLG":
                case "IWDEE|Main|LLEW_SHIELD|DDIRTYLL.DLG":
                case "IWDEE|Main|KRILAG_BADGE|AR6003.BCS":
                case "IWDEE|Main|POQUELIN_HOSTILE|LDPOQUE1.BCS":
                    return DaleRoute;
                case "IWDEE|Expansion|KNOW_ASSASSIN|DARDEN.DLG":
                case "IWDEE|Expansion|KNOW_DOOGAL_STORY|DDOOGAL.DLG":
                case "IWDEE|Expansion|AMBERE_FAMILY|DAMBERE.DLG":
                case "IWDEE|Expansion|KNOW_MIRROR_DOOR|DHAILEE.DLG":
                case "IWDEE|Expansion|MURDAUGH_QUEST|DMURDAUG.DLG":
                case "IWDEE|Expansion|KNOW_VEXING|DVEXING.DLG":
                case "IWDEE|Expansion|TIERNON_MAKES_SHIELD|SCTIESHL.BCS":
                case "IWDEE|Expansion|KNOW_PURVIS|DHAILEE.DLG":
                case "IWDEE|Expansion|KNOW_KIERAN|DMURDAUG.DLG":
                    return DaleRoute;
                case "IWDEE|Trials|KNOW_LUREMASTER|DLURE.DLG":
                case "IWDEE|Trials|HARALD_STORY|DHARALD.DLG":
                case "IWDEE|Trials|AR9800_VISITED|AR9800.BCS":
                case "IWDEE|Trials|AR9705_VISITED|AR9705.BCS":
                case "IWDEE|Trials|AR9700_VISITED|AR9700.BCS":
                case "IWDEE|Trials|SPAWN_ERRIS|CPERRIST.BCS":
                case "IWDEE|Trials|AR9701_VISITED|AR9701.BCS":
                case "IWDEE|Trials|AR9708_VISITED|AR9708.BCS":
                    return DaleRoute;
                case "BGEE|Main|METBRAGE|BRAGE.DLG":
                case "BGEE|Main|TALKEDTOFIREBEAD|FIREBE.DLG":
                case "BGEE|Main|OHHULLINPROGRESS|HULL.DLG":
                case "BGEE|Main|HELPPERDUE|PERDUE.DLG":
                case "BGEE|Main|TALKEDTOCHICKEN|MELICA.DLG":
                case "BGEE|Main|KAGAIN_HEARDOFFER|KAGAIN.DLG":
                case "BGEE|Main|HELPMINSC|MINSCJ.DLG":
                case "BGEE|Main|FINDDYNAHEIR|EDWINJ.DLG":
                case "BGEE|Main|HELPJEBADOH|SONNER.DLG":
                case "BGEE|Main|REFUSEBREVLIK|BREVLI.DLG":
                case "BGEE|Main|HELPELTAN|DELTAN.DLG":
                case "BGEE|Main|PRISM_WORK_IS_COMPLETE|PRISM.DLG":
                case "BGEE|Main|BRIELBARAMOVE|BRIELB.DLG":
                case "BGEE|Main|GIVENEURICQUEST|NADIN.DLG":
                case "BGEE|Main|HELPGHORAK|GHORAK.DLG":
                case "BGEE|Main|HELPPETRINE|PETRIN.DLG":
                case "BGEE|Main|BD_TRANZIG_LET_GO|TRANZI.DLG":
                case "BGEE|Main|GAMAZ_DEFEATED|RSGAMAZ.BCS":
                case "BGEE|Main|DELAINYTALK|DELAINY1.DLG":
                case "BGEE|Main|AVARICE|AVARICE.DLG":
                case "BGEE|Main|DEALWITHBITCH|KIRINHAL.DLG":
                case "BGEE|Main|TALKEDTOLAERTA|LAERTA.DLG":
                case "BGEE|Main|SHOALHIT|SHOAL.BCS":
                case "BGEE|Main|MAGREB_PC|NEMAGREB.DLG":
                    return CoastBranches;
                case "BGEE|Expansion|BD_DRY_CRIER|BDROBEL.DLG":
                case "BGEE|Expansion|BD_SDD119_PLAY|BDIRINA.DLG":
                case "BGEE|Expansion|BD_DARIOS|BDHALAT.DLG":
                case "BGEE|Expansion|SDD303|BDSAFANJ.DLG":
                case "BGEE|Expansion|BD_NEERA_PLOT|BDNEERA.DLG":
                case "BGEE|Expansion|BD_BF_WARDSTONE_PLOT|BDJAHEIR.DLG":
                case "BGEE|Expansion|BD_DOD_FIND_GURN|BDDEEP.DLG":
                case "BGEE|Expansion|BD_205_STATUS|BDBFORT4.BCS":
                case "BGEE|Expansion|BD_123_TSOLAK_DEFEATED|BDTSOLAK.BCS":
                case "BGEE|Expansion|BD_PCFORCHIEF|BDMURS.DLG":
                case "BGEE|Expansion|BD_PC_HEARD_OF_BELBEN|BDBETROR.DLG":
                    return SiegeBranches;
                case "BG2EE|Main|TALKEDTOSVIRFDAD|UDSVIR05.DLG":
                case "BG2EE|Main|PHAEREJOB|UDPHAE01.DLG":
                case "BG2EE|Main|LYROSJOB|LYROS.DLG":
                case "BG2EE|Main|AERIETRANSFORM|AERIE.DLG":
                case "BG2EE|Main|LOGANJOB1|CELOGAN.DLG":
                case "BG2EE|Main|ALIBAKKARJOB|TRFUED05.DLG":
                case "BG2EE|Main|ORDERFIGHTBODHI|HPRELATE.DLG":
                case "BG2EE|Main|MAZZYFREED|MAZZY.DLG":
                case "BG2EE|Main|ANOMENSAERK|BANOMEN.DLG":
                case "BG2EE|Main|NALIAKEEPCONTROL|CUT32N.BCS":
                case "BG2EE|Main|SHADOWLORDDEAD|CUT30A.BCS":
                case "BG2EE|Main|PLAYHOUSE|RAELIS.DLG":
                case "BG2EE|Main|TANNEREXPOSED|AR0502.BCS":
                case "BG2EE|Main|ARKANISFIGHTBODHI|AR0808.BCS":
                case "BG2EE|Main|JOYEMOVE|PPJOYE2.DLG":
                case "BG2EE|Main|PLAYER1FEAR|HELLFEAR.DLG":
                case "BG2EE|Main|RAELISOPENPORTAL|CUT17A.BCS":
                case "BG2EE|Main|SARLESSPAWN|SCBUTLER.DLG":
                case "BG2EE|Main|NALIATORGALDIES|NALIA.BCS":
                    return AmnBranches;
                case "BG2EE|Expansion|TALKEDTOSAREVOK|SAREV25A.DLG":
                case "BG2EE|Expansion|TALKEDTOFATESP|FATESP.DLG":
                case "BG2EE|Expansion|OHH_HEXXATSUMMONED|FATESP.DLG":
                case "BG2EE|Expansion|KNOWMARLOWE|AMGRAV01.DLG":
                case "BG2EE|Expansion|TALKEDTOLICH|AMLICH01.DLG":
                case "BG2EE|Expansion|SAEMONLEAVE|AR5500.BCS":
                    return AmnBranches;
                case "IWDEE|Main|KNOW_ORRICK|DGUS.DLG":
                    return DaleBranches;
                case "IWDEE|Expansion|KNOW_EDION|DEDION.DLG":
                    return DaleBranches;
                default: return null;
            }
        }

        sealed class RouteEvidence
        {
            internal readonly string Key,Source;
            readonly Dictionary<string,int> writes=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string,int> reads=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            readonly List<string> tags=new List<string>();
            readonly QuestProgress owner;
            readonly QuestFlow flow;
            readonly Dictionary<string,QuestStep> proofs=new Dictionary<string,QuestStep>(StringComparer.OrdinalIgnoreCase);
            bool ambiguous;

            internal RouteEvidence(QuestProgress owner,QuestFlow flow)
            {
                this.owner=owner;
                this.flow=flow;
                Key=flow.Steps[0].Key.ToUpperInvariant();
                Source=flow.Steps[0].Source.ToUpperInvariant();
            }

            // A check in a dialogue is not evidence the dialogue occurred.
            // Accept one saved value per key, even for repeated dialogue choices.
            internal QuestFact Resolve(Func<RouteEvidence,QuestFact> rule)
            {
                foreach(var group in flow.Steps.GroupBy(s=>s.Key,StringComparer.OrdinalIgnoreCase))
                {
                    string key=group.Key.ToUpperInvariant();
                    int? n=owner.Value(key);
                    if(!n.HasValue) continue;
                    var matched=group.Where(s=>s.Value==n).ToArray();
                    if(matched.Length==0) continue;
                    var writers=BranchEvidence.ForValue(owner.index,key,n.Value,true)
                        .Where(p=>p.Exact && p.Actions.Any(a=>Same(a.Name,key) && !a.Instruction.IsIncrement &&
                            a.Instruction.Kind=="寫入" && a.Instruction.Value==n))
                        .Select(p=>p.Source).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                    if(writers.Any(owner.index.IsOverride)) return Unverified(new QuestFact());
                    bool written=false;
                    foreach(var step in matched)
                    {
                        if(n!=0 && writers.Contains(step.Source,StringComparer.OrdinalIgnoreCase))
                        {
                            written=true;
                            continue;
                        }
                        if(BranchEvidence.ForValue(owner.index,key,n.Value,false).Any(p=>p.Exact &&
                            Same(p.Source,step.Source) && p.Conditions.Any(c=>Same(c.Name,key) &&
                            c.Instruction.Evaluate(n)==true))) reads[key]=n.Value;
                        else if(n!=0) return Unverified(new QuestFact());
                    }
                    if(!written) continue;
                    writes.Add(key,n.Value);
                    tags.Add(key+"="+n);
                    if(matched.Length>1 || writers.Length>1) ambiguous=true;
                    else proofs.Add(key,matched[0]);
                }
                if(writes.Count==0) return Pending();
                return rule(this) ?? Pending();
            }

            internal bool Has(string key,params int[] values)
            {
                int n;
                return writes.TryGetValue(key,out n) && (values.Length==0 || values.Contains(n));
            }
            internal bool Read(string key,int value)
            {
                int n;
                if(!reads.TryGetValue(key,out n) || n!=value) return false;
                string tag=key+"="+n;
                if(!tags.Contains(tag)) tags.Add(tag);
                return true;
            }
            internal int Count(int value,params string[] keys)
            {
                return keys.Count(key=>Has(key,value));
            }
            QuestFact Report(QuestResult result,string zh,string en,string resolution=null)
            {
                string tag=String.Join(" · ",tags)+"\r\n";
                var f=new QuestFact();
                if(result==QuestResult.Unknown) f.Conflict=true;
                else
                {
                    f.Occurred(result);
                    // A shared clue must not obscure a unique ending. Never
                    // promote an unrelated earlier clue to the resolution.
                    if(resolution!=null) proofs.TryGetValue(resolution,out f.EvidenceStep);
                    else if(writes.Count==1 && !ambiguous) f.EvidenceStep=proofs.Values.Single();
                }
                if(ambiguous)
                {
                    zh+=" 部分紀錄有多個來源，無法確定當時走哪條路線。";
                    en+=" Some records have multiple sources. The exact route is unconfirmed.";
                }
                return f.Explain(tag+zh,tag+en);
            }
            internal QuestFact Active(string zh,string en,string nextKey=null,int nextValue=1)
            {
                var fact=Report(QuestResult.Active,zh,en);
                if(nextKey!=null && owner.Value(nextKey)!=nextValue)
                {
                    var targets=flow.Steps.Where(s=>Same(s.Key,nextKey) && s.Value==nextValue).ToArray();
                    if(targets.Length==1 && owner.VerifiedTarget(targets[0])) fact.SuggestedStep=targets[0];
                }
                return fact;
            }
            internal QuestFact ShieldOrder(string key,string zh,string en)
            {
                // Use the collection step's verified game clock, including the
                // strict deadline and unavailable smith. A commission alone
                // must never offer a collection button.
                var gate=owner.Shield(new QuestFact(),1,2,Same(key,"NYM_SHIELD"));
                var f=Active(zh+gate.Zh,en+" "+gate.En,gate.Eligible==true ? key : null,2);
                f.Eligible=gate.Eligible;
                f.NextBlocked=gate.Eligible==false;
                return f;
            }
            internal QuestFact Done(string zh,string en) {return Report(QuestResult.Completed,zh,en);}
            internal QuestFact DoneAt(string key,string zh,string en) {return Report(QuestResult.Completed,zh,en,key);}
            internal QuestFact FailedAt(string key,string zh,string en) {return Report(QuestResult.Failed,zh,en,key);}
            internal QuestFact Conflict(string zh,string en) {return Report(QuestResult.Unknown,zh,en);}
        }
    }
}

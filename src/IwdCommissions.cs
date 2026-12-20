using System.Text;

namespace ThreeRealms
{
    internal sealed partial class IwdProgress
    {
        // Price, material and stage are separate checks. Neither a spare shell nor a
        // dagger in the inventory can establish a purchase or identify the buyer.
        string Commission(bool nym,bool en)
        {
            int? stage=Value(nym ? "NYM_SHIELD" : "LLEW_SHIELD");
            string material=nym ? "BEETSHLD" : "HIDEBEE";
            string product=nym ? "NYMSHLD" : "BEETSHLD";
            string death=nym ? "SPRITE_IS_DEADNYM" : "SPRITE_IS_DEADDIRTLLEW";
            var text=new StringBuilder();
            text.AppendLine();
            if(stage!=2 && Value(death)>0)
                text.Append(Changes(death,en)).Append(Field(death,en)).AppendLine(en ?
                    " · A death count is recorded. Check whether this NPC is still available before traveling." :
                    "　有死亡計數，前往之前先確認這位人物是否仍能交談。");
            text.Append(en ? "Direct inventory  " : "直接攜帶　").Append(Item(material,en)).Append(" / ").Append(Item(product,en));
            if(nym) text.Append(" / ").Append(Item("NYMDAGG",en));
            text.AppendLine();
            if(stage==0 || !stage.HasValue)
            {
                bool? gate=Has(material) & (stage.HasValue ? stage==0 : (bool?)null);
                text.Append(en ? "Material and stage  " : "材料與階段　").Append(Result(gate,en))
                    .Append(en ? " · Draft · Gold " : "　草稿金幣 ").AppendLine(save.Gold.ToString());
                if(nym)
                {
                    text.AppendLine(en ?
                        "S11/R42 also requires a prior conversation with Nym. Check that in game. Payment options follow." :
                        "S11/R42 另須曾與尼姆交談，請在遊戲確認。以下分列三種付費回應。");
                    text.Append("S12/R46  ").AppendLine(Price(30000,en));
                    text.Append("S12/R48 → S14/R52  ").Append(Price(33000,en))
                        .AppendLine(en ? " + NYMDAGG immediately" : "，立即取得 NYMDAGG");
                    text.Append("S12/R48 → S14/R54 → S16/R58  ").Append(Price(28000,en));
                }
                else
                {
                    text.AppendLine(en ?
                        "Opening quotes by speaker, using base stats. Check current effects in game." :
                        "各隊員的開場報價按基礎值估算，請在遊戲核對即時加成。");
                    foreach(var actor in save.Actors)
                        text.Append(SpeakerName(actor)).Append("  ").AppendLine(Quote(actor,en));
                    text.Append(en ? "If already at S29, S30 or S31, check R86, R91 or R96 respectively." :
                        "若已談到 S29、S30 或 S31，分別查 R86、R91 或 R96。");
                }
            }
            else if(!nym && stage==2 && (Value("NYM_SHIELD")==1 || Value("NYM_SHIELD")==2))
            {
                text.Append(Changes("NYM_SHIELD",en)).Append(Field("NYM_SHIELD",en));
                if(IwdTimers.NymRoutes(index))
                    text.Append(en ? " · Nym takes the base shield at payment. Check his commission before looking for another shield." :
                        "　尼姆收款時會收走原盾，請先查附魔委託，再找原盾。");
                else text.Append("  ").Append(Unverified(en));
            }
            else if(stage==1 || stage==2)
                text.Append(en ? "Items alone cannot identify the price paid or prove collection." :
                    "單憑持有物品無法推斷當時支付的金額或證明已領取。");
            return text.ToString().TrimEnd()+(nym ? BagClues(en,material,product,"NYMDAGG") : BagClues(en,material,product));
        }

        string Quote(Actor actor,bool en)
        {
            uint gender=new CharacterIdentity(actor,null).Get(CharacterIdentityField.Gender);
            int cha=actor.Charisma;
            if(gender==1) return (en ? "Male  " : "男性　")+"S0/R0 → S9/R30  "+Price(10000,en);
            if(gender!=2 || !BaseAbility(cha).HasValue) return Result(null,en);
            return (en ? "Female · CHA " : "女性　魅力 ")+cha+
                (cha<16 ? "  S1/R7 → S10/R35  "+Price(9000,en) : "  S2/R14 → S11/R40  "+Price(5000,en));
        }

        string Price(uint cost,bool en)
        {
            return cost+(save.Gold>=cost ? (en ? " · enough" : "　足夠") :
                (en ? " · short " : "　還差 ")+(cost-save.Gold));
        }
    }
}

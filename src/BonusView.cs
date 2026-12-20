using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ThreeRealms
{
    public sealed class BonusView : UserControl
    {
        private static readonly string[] Names = { "力量", "敏捷", "體質", "智力", "智慧", "魅力", "幸運", "傷害" };
        private readonly Label message = new Label { AutoSize = true, Dock = DockStyle.Fill };
        private readonly NumericUpDown[] entries = new NumericUpDown[8];
        private readonly Label[] baseValues = new Label[8];
        private readonly Label[] sums = new Label[8];
        private Actor actor;
        private bool filling;
        public event EventHandler Changed;

        private readonly BagActorSelector members = new BagActorSelector("要設定加成的隊伍成員");

        public BonusView()
        {
            Dock=DockStyle.Fill; BackColor=Color.White;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(18,12,18,10);
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var pick=ReferenceUi.Table(3);
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,94));
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,225));
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            pick.Controls.Add(ReferenceUi.Caption("隊伍成員"),0,0); pick.Controls.Add(members.Control,1,0);
            body.Controls.Add(pick,0,0);
            message.AutoSize=false; message.TextAlign=ContentAlignment.MiddleLeft; message.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(message,0,1);

            var table=ReferenceUi.Table(4);
            foreach(int w in new[]{27,19,26,28})table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,w));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            string[] titles={"項目","基礎值","額外加值","合計預覽"};
            for(int c=0;c<titles.Length;c++)
            {
                var heading=ReferenceUi.Caption(titles[c]);
                heading.BackColor=ReferenceUi.Paper; heading.Font=new Font("Microsoft JhengHei UI",10,FontStyle.Bold);
                table.Controls.Add(heading,c,0);
            }
            for(int i=0;i<entries.Length;i++)
            {
                int row=i+1, index=i;
                table.RowStyles.Add(new RowStyle(SizeType.Absolute,35));
                var input=BagLayout.Number(Names[i]+"額外加值",0,ActorBonuses.Maximum((ActorBonus)i));
                input.Name="bonus"+((ActorBonus)i).ToString();
                entries[i]=input; baseValues[i]=ReferenceUi.Caption("—"); sums[i]=ReferenceUi.Caption("—");
                sums[i].Padding=new Padding(12,0,0,0);
                var label=ReferenceUi.Caption(Names[i]);
                string help=i==7 ? "由遊戲在武器傷害計算時套用固定加值。" :
                    i==6 ? "幸運影響攻擊骰與武器傷害骰等判定。" : "合計只預覽存檔基礎值與本頁加值。遊戲會另計裝備與法術。";
                label.AccessibleDescription=input.AccessibleDescription=help;
                table.Controls.Add(label,0,row); table.Controls.Add(baseValues[i],1,row);
                table.Controls.Add(input,2,row); table.Controls.Add(sums[i],3,row);
                input.ValueChanged+=delegate { Edit(index,(int)input.Value); };
                input.TextChanged+=delegate
                {
                    int value;
                    if(input.ContainsFocus && Int32.TryParse(input.Text,out value) && value>=0 &&
                        value<=ActorBonuses.Maximum((ActorBonus)index)) Edit(index,value);
                };
            }
            table.Dock=DockStyle.Top; table.Height=32+entries.Length*35;
            var scroll=new Panel {Dock=DockStyle.Fill,AutoScroll=true};
            scroll.Controls.Add(table); body.Controls.Add(scroll,0,2); Controls.Add(body);
            SetContext(null);
        }
        internal void BindActorSelector(ComboBox source) {members.Bind(source);}
        UiLanguage ui=new UiLanguage();
        string notice;
        bool changeFailed;
        void RenderNotice()
        {
            message.Text=(changeFailed ? ui.Text("無法設定加值。") : "")+ui.Message(notice);
        }
        internal void BindLanguage(UiLanguage language)
        {
            ui=language;
            ui.BindCaptions(this);
            ui.Observe(this,RenderNotice);
        }

        private int? Base(int field)
        {
            switch ((ActorBonus)field)
            {
                case ActorBonus.Strength: return actor.Strength;
                case ActorBonus.Dexterity: return actor.Dexterity;
                case ActorBonus.Constitution: return actor.Constitution;
                case ActorBonus.Intelligence: return actor.Intelligence;
                case ActorBonus.Wisdom: return actor.Wisdom;
                case ActorBonus.Charisma: return actor.Charisma;
                case ActorBonus.Luck: return unchecked((sbyte)actor.Creature[0x6D]);
                default: return null;
            }
        }

        private void Preview(int i, int value)
        {
            int? before = actor == null ? null : Base(i);
            baseValues[i].Text = before.HasValue ? before.Value.ToString() : "—";
            sums[i].Text = before.HasValue ? ((long)before.Value + value).ToString() : "—";
        }

        public void SetContext(Actor selected)
        {
            filling = true;
            try
            {
                actor = selected; members.Refresh();
                bool editable = false;
                int[] amounts = new int[entries.Length];
                changeFailed=false;
                notice = actor == null ? "請先開啟存檔。" :
                    "六項屬性的加值上限為 25。合計預覽為基礎值加本頁加值，遊戲另計裝備與法術效果。";
                if (actor != null)
                {
                    try
                    {
                        var effects = new ActorBonuses(actor.Creature);
                        for (int i = 0; i < amounts.Length; i++) amounts[i] = effects.Get((ActorBonus)i);
                        editable = true;
                    }
                    catch (InvalidDataException ex) { notice = ex.Message; }
                }
                RenderNotice();
                for (int i = 0; i < entries.Length; i++)
                {
                    int value = editable ? amounts[i] : 0;
                    entries[i].Minimum = Math.Min(value, 0);
                    entries[i].Maximum = Math.Max(value, ActorBonuses.Maximum((ActorBonus)i));
                    entries[i].Value = value;
                    entries[i].Enabled = editable;
                    Preview(i, value);
                }
            }
            finally { filling = false; }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && entries[7] != null) SetContext(actor);
        }

        private void Edit(int index, int value)
        {
            if (filling || actor == null || !entries[index].Enabled) return;
            try
            {
                byte[] result = new ActorBonuses(actor.Creature).Set((ActorBonus)index, value);
                if (Object.ReferenceEquals(actor.Creature, result)) return;
                actor.Creature = result;
                Preview(index, value);
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                SetContext(actor);
                notice=ex.Message;
                changeFailed=true;
                RenderNotice();
            }
        }
    }
}

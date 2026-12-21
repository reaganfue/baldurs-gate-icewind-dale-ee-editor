using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Browse the editorial catalog even while a slot is loading. The original viewers own live evidence.
    internal sealed class GameGuideView : UserControl
    {
        readonly UiLanguage ui;
        readonly Label questCount=Heading(),personCount=Heading(),hint=ReferenceUi.Caption("");
        readonly Label questLabel=ReferenceUi.Caption(""),personLabel=ReferenceUi.Caption("");
        readonly TextBox questSearch=new TextBox {Name="GuideQuestSearch",Dock=DockStyle.Fill},
            personSearch=new TextBox {Name="GuidePersonSearch",Dock=DockStyle.Fill};
        readonly ListBox quests=Choices("GuideQuests"),people=Choices("GuidePeople");
        readonly TextBox questSummary=Preview("GuideQuestSummary"),personSummary=Preview("GuidePersonSummary");
        readonly ComboBox steps=BagLayout.Choices("任務節點");
        readonly CheckBox linked=new CheckBox {Name="GuideLinked",Dock=DockStyle.Fill};
        readonly Button flow=ReferenceUi.Button("","GuideFlow",true),next=ReferenceUi.Button("","GuideNext"),
            profile=ReferenceUi.Button("","GuideProfile"),relations=ReferenceUi.Button("","GuideRelations",true);
        QuestFlow[] routes=new QuestFlow[0];
        NpcPortrait[] portraits=new NpcPortrait[0];
        readonly HashSet<string> connected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string gameId;
        bool loaded,hasCatalog,binding;
        internal event Action<QuestFlow,int,bool> OpenQuest;
        internal event Action<string,bool> OpenPerson;

        internal GameGuideView(UiLanguage language)
        {
            ui=language;
            Name="GameGuide";
            BackColor=Color.White;
            var body=ReferenceUi.Table(2);
            body.Padding=new Padding(8,8,8,0);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,29));
            steps.Name="GuideSteps";
            body.Controls.Add(Column(questCount,questLabel,questSearch,quests,steps,questSummary,flow,next),0,0);
            body.Controls.Add(Column(personCount,personLabel,personSearch,people,linked,personSummary,profile,relations),1,0);
            hint.Name="GuideHint";
            hint.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(hint,0,1);
            body.SetColumnSpan(hint,2);
            Controls.Add(body);

            quests.Format+=delegate(object sender,ListControlConvertEventArgs e) {e.Value=ui.Text(((QuestFlow)e.ListItem).Title);};
            people.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var p=(NpcPortrait)e.ListItem;
                e.Value=ui.Text(p.Title)+"    "+p.Script;
            };
            questSearch.TextChanged+=delegate {if(!binding) FilterQuests(false);};
            personSearch.TextChanged+=delegate {if(!binding) FilterPeople(true);};
            linked.CheckedChanged+=delegate {if(!binding) FilterPeople();};
            quests.SelectedIndexChanged+=delegate {if(!binding) ShowQuest(-1);};
            people.SelectedIndexChanged+=delegate {if(!binding) ShowPerson();};
            steps.SelectedIndexChanged+=delegate {if(!binding) ShowStep();};
            quests.DoubleClick+=delegate {flow.PerformClick();};
            people.DoubleClick+=delegate {profile.PerformClick();};
            flow.Click+=delegate {OpenQuest((QuestFlow)quests.SelectedItem,steps.SelectedIndex,false);};
            next.Click+=delegate {OpenQuest((QuestFlow)quests.SelectedItem,steps.SelectedIndex,true);};
            profile.Click+=delegate {OpenPerson(((NpcPortrait)people.SelectedItem).Script,false);};
            relations.Click+=delegate {OpenPerson(((NpcPortrait)people.SelectedItem).Script,true);};
            ui.Observe(this,Render);
        }

        static ListBox Choices(string name)
        {
            return new ListBox {Name=name,FormattingEnabled=true,Dock=DockStyle.Fill,IntegralHeight=false,
                HorizontalScrollbar=true,BorderStyle=BorderStyle.FixedSingle};
        }
        static Label Heading()
        {
            var label=ReferenceUi.Caption("");
            label.BackColor=ReferenceUi.Plum;
            label.ForeColor=ReferenceUi.Gold;
            label.Padding=new Padding(9,0,0,0);
            return label;
        }
        static TextBox Preview(string name)
        {
            return new TextBox {Name=name,ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,
                BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Ink,ScrollBars=ScrollBars.Vertical,Margin=new Padding(3,2,3,7)};
        }
        static Control Column(Label heading,Label label,TextBox search,ListBox list,Control options,
            TextBox preview,Button first,Button second)
        {
            var panel=ReferenceUi.Table();
            panel.Margin=new Padding(3,0,3,0);
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,68));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            var filter=ReferenceUi.Table(2);
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            label.AutoSize=true;
            filter.Controls.Add(label,0,0);
            filter.Controls.Add(search,1,0);
            var actions=ReferenceUi.Table(2);
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            actions.Controls.Add(first,0,0);
            actions.Controls.Add(second,1,0);
            panel.Controls.Add(heading,0,0);
            panel.Controls.Add(filter,0,1);
            panel.Controls.Add(list,0,2);
            panel.Controls.Add(options,0,3);
            panel.Controls.Add(preview,0,4);
            panel.Controls.Add(actions,0,5);
            return panel;
        }

        internal void SetContext(string id,bool hasSlot,bool resources)
        {
            loaded=hasSlot;
            hasCatalog=resources;
            if(gameId!=id)
            {
                gameId=id;
                routes=QuestFlow.For(id);
                portraits=NpcPortrait.For(id);
                connected.Clear();
                foreach(var pair in NpcRelation.For(id)) {connected.Add(pair.Left);connected.Add(pair.Right);}
                binding=true;
                try {questSearch.Clear();personSearch.Clear();linked.Checked=false;}
                finally {binding=false;}
                FilterQuests(false);
                FilterPeople();
            }
            UpdateActions();
        }
        string L(string zh,string en) {return ui.English ? en : zh;}
        void Render()
        {
            questLabel.Text=questSearch.AccessibleName=L("任務或變數","Quest or variable");
            personLabel.Text=personSearch.AccessibleName=L("人名或代號","Name or script ID");
            quests.AccessibleName=L("任務清單","Quests");
            people.AccessibleName=L("人物清單","Characters");
            steps.AccessibleName=L("任務節點","Quest step");
            questSummary.AccessibleName=L("任務摘要","Quest summary");
            personSummary.AccessibleName=L("人物簡介","Character summary");
            linked.Text=L("只看有關係紀錄的人物","Only characters with recorded relationships");
            flow.AccessibleName=flow.Text=L("任務流程圖…","Quest map…");
            next.AccessibleName=next.Text=L("下一步攻略…","Next steps…");
            profile.AccessibleName=profile.Text=L("人物履歷…","NPC profile…");
            relations.AccessibleName=relations.Text=L("NPC 關係圖…","NPC relationships…");
            FilterQuests(true);
            FilterPeople();
        }
        void Populate(ListBox list,object[] items,object preferred)
        {
            binding=true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                list.Items.AddRange(items);
                if(items.Length>0) list.SelectedItem=preferred!=null && list.Items.Contains(preferred) ? preferred : items[0];
            }
            finally {list.EndUpdate();binding=false;}
        }
        static bool Matches(QuestStep step,string text)
        {
            return UiLanguage.Matches(step.Key,text) || UiLanguage.Matches(step.Title,text);
        }
        void FilterQuests(bool preserveStep)
        {
            int at=steps.SelectedIndex;
            string text=StoryCatalog.Query(questSearch.Text);
            var matches=routes.Where(q=>text.Length==0 || UiLanguage.Matches(q.Title,text) ||
                q.Steps.Any(s=>Matches(s,text))).ToArray();
            Populate(quests,matches,quests.SelectedItem);
            questCount.Text=L("任務攻略與流程圖","Quest guides and maps")+"     "+matches.Length+" / "+routes.Length;
            ShowQuest(preserveStep ? at : -1);
        }
        void ShowQuest(int at)
        {
            var quest=quests.SelectedItem as QuestFlow;
            binding=true;
            try
            {
                steps.Items.Clear();
                if(quest!=null)
                {
                    for(int i=0;i<quest.Steps.Length;i++)
                        steps.Items.Add((i+1).ToString("00")+"   "+ui.Text(quest.Steps[i].Title));
                    string text=StoryCatalog.Query(questSearch.Text);
                    if(at<0) at=Array.FindIndex(quest.Steps,s=>String.Equals(s.Key,text,StringComparison.OrdinalIgnoreCase));
                    if(at<0) at=Array.FindIndex(quest.Steps,s=>Matches(s,text));
                    steps.SelectedIndex=Math.Max(0,at);
                }
            }
            finally {binding=false;}
            ShowStep();
        }
        void ShowStep()
        {
            var quest=quests.SelectedItem as QuestFlow;
            var step=steps.SelectedIndex<0 ? null : quest.Steps[steps.SelectedIndex];
            questSummary.Text=step==null ? L("找不到任務，請縮短搜尋字詞。","No quests found. Try a shorter search.") :
                ui.Text(quest.Summary)+"\r\n"+step.Key+"   "+ui.Text(step.Note);
            UpdateActions();
        }
        void FilterPeople(bool searching=false)
        {
            string text=StoryCatalog.Query(personSearch.Text);
            var matches=portraits.Where(p=>(!linked.Checked || connected.Contains(p.Script)) &&
                (text.Length==0 || UiLanguage.Matches(p.Title,text) || UiLanguage.Matches(p.Script,text) ||
                UiLanguage.Matches(p.EnglishAlias,text))).ToArray();
            // Only typing can supersede a manual choice such as BDTIAX among results for TIAX.
            var preferred=people.SelectedItem as NpcPortrait;
            if(searching)
                preferred=matches.FirstOrDefault(p=>String.Equals(p.Script,text,StringComparison.OrdinalIgnoreCase)) ?? preferred;
            if(text.Length==0 && (preferred==null || !matches.Contains(preferred)))
                preferred=matches.FirstOrDefault(p=>connected.Contains(p.Script));
            Populate(people,matches,preferred);
            personCount.Text=L("NPC 人物與關係","NPC profiles and relationships")+"     "+matches.Length+" / "+portraits.Length;
            ShowPerson();
        }
        void ShowPerson()
        {
            var person=people.SelectedItem as NpcPortrait;
            personSummary.Text=person==null ? L("找不到人物，請放寬篩選。","No characters found. Try a broader filter.") :
                (connected.Contains(person.Script) ? "" : L("尚無關係紀錄。","No relationships recorded.")+"\r\n")+ui.Text(person.Summary);
            UpdateActions();
        }
        void UpdateActions()
        {
            var person=people.SelectedItem as NpcPortrait;
            steps.Enabled=steps.Items.Count!=0;
            flow.Enabled=loaded && steps.SelectedIndex>=0;
            next.Enabled=flow.Enabled && hasCatalog;
            profile.Enabled=loaded && person!=null;
            relations.Enabled=profile.Enabled && connected.Contains(person.Script);
            hint.Text=!loaded ? L("可先瀏覽摘要。請選擇存檔以查看任務進度、人物履歷與關係圖。",
                "Browse summaries now. Select a save to view progress, profiles and relationships.") :
                !hasCatalog ? L("查看下一步攻略需要遊戲資料，請確認遊戲資料夾並等候圖鑑載入。",
                "Next steps require game data. Check the game folder and wait for the catalog to load.") :
                L("選擇任務節點或人物查看詳情。查閱攻略不會修改存檔。","Choose a quest step or character. Browsing the guide does not change your save.");
        }
    }
}

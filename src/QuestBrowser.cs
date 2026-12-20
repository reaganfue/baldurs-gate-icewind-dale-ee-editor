using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class QuestFlowDialog
    {
        readonly ComboBox mode=Picker("Mode"),subject=Picker("Subject"),branch=Picker("Branch"),stepBox=Picker("Step");
        readonly Button reset=ReferenceUi.Button("清除篩選","FlowReset");
        readonly string gameId;
        readonly Dictionary<QuestFlow,int> kinds=new Dictionary<QuestFlow,int>();
        readonly List<string> subjects=new List<string>();
        readonly List<int> branches=new List<int>();
        bool navigating;
        string T(string zh,string en) {return ui.English ? en : zh;}
        static ComboBox Picker(string name)
        {
            var field=BagLayout.Choices(name);
            field.Name="Flow"+name;
            field.DropDownWidth=340;
            field.MaxDropDownItems=16;
            return field;
        }
        static TableLayoutPanel Strip(params Control[] controls)
        {
            var bar=ReferenceUi.Table(controls.Length);
            for(int i=0;i<controls.Length;i++)
            {
                bar.ColumnStyles.Add(controls[i] is Button ? new ColumnStyle(SizeType.Absolute,112) :
                    new ColumnStyle(SizeType.Percent,1));
                bar.Controls.Add(controls[i],i,0);
            }
            return bar;
        }
        string Subject
        {
            get {return subject.SelectedIndex>0 && subject.SelectedIndex<subjects.Count ? subjects[subject.SelectedIndex] : null;}
        }
        string Person { get {return mode.SelectedIndex==3 || mode.SelectedIndex==4 ? Subject : null;} }
        bool Linked(QuestStep step,string actor)
        {
            List<string> scripts;
            return peopleByKey.TryGetValue(step.Key,out scripts) && scripts.Contains(actor,StringComparer.OrdinalIgnoreCase);
        }
        void SetupBrowser(Bookmark back,string variable)
        {
            foreach(var flow in flows) kinds.Add(flow,QuestDirectory.Category(gameId,flow));
            mode.SelectedIndexChanged+=delegate {
                if(binding) return;
                FillSubjects(null);
                origin=null; Filter(null);
            };
            subject.SelectedIndexChanged+=delegate {if(!binding){ origin=null; Filter(null); }};
            branch.SelectedIndexChanged+=delegate {
                if(!navigating && branch.SelectedIndex>=0) SelectStep(branches[branch.SelectedIndex]);
            };
            stepBox.SelectedIndexChanged+=delegate {
                if(!navigating && stepBox.SelectedIndex>=0) SelectStep(stepBox.SelectedIndex);
            };
            reset.Click+=delegate {
                binding=true;
                try
                {
                    origin=null; mode.SelectedIndex=book.SelectedIndex=scope.SelectedIndex=0;
                    level.SelectedIndex=trigger.SelectedIndex=gate.SelectedIndex=outcome.SelectedIndex=0;
                    query.Clear();
                    FillSubjects(null);
                }
                finally {binding=false;}
                Filter(null);
            };
            SetupFilters();
            FormatBrowser(back!=null ? back.Mode : variable==null ? 0 : 5,back==null ? variable : back.Subject);
        }
        void FormatBrowser(int selected,string value)
        {
            bool busy=binding;
            binding=true;
            try
            {
                FormatFilters();
                mode.Items.Clear();
                mode.Items.AddRange(ui.English ? new[]{"All quests","Main quests","Side quests","People","Companion quests","Variables"} :
                    new[]{"全部任務","主線","支線","人物","夥伴任務","變數"});
                if(gameId=="BG2EE") mode.Items.Add(T("跨代繼承","Cross-game imports"));
                mode.SelectedIndex=selected;
                mode.AccessibleName=T("查詢分類","Query type");
                branch.AccessibleName=T("分支","Branch");
                stepBox.AccessibleName=T("節點","Step");
                reset.Text=T("清除篩選","Reset filters");
                FillSubjects(value);
            }
            finally {binding=busy;}
        }
        void FillSubjects(string value)
        {
            bool busy=binding;
            binding=true;
            subject.BeginUpdate();
            try
            {
                subject.Items.Clear(); subjects.Clear(); subjects.Add(null);
                int type=mode.SelectedIndex;
                subject.Enabled=type>=3 && type<=5;
                subject.AccessibleName=type==5 ? T("變數代碼","Variable") : T("人物","Person");
                if(type==5)
                {
                    subject.Items.Add(T("全部變數","All variables"));
                    var keys=variables.Entries.Select(v=>v.Name).Concat(rules.Keys);
                    if(other!=null) keys=keys.Concat(other.Entries.Select(v=>v.Name));
                    if(!String.IsNullOrEmpty(value)) keys=keys.Concat(new[]{value});
                    foreach(string key in keys.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s=>s,StringComparer.OrdinalIgnoreCase))
                    { subjects.Add(key);subject.Items.Add(key); }
                }
                else if(type==3 || type==4)
                {
                    subject.Items.Add(type==3 ? T("全部人物","All people") : T("全部夥伴","All companions"));
                    var companions=new HashSet<string>(("IMOEN KHALID JAHEIRA MINSC DYNAHEIR EDWIN XZAR MONTARON DORN NEERA RASAAD "+
                        "AERIE ANOMEN CERND HAERDALIS JAN KELDORN KORGAN MAZZY NALIA VALYGAR VICONIA YOSHIMO HEXXAT SAREVOK WILSON "+
                        "BRANWEN SHARTEEL KAGAIN CORAN SAFANA KIVAN GARRICK AJANTIS TIAX QUAYLE ELDOTH SKIE FALDORN YESLICK ALORA "+
                        "GLINT CORWIN VOGHILN MKHIIN BAELOTH IMOEN2 BDTIAX").Split(' '),StringComparer.OrdinalIgnoreCase);
                    foreach(var p in NpcPortrait.For(gameId).OrderBy(p=>ui.Text(p.Title)))
                    {
                        if(type==4 && (ice || !companions.Contains(p.Script) ||
                            !flows.Any(f=>kinds[f]==4 && (book.SelectedIndex==0 || f.Book==QuestBook.Both ||
                                book.SelectedIndex==(f.Book==QuestBook.Main ? 1 : 2)) && f.Steps.Any(s=>Linked(s,p.Script))))) continue;
                        subjects.Add(p.Script);
                        subject.Items.Add(ui.Text(p.Title)+" · "+p.Script);
                    }
                }
                else subject.Items.Add(T("依名稱或代碼搜尋","Search by name or code"));
                subject.SelectedIndex=Math.Max(0,subjects.FindIndex(s=>String.Equals(s,value,StringComparison.OrdinalIgnoreCase)));
            }
            finally {subject.EndUpdate();binding=busy;}
        }
        bool MatchesSubject(QuestFlow flow,QuestStep step)
        {
            int kind=mode.SelectedIndex;
            if(kind==3) return Person!=null ? Linked(step,Person) : peopleByKey.ContainsKey(step.Key);
            if(kind==5) return Subject==null || String.Equals(Subject,step.Key,StringComparison.OrdinalIgnoreCase);
            return kind==0 || (kinds[flow]==kind && (Person==null || Linked(step,Person)));
        }
        void Navigation()
        {
            navigating=true;
            try
            {
                var flow=Current;
                stepBox.Items.Clear();branch.Items.Clear();branches.Clear();
                if(flow!=null)
                {
                    for(int i=0;i<flow.Steps.Length;i++)
                    {
                        var s=flow.Steps[i];
                        string name=(i+1).ToString("00")+"  "+ui.Text(s.Title);
                        stepBox.Items.Add(name);
                        // A linear continuation is reachable via Step, not a separate branch.
                        if(QuestProgress.IsBranch(flow,i))
                        {
                            branches.Add(i);
                            branch.Items.Add(T("分支 ","Branch ")+name);
                        }
                    }
                }
                branch.Enabled=branches.Count>1;stepBox.Enabled=flow!=null;
                Locate();
            }
            finally {navigating=false;}
        }
        void Locate()
        {
            bool busy=navigating;
            navigating=true;
            try
            {
                int i=at;
                while(i>=0 && !branches.Contains(i)) i=Current.Steps[i].Parent-1;
                branch.SelectedIndex=branches.IndexOf(i);
                stepBox.SelectedIndex=at;
            }
            finally {navigating=busy;}
        }
        string VariableKey
        {
            get
            {
                if(mode.SelectedIndex!=5) return null;
                var text=query.Text.Trim();
                if(Subject!=null && text.Length>0 && Subject.IndexOf(text,StringComparison.OrdinalIgnoreCase)<0) return null;
                return Subject ?? subjects.FirstOrDefault(s=>String.Equals(s,text,StringComparison.OrdinalIgnoreCase));
            }
        }
        void EmptySubject()
        {
            if(mode.SelectedIndex==4 && subjects.Count==1)
                summary.Text=T("本篇尚未收錄夥伴任務，請改查人物。","No companion quests catalogued. Try People.");
            if(Person!=null)
            {
                people.Enabled=true;
                people.Text=T("人物履歷","Profile");
            }
            string key=VariableKey;
            if(key==null) return;
            keyText.Text=key;
            open.Enabled=true;
            var row=NoSnapshot ? null : variables.Find(key);
            values.Text=NoSnapshot ? T("未能讀取存檔。","Save unavailable.") : T("已存  ","Saved  ")+(row==null || !row.Original.HasValue ? T("未記錄","Absent") :
                row.ReadOnlyReason!=null ? T("無法判讀","Unreadable") : row.Original.ToString());
            if(!flows.Any(f=>f.Steps.Any(s=>String.Equals(s.Key,key,StringComparison.OrdinalIgnoreCase))))
                summary.Text=T("無對應任務，可查閱已存值。","No linked quest. Saved value shown.");
        }
    }
}

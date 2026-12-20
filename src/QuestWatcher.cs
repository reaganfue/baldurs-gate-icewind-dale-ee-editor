using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class QuestFlowDialog
    {
        readonly Timer monitor=new Timer {Interval=3000};
        readonly Label sync=ReferenceUi.Caption("");
        readonly Button refresh=ReferenceUi.Button("立即更新","FlowRefresh");
        SaveSession baseline,observed;
        Func<bool> currentSource;
        bool reading,recheck,stale,verified;
        volatile bool closed;
        int ticks;
        DateTime updated,savedAt;
        QuestFlow pinned;
        internal SaveSession Snapshot {get {return observed;}}
        internal bool Stale { get {return stale;} }
        internal event Action SourceChanged;
        internal event Action VersionChanged;
        bool NoSnapshot {get {return baseline!=null && !verified && stale;}}
        GlobalVariables Draft {get {return Moved ? baseline.Game.Globals : variables;}}
        bool Moved {get {return observed!=baseline;}}
        bool Alive {get {return !closed && !IsDisposed && !cancelled && currentSource!=null && currentSource();}}

        Control MonitorBar()
        {
            sync.Name="FlowSync";sync.AutoEllipsis=true;
            refresh.Enabled=false;
            refresh.Click+=delegate {CheckSlot(true);};
            monitor.Tick+=delegate {if(!reading) CheckSlot(++ticks%8==0);};
            FormClosed+=delegate {closed=true;monitor.Stop();};
            Disposed+=delegate {closed=true;monitor.Dispose();};
            return Strip(sync,refresh);
        }
        internal void Watch(SaveSession session,Func<bool> current)
        {
            baseline=observed=session;
            currentSource=current;
            refresh.Enabled=true;
            if(Visible) StartMonitor();
            else Shown+=delegate {StartMonitor();};
        }
        void StartMonitor()
        {
            monitor.Start();
            CheckSlot(true);
        }
        void SyncCaption()
        {
            refresh.Text=T("立即更新","Refresh now");
            string state=reading ? T("更新中","Updating") : NoSnapshot ? T("未能讀取，僅顯示攻略","Unreadable. Guide only.") : stale ? T("資料已過期，請重試","Stale. Retry.") :
                verified ? T("已同步","Synced") : T("尚未核對","Unchecked");
            string saved=savedAt==default(DateTime) ? "—" : savedAt.ToString("yyyy-MM-dd HH:mm:ss");
            sync.Text=gameId+"   "+T("已存 ","Saved ")+saved+"   "+state+
                (updated==default(DateTime) ? "" : "  "+updated.ToString("HH:mm:ss"))+
                (Moved ? T("   編輯基準已變更","   Editor snapshot changed") : "");
            sync.AccessibleName=sync.Text;
            sync.ForeColor=stale ? System.Drawing.Color.Firebrick : ReferenceUi.Ink;
        }

        // One worker per open dialog. A manual refresh during a read supersedes that
        // result. The next pass must re-hash, even if size and write time match.
        async void CheckSlot(bool full)
        {
            if(!Alive) return;
            if(reading) { recheck=true; return; }
            reading=true;
            SyncCaption();
            var previous=observed;
            bool initial=!verified || stale;
            SaveSession next=null;
            DateTime stamp=default(DateTime);
            try
            {
                // Debounce a burst of notifications before opening any file.
                if(!initial) await Task.Delay(120).ConfigureAwait(false);
                if(closed) return;
                next=await Task.Run(delegate {
                    bool changed=full || initial ? previous.ContentChanged() : previous.ExternallyChanged();
                    if(!changed && !initial) return previous;
                    var candidate=changed ? new SaveSession(previous.Target) : previous;
                    if(changed) System.Threading.Thread.Sleep(120);
                    if(!candidate.ValidForGuide(baseline) || candidate.ContentChanged())
                        throw new InvalidDataException();
                    stamp=File.GetLastWriteTime(candidate.Target);
                    return candidate;
                }).ConfigureAwait(false);
            }
            catch(IOException) { next=null; }
            catch(UnauthorizedAccessException) { next=null; }
            catch(InvalidDataException) { next=null; }
            catch(NotSupportedException) { next=null; }
            catch(ArgumentException) { next=null; }
            // A modeless host may pump messages without a synchronization context.
            // Always marshal the entire publication, including lifecycle checks.
            try { BeginInvoke((Action)(()=>Publish(next,stamp))); }
            catch(InvalidOperationException) { if(!IsDisposed && IsHandleCreated) throw; }
        }
        void Publish(SaveSession next,DateTime stamp)
        {
            reading=false;
            if(!Alive) return;
            if(recheck)
            {
                recheck=false;
                CheckSlot(true);
                return;
            }
            bool wasStale=stale;
            stale=next==null;
            if(!stale)
            {
                verified=true;
                updated=DateTime.Now;
                if(stamp!=default(DateTime)) savedAt=stamp;
            }
            if(stale || next!=observed)
            {
                if(VersionChanged!=null) VersionChanged();
                if(!stale && SourceChanged!=null) SourceChanged();
            }
            if(!stale && next!=observed)
            {
                observed=next;
                variables=next.Game.Globals;
                FillSubjects(Subject);
                SetEvidence(next.Game,index);
            }
            else if(wasStale!=stale)
            {
                if(!verified || wasStale) SetEvidence(observed.Game,index);
                else
                {
                    chart.Translate(ui);
                    MarkChart();
                    RenderSelection();
                }
            }
            SyncCaption();
        }
    }
}

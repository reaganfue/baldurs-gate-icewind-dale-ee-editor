using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    // Capture the values seen in the preview. WorldEntry itself points at a mutable draft.
    internal sealed class ComparisonChange
    {
        internal readonly WorldEntry Entry;
        internal readonly int? Before, After;
        internal readonly bool Pending;
        readonly bool manual;
        internal readonly string Blocked, Group;
        internal readonly StoryRule Rule;
        internal string Name { get { return Entry.Name; } }

        internal ComparisonChange(WorldEntry entry,StoryRule rule,GlobalVariables target,int? chosenValue=null)
        {
            Entry = entry;
            Before = entry.Value;
            manual = chosenValue.HasValue;
            After = chosenValue ?? entry.OtherValue;
            Pending = entry.Changed;
            Rule = rule!=null && rule.GuideOnly ? null : rule;
            Group = Rule != null ? "劇情與人物" :
                Name.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase) ? "NPC 死亡紀錄" : "其他變數";
            Blocked = target.InsertError ?? (entry.Local == null ? null : entry.Local.ReadOnlyReason) ??
                GlobalVariables.NameError(Name);
            if (Blocked == null && manual)
            {
                if (rule == null || !String.Equals(rule.Key,Name,StringComparison.OrdinalIgnoreCase) ||
                    !rule.EditableChoices.Any(c=>c.Value==After)) Blocked = "請選擇已對照且可編輯的條件。";
                else if (entry.Local == null && !entry.Comparable) Blocked = "對照檔無法判讀，已停用新增。";
            }
            if (Blocked == null && !manual)
                Blocked = entry.Compared == null ? "對照沒有紀錄，保留目前值" : entry.Compared.ReadOnlyReason;
            if (Blocked == null && !After.HasValue) Blocked = "對照無數值，保留目前值";
        }

        internal string ActionText { get {
            if (Blocked != null) return "僅供查閱";
            if (Pending) return "取代草稿";
            return Before.HasValue ? "更新" : "新增";
        } }

        internal bool MatchesPreview(GlobalVariables current,GlobalVariables source)
        {
            var local = current.Find(Name);
            if (Blocked != null || manual != (source==null)) return false;
            if (!manual)
            {
                var other = source.Find(Name);
                if (other == null || other.ReadOnlyReason != null || other.Value != After) return false;
            }
            return local == null ? !Before.HasValue && !Pending : local.ReadOnlyReason == null &&
                local.Value == Before && local.Changed == Pending;
        }
    }

    internal sealed class ComparisonBatch
    {
        readonly ComparisonChange[] changes;
        readonly GlobalVariables variables;
        internal bool Inherited { get; private set; }
        internal bool ItemFlags { get; private set; }
        internal bool SourceConflict { get; private set; }
        internal string UndoText { get; private set; }

        internal ComparisonBatch(GlobalVariables target,IEnumerable<ComparisonChange> selection)
        {
            variables = target;
            changes = selection.ToArray();
        }

        internal string Apply(SaveSession target,SaveSession source)
        {
            if (target == null || source == null) return "請先選擇目前槽與對照槽。";
            return ApplyChecked(target,source,false);
        }

        internal string ApplyRelated(SaveSession target)
        {
            if (target == null) return "請先選擇目前槽。";
            return ApplyChecked(target,null,false);
        }

        internal string ApplyItemFlags(SaveSession target)
        {
            if (changes.Any(c=>(c.After!=0 && c.After!=1) ||
                (c.Name!="BD_HAVE_SOD" && !ImportItem.Rules.Any(item=>item.Variable==c.Name))))
                return "請只調整二代物品標記和龍矛前置。";
            var error=ApplyRelated(target);
            if (error==null)
            {
                ItemFlags=true;
                UndoText="復原標記";
            }
            return error;
        }

        internal string ApplyInheritance(SaveSession target,SaveSession source)
        {
            if (source==null || changes.Any(c=>!WorldEntry.LegacyNames.Contains(c.Name,StringComparer.OrdinalIgnoreCase)))
                return "請核對一代來源與原版繼承欄位。";
            return ApplyChecked(target,source,true);
        }

        string ApplyChecked(SaveSession target,SaveSession source,bool inheritance)
        {
            SourceConflict = false;
            if (target != null && (target.Game.Globals != variables ||
                source != null && String.Equals(target.Target,source.Target,StringComparison.OrdinalIgnoreCase)))
                return "目前槽或對照槽已切換，請關閉視窗並重新比較。";
            if (changes.Length == 0) return "請先選擇要調整的紀錄。";
            if (variables.InsertError != null) return variables.InsertError;
            // Validate the whole set before any write. Set accepts all signed integers on these rows.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var change in changes)
                if (!names.Add(change.Name) || !change.MatchesPreview(variables,source==null ? null : source.Game.Globals))
                    return "這筆資料與預覽不符，整批未套用。請重新核對 " + change.Name;
            string sourceConflict = inheritance ? "一代來源已變更或被占用，請重新選擇。已保留二代草稿。" :
                "對照槽已變更或被占用。請關閉視窗重新比較，草稿已保留。";
            const string targetConflict = "目前槽已變更或被占用。請重新核對進度，草稿已保留。";
            var held = new List<FileStream>();
            try
            {
                if (source!=null && !source.HoldForComparison(held))
                {
                    SourceConflict=true;
                    return sourceConflict;
                }
                if (target!=null && !target.HoldForComparison(held)) return targetConflict;
                if (source!=null && source.ExternallyChanged())
                {
                    SourceConflict=true;
                    return sourceConflict;
                }
                if (target!=null && target.ExternallyChanged()) return targetConflict;
                foreach (var change in changes) variables.Set(change.Name,change.After.Value);
                Inherited = inheritance;
                UndoText = inheritance ? "復原繼承" : source==null ? "復原調整" : "復原帶入";
                return null;
            }
            finally { foreach (var stream in held) stream.Dispose(); }
        }

        internal bool CanUndo(GlobalVariables current)
        {
            if (current != variables) return false;
            foreach (var change in changes)
            {
                var row = current.Find(change.Name);
                if (row == null || row.Value != change.After || row.ReadOnlyReason != null) return false;
            }
            return true;
        }

        internal bool Undo(GlobalVariables current)
        {
            if (!CanUndo(current)) return false;
            foreach (var change in changes)
            {
                if (change.Before.HasValue) current.Set(change.Name,change.Before.Value);
                else current.Remove(change.Name);
            }
            return true;
        }
    }
}

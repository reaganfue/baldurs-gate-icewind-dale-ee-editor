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
        internal readonly string Blocked, Group;
        internal readonly StoryRule Rule;
        internal string Name { get { return Entry.Name; } }

        internal ComparisonChange(WorldEntry entry,StoryRule rule,GlobalVariables target)
        {
            Entry = entry;
            Before = entry.Value;
            After = entry.OtherValue;
            Pending = entry.Changed;
            Rule = rule;
            Group = rule != null ? "劇情與人物" :
                Name.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase) ? "NPC 死亡紀錄" : "其他變數";
            Blocked = target.InsertError ?? (entry.Local == null ? null : entry.Local.ReadOnlyReason) ??
                (entry.Compared == null ? "對照沒有紀錄，保留目前值" : entry.Compared.ReadOnlyReason) ??
                GlobalVariables.NameError(Name);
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
            var other = source.Find(Name);
            return Blocked == null && other != null && other.ReadOnlyReason == null && other.Value == After &&
                (local == null ? !Before.HasValue && !Pending : local.ReadOnlyReason == null &&
                    local.Value == Before && local.Changed == Pending);
        }
    }

    internal sealed class ComparisonBatch
    {
        readonly ComparisonChange[] changes;
        readonly GlobalVariables variables;

        internal ComparisonBatch(GlobalVariables target,IEnumerable<ComparisonChange> selection)
        {
            variables = target;
            changes = selection.ToArray();
        }

        internal string Apply(SaveSession target,SaveSession source)
        {
            if (target == null || source == null || target.Game.Globals != variables ||
                String.Equals(target.Target,source.Target,StringComparison.OrdinalIgnoreCase))
                return "目前槽或對照槽已切換，請關閉視窗並重新比較。";
            if (changes.Length == 0) return "請先選擇要帶入的紀錄。";
            if (variables.InsertError != null) return variables.InsertError;
            // Validate the whole set before any write. Set accepts all signed integers on these rows.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var change in changes)
                if (!names.Add(change.Name) || !change.MatchesPreview(variables,source.Game.Globals))
                    return "這筆資料與預覽不符，整批未帶入。請重新核對 " + change.Name;
            const string sourceConflict = "對照槽已變更或被占用。請關閉視窗重新比較，草稿已保留。";
            const string targetConflict = "目前槽已變更或被占用。請關閉視窗核對進度，草稿已保留。";
            var held = new List<FileStream>();
            try
            {
                if (!source.HoldForComparison(held)) return sourceConflict;
                if (!target.HoldForComparison(held)) return targetConflict;
                if (source.ExternallyChanged()) return sourceConflict;
                if (target.ExternallyChanged()) return targetConflict;
                foreach (var change in changes) variables.Set(change.Name,change.After.Value);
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

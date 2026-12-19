using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // Only the current slot decides whether a branch is active. The comparison is display-only.
    internal sealed class ProgressReview
    {
        internal readonly WorldEntry[] Fields;
        internal readonly string Title, Category, Saved, Draft, State;
        internal readonly bool Changed, Unknown, Unreadable, Overlap, Resolved;
        internal readonly StoryCatalog.Branches Group;

        internal static bool Invalid(WorldEntry entry)
        {
            return entry.Local!=null && entry.Local.ReadOnlyReason!=null;
        }
        ProgressReview(WorldEntry entry,StoryRule rule)
        {
            Fields=new[]{entry};
            Title=String.IsNullOrWhiteSpace(entry.Name) ? "（缺少代碼）" :
                rule!=null || entry.Name.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase) ?
                entry.Caption : entry.Name;
            Saved=entry.OriginalText;
            Draft=entry.ValueText;
            Changed=entry.Changed;
            Unreadable=Invalid(entry);
            Unknown=!Unreadable && rule!=null && entry.Value.HasValue && !rule.Choices.Any(c=>c.Value==entry.Value);
            Category=Unreadable ? "無法判讀" : Changed ? "待儲存" : "未對照";
            State=Unreadable ? "僅供查閱" : Unknown ? "未對照" : !entry.Value.HasValue ? "待刪除" :
                !entry.Original.HasValue ? "新增" : "變更";
        }
        ProgressReview(StoryCatalog.Branches group,WorldEntry[] fields)
        {
            Group=group;
            Fields=fields;
            Title=group.Title;
            var valid=fields.Where(f=>!Invalid(f)).ToArray();
            int before=valid.Count(f=>f.Original==group.Value), now=valid.Count(f=>f.Value==group.Value);
            int unknown=fields.Length-valid.Length;
            bool partial=unknown>0;
            Saved=Count(before,partial,valid.Any(f=>f.Original.HasValue));
            Draft=Count(now,partial,valid.Any(f=>f.Value.HasValue));
            Overlap=now>1;
            // Even if every unreadable flag were active, one flag alone cannot overlap.
            Resolved=before>1 && now+unknown<2;
            Category=Overlap ? "分支重疊" : Resolved ? "已解除" : "分支";
            if (Overlap)
                State=before>1 ? (fields.Any(f=>f.Changed) ? "仍有重疊" : "原有重疊") :
                    before+unknown>1 ? "目前重疊" : "新增重疊";
            else State=Resolved ? "已解除" : now+unknown>1 ? "無法判定" : "未見重疊";
        }
        string Count(int count,bool partial,bool recorded)
        {
            if (!recorded) return partial ? "無法判定" : "未記錄";
            return (partial ? "至少 " : "")+count+" 項 = "+Group.Value;
        }
        internal static IEnumerable<ProgressReview> Inspect(IEnumerable<WorldEntry> rows,StoryRule[] rules)
        {
            var known=rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            var entries=new Dictionary<string,WorldEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                if (entries.ContainsKey(row.Name)) continue;
                entries.Add(row.Name,row);
                if (row.Local==null) continue;
                StoryRule rule;
                known.TryGetValue(row.Name,out rule);
                if (rule==null && !row.Changed && !Invalid(row)) continue;
                var item=new ProgressReview(row,rule);
                if (item.Changed || item.Unknown || item.Unreadable) yield return item;
            }
            foreach (var group in StoryCatalog.BranchGroups(rules))
                yield return new ProgressReview(group,group.Keys.Select(key=>entries[key]).ToArray());
        }
        internal bool Includes(string filter)
        {
            switch(filter)
            {
                case "待儲存": return Changed;
                case "分支重疊": return Overlap;
                case "已解除": return Resolved;
                case "未對照": return Unknown;
                case "無法判讀": return Unreadable;
                case "全部分支": return Group!=null;
                default: return Group==null || Overlap || Resolved;
            }
        }
    }
}

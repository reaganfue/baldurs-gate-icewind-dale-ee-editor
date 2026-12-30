using System;

namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        // Only parse strings assembled by the editor. Slot paths, TLK lines, user text and
        // raw variable names are passed separately by the views.
        internal string Caption(string value)
        {
            if (!English || String.IsNullOrEmpty(value)) return value;
            string exact = Text(value);
            if (exact != value) return exact;
            foreach (var suffix in new[] { "・死亡計數", "・墓園", "（推測）" })
                if (value.EndsWith(suffix, StringComparison.Ordinal))
                    return Caption(value.Substring(0, value.Length - suffix.Length)) + Text(suffix);
            int split = value.LastIndexOf('・');
            if (split > 0 && value.Substring(split + 1).StartsWith("BD", StringComparison.Ordinal))
                return Text(value.Substring(0, split)) + " · " + value.Substring(split + 1);
            return value;
        }

        internal string Sources(string value)
        {
            if (!English || String.IsNullOrEmpty(value)) return value;
            foreach (var prefix in new[] { "圖鑑 CRE 的死亡代號 ", "相關劇情的死亡代號 ", "人物專題的死亡代號 ", "存檔中的腳本代號 " })
                if (value.StartsWith(prefix, StringComparison.Ordinal))
                    return Text(prefix) + value.Substring(prefix.Length);
            return Text(value).Replace("、", ", ");
        }

        internal string Detail(string value)
        {
            if (!English || String.IsNullOrEmpty(value)) return value;
            const string source = "\r\n依據　", script = "腳本代號 ", item = "二代 BDSODIMP 檢查 BD_HAVE_SOD、這個標記與物品 ";
            int split = value.IndexOf(source, StringComparison.Ordinal);
            if (split >= 0) return Text(value.Substring(0, split)) + "\r\nSources: " + Sources(value.Substring(split + source.Length));
            if (value.StartsWith(script, StringComparison.Ordinal))
            {
                int end = value.IndexOf('。');
                if (end >= 0)
                    return Text(script) + value.Substring(script.Length, end - script.Length) + ". " +
                        (value.Contains("多個名稱共用代號。") ? Text("多個名稱共用代號。") : "") +
                        Text("計數無法判定擊殺者或現在是否存活，調成 0 也不會復活角色。") +
                        (value.EndsWith("二代重逢請看「跨代繼承」。", StringComparison.Ordinal) ? Text("二代重逢請看「跨代繼承」。") : "");
            }
            if (value.StartsWith(item, StringComparison.Ordinal))
                return Text(item) + value.Substring(item.Length).Replace("。標記無法證明已領取物品。", ". The flag cannot prove receipt.");
            return Text(value);
        }

        internal string ProgressCount(string value)
        {
            return English ? Text(value).Replace("至少 ", "At least ").Replace(" 項 = ", " entries = ") : value;
        }

        internal string ImportRoute(ImportItem item)
        {
            if (!English) return item.Route;
            return "BDSODIMP sets the item flag to 1 if BD_HAVE_SOD = 1, the flag is 0 and the party carries the item. " +
                item.Followup + " sets it to 2 when both flags are 1 and other conditions are met. " +
                (item.Followup == "EDWIN.BCS" ? "Edwin has a separate robe check. " : "") + "This does not prove receipt.";
        }

        internal string ImportStatus(string value)
        {
            if (!English || String.IsNullOrEmpty(value)) return value;
            if (value.StartsWith("已帶入 ", StringComparison.Ordinal))
                return value.Replace("已帶入 ", "Imported ").Replace(" 項至二代草稿。", " fields into the BG2 draft.");
            const string prefix = "這批尚未帶入。";
            int split = value.IndexOf(" · ", StringComparison.Ordinal);
            if (value.StartsWith(prefix, StringComparison.Ordinal) && split >= prefix.Length)
                return Text(prefix) + value.Substring(prefix.Length, split + 3 - prefix.Length) + Message(value.Substring(split + 3));
            return Message(value);
        }

        internal string PlanTitle(BranchPlan plan)
        {
            const string suffix = "　配置前置";
            string title = plan.Title.EndsWith(suffix, StringComparison.Ordinal) ?
                Text(plan.Title.Substring(0, plan.Title.Length - suffix.Length)) + Text(suffix) : Text(plan.Title);
            return title + (plan.Blocked == null ? "" : Text("　（僅查閱）"));
        }

        internal string PlanEvidence(BranchPlan plan)
        {
            if (!English || plan.Evidence == plan.Source) return plan.Evidence;
            string location = plan.Evidence.Substring(plan.Source.Length + 1);
            return plan.Source + "  " + (location.StartsWith("對話狀態 ", StringComparison.Ordinal) ?
                location.Replace("對話狀態 ", "Dialogue state ").Replace(" 的開場條件", " opening conditions") : Evidence(location));
        }

        internal string PlanMessage(string message)
        {
            if (!English || String.IsNullOrEmpty(message)) return message;
            int split = message.IndexOf(' ');
            if (split > 0)
            {
                string suffix = message.Substring(split);
                string translated = Text(suffix);
                if (translated != suffix) return message.Substring(0, split) + translated;
            }
            return Message(message);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Xml.Linq;

namespace ThreeRealms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EditorForm());
        }
    }

    internal sealed class Preferences
    {
        internal readonly Dictionary<string, string> Installs = new Dictionary<string, string>();
        internal readonly Dictionary<string, string> Folders = new Dictionary<string, string>();
        internal readonly Dictionary<string, string> Selected = new Dictionary<string, string>();
        internal readonly Dictionary<string, string> Languages = new Dictionary<string, string>();
        internal string LastGame = "BGEE";
        private readonly string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "使用設定.xml");
        internal Preferences()
        {
            if (!File.Exists(path)) return;
            try
            {
                XElement root = XElement.Load(path);
                LastGame = (string)root.Attribute("game") ?? LastGame;
                foreach (var item in root.Elements("profile"))
                {
                    string id = (string)item.Attribute("id");
                    if (id == null) continue;
                    Installs[id] = (string)item.Attribute("install") ?? "";
                    Folders[id] = (string)item.Attribute("folder") ?? "";
                    Selected[id] = (string)item.Attribute("slot") ?? "";
                    Languages[id] = (string)item.Attribute("language") ?? "";
                }
            }
            catch (IOException) { }
            catch (System.Xml.XmlException) { }
            catch (UnauthorizedAccessException) { }
        }
        internal void Save()
        {
            var doc = new XElement("settings", new XAttribute("game", LastGame));
            foreach (var game in GameProfile.All)
                doc.Add(new XElement("profile", new XAttribute("id", game.Id), new XAttribute("install", Get(Installs,game.Id)),
                    new XAttribute("folder", Get(Folders,game.Id)), new XAttribute("slot", Get(Selected,game.Id)),
                    new XAttribute("language",Get(Languages,game.Id))));
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { doc.Save(tmp); if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp,path); }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        internal static string Get(Dictionary<string,string> map,string id)
        {
            string value;
            return map.TryGetValue(id,out value) ? value : "";
        }
    }
}

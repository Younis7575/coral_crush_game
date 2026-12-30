using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace EndlessRunner.EditorTools
{
    /// <summary>Removes the INTERNET permission that Unity adds, because the game is offline. Delete this file when an online service is connected.</summary>
    public sealed class OfflineManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string library)
        {
            const string Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools"; string file = Path.Combine(library, "..", "launcher", "src", "main", "AndroidManifest.xml"); if (!File.Exists(file)) throw new FileNotFoundException("Launcher manifest not found", file);
            var d = new XmlDocument(); d.Load(file); var root = d.DocumentElement; root.SetAttribute("xmlns:tools", Tools); var e = d.CreateElement("uses-permission"); e.SetAttribute("name", Android, "android.permission.INTERNET"); e.SetAttribute("node", Tools, "remove"); root.AppendChild(e); d.Save(file);
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FlowReports
{
    const string Menu = "Cargo Factory/Analytics/";
    const string Template = "Assets/Editor/CargoFlow.html.txt";

    [MenuItem(Menu+"Open dashboard")]
    static void Open()
    {
        var page=File.ReadAllText(Template);
        var lines=Records().Where(s=>!string.IsNullOrWhiteSpace(s))
            .Select(s=>s.Replace("<","\\u003c").Replace(">","\\u003e"));
        var report=page.Replace("application/json\">[]</script>",
            "application/json\">["+string.Join(",",lines)+"]</script>");
        string path=Path.GetFullPath("Library/CargoFlow.html");
        File.WriteAllText(path,report);
        Application.OpenURL(new Uri(path).AbsoluteUri);
    }

    static System.Collections.Generic.IEnumerable<string> Records()
    {
        foreach(string name in new[]{"previous.jsonl","attempts.jsonl","pending.json"}){
            string path=Path.Combine(LevelFlow.Folder,name);
            if(!File.Exists(path))continue;
            foreach(string line in File.ReadLines(path)){
                LevelFlow.Attempt row;
                try {row=JsonUtility.FromJson<LevelFlow.Attempt>(line);}
                catch(ArgumentException){continue;}
                if(row!=null && !string.IsNullOrEmpty(row.id))yield return JsonUtility.ToJson(row);
            }
        }
    }

    [MenuItem(Menu+"Export playtest JSONL")]
    static void Export()
    {
        string path=EditorUtility.SaveFilePanel("Export playtest data","","CargoFlow-"+DateTime.Now.ToString("yyyyMMdd-HHmm"),"jsonl");
        if(!string.IsNullOrEmpty(path))File.WriteAllLines(path,Records());
    }

    [MenuItem(Menu+"Show playtest folder")]
    static void Show()
    {
        Directory.CreateDirectory(LevelFlow.Folder);
        EditorUtility.RevealInFinder(LevelFlow.Folder);
    }
}
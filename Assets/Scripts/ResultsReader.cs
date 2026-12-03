using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Reads saved experiment output from <Unity project>/results/.
// Works on any machine (Windows, Mac, Linux) because the path comes from
// Application.dataPath, and no WSL or Linux is needed.
public static class ResultsReader
{
    public static string Read(string fileName)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string folder = Path.Combine(Application.streamingAssetsPath, "results");

        // Try the exact name first, then forgiving variants so a hidden or
        // doubled ".txt" extension on Windows doesn't break the scene.
        string bare = fileName.EndsWith(".txt")
            ? fileName.Substring(0, fileName.Length - 4)
            : fileName;

        string[] candidates =
        {
            fileName,
            bare,
            bare + ".txt",
            bare + ".txt.txt"
        };

        foreach (string candidate in candidates)
        {
            string path = Path.Combine(folder, candidate);
            if (File.Exists(path))
                return File.ReadAllText(path).Replace("\r\n", "\n").Trim();
        }

        return "(missing file: " + Path.Combine(folder, fileName) + ")";
    }
}
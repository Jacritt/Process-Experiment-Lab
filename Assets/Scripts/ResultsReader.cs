using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

// Reads saved experiment output from <Unity project>/results/.
// Works on any machine (Windows, Mac, Linux) because the path comes from
// Application.dataPath, and no WSL or Linux is needed.
public static class ResultsReader
{
    public static string Read(string fileName)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string path = Path.Combine(projectRoot, "results", fileName);

        if (!File.Exists(path))
            return "(missing file: results/" + fileName + ")";

        return File.ReadAllText(path).Replace("\r\n", "\n").Trim();
    }
}
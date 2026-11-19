using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Text;
using UnityEngine.UI;
using TMPro;

// Shows saved cgroup results (CPU quotas + memory limits) as a readable summary.
public class Lab5CgroupController : MonoBehaviour
{
    public Button showButton;
    public TMP_Text resultsText;

    // File name inside <project>/results/ (change in the Inspector if needed).
    public string resultsFile = "cgroup_results.txt";

    private void Start()
    {
        showButton.onClick.AddListener(ShowResults);
        resultsText.text = "Click Show Results to see the CPU and memory limit experiments.";
    }

    private void ShowResults()
    {
        resultsText.text = Summarize(ResultsReader.Read(resultsFile));
    }

    // Each experiment in the file starts with "##### <label>".
    private static string Summarize(string output)
    {
        var sb = new StringBuilder();
        string[] blocks = output.Split(new[] { "##### " }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string block in blocks)
        {
            string[] lines = block.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string label = lines[0].Trim();
            string share = Find(lines, "Measured CPU share");
            string limit = Find(lines, "Configured cpu.max");
            string memMax = Find(lines, "Configured memory.max");
            string peak = Find(lines, "Peak RSS");
            string exit = Find(lines, "Exit status");

            sb.AppendLine($"<b>{label}</b>");

            if (share != null)
                sb.AppendLine($"  CPU share: {share}   (cpu.max = {limit})");

            if (memMax != null)
            {
                sb.AppendLine($"  memory.max: {memMax}");
                sb.AppendLine(peak != null
                    ? $"  Peak RSS: {peak} MB"
                    : $"  Reached: {LastAllocated(lines)}");
            }

            // Exit 137 = 128 + SIGKILL (9): the kernel OOM killer stopped it.
            bool killed = exit == "137";
            string color = killed ? "#ff6666" : "#66dd88";
            string note = killed ? "  KILLED by OOM killer (limit exceeded)" : "";
            sb.AppendLine($"  <color={color}>Exit status: {exit}{note}</color>");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string Find(string[] lines, string key)
    {
        foreach (string line in lines)
        {
            if (line.StartsWith(key, StringComparison.Ordinal))
            {
                int colon = line.IndexOf(':');
                if (colon >= 0) return line.Substring(colon + 1).Trim();
            }
        }
        return null;
    }

    private static string LastAllocated(string[] lines)
    {
        string last = "0 MB";
        foreach (string line in lines)
            if (line.StartsWith("Allocated ", StringComparison.Ordinal))
                last = line.Substring("Allocated ".Length);
        return last;
    }
}

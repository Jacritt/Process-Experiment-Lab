using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shows saved cgroup results (CPU quotas + memory limits).
// Main display: animated bars (CgroupBarVisualizer).
// The text slot is optional: it shows a hint / error line, or, if no bar
// visualizer is assigned, a plain-text summary of each experiment.
public class Lab5CgroupController : MonoBehaviour
{
    public Button showButton;

    [Header("Bar view")]
    public CgroupBarVisualizer bars;

    [Header("Optional text (hint line, or text-only fallback)")]
    public TMP_Text resultsText;

    // File name inside <project>/results/ (change in the Inspector if needed).
    public string resultsFile = "cgroup_results.txt";

    private void Start()
    {
        if (bars != null)
            bars.SetVisible(false);

        if (showButton != null)
            showButton.onClick.AddListener(ShowResults);

        SetText("Click Show Results to see how CPU and memory limits are enforced.");
    }

    private void ShowResults()
    {
        string raw = ResultsReader.Read(resultsFile);
        bool missing = raw.StartsWith("(missing file");

        if (bars != null)
        {
            if (missing)
            {
                bars.SetVisible(false);
                SetText(raw);
                return;
            }

            bars.SetVisible(true);
            bars.Draw(raw);
            SetText("White line = the limit. Bars fill to what was measured.");
            return;
        }

        // No bar visualizer assigned: fall back to the text summary.
        SetText(missing ? raw : Summarize(raw));
    }

    private void SetText(string message)
    {
        if (resultsText != null)
            resultsText.text = message;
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
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Draws the saved cgroup experiment results as bars:
//   CPU rows    - filled to the measured CPU share (0-100%), white line = quota
//   Memory rows - filled to the memory reached (MB),         white line = limit
// A memory run that was killed by the OOM killer (exit 137) turns red.
// Attach to an empty GameObject and fill in the slots in the Inspector.
public class CgroupBarVisualizer : MonoBehaviour
{
    [Header("Where the bars are drawn (empty RectTransforms)")]
    public RectTransform cpuArea;
    public RectTransform memoryArea;

    [Header("Optional: headings etc. that should appear only after Show Results")]
    public GameObject[] showWithResults;

    [Header("Look")]
    public float labelFontSize = 22f;
    public float fillSeconds = 1.2f;

    private static readonly Color TrackColor = new Color(0.10f, 0.12f, 0.18f, 0.9f);
    private static readonly Color OkColor = new Color(0.20f, 0.62f, 0.36f);
    private static readonly Color LimitedColor = new Color(0.22f, 0.50f, 0.80f);
    private static readonly Color KilledColor = new Color(0.85f, 0.22f, 0.22f);

    private class Run
    {
        public string label;
        public bool isCpu;
        public float value;        // CPU %, or MB reached
        public float limit = -1f;  // CPU % quota, or MB limit; -1 = no limit
        public bool killed;

        // Filled in when several trials of the same setup are averaged.
        public int trials = 1;
        public float min;
        public float max;
    }

    public void SetVisible(bool visible)
    {
        if (cpuArea != null) cpuArea.gameObject.SetActive(visible);
        if (memoryArea != null) memoryArea.gameObject.SetActive(visible);

        if (showWithResults != null)
            foreach (GameObject g in showWithResults)
                if (g != null) g.SetActive(visible);
    }

    // Pass the raw text of cgroup_results.txt.
    public void Draw(string raw)
    {
        StopAllCoroutines();

        var cpuRuns = new List<Run>();
        var memRuns = new List<Run>();
        float memScale = 200f;

        foreach (Run run in Parse(raw))
        {
            if (run.isCpu)
            {
                cpuRuns.Add(run);
            }
            else
            {
                memRuns.Add(run);
                memScale = Mathf.Max(memScale, run.value * 1.05f, run.limit * 1.05f);
            }
        }

        DrawGroup(cpuArea, cpuRuns, 100f);
        DrawGroup(memoryArea, memRuns, memScale);
    }

    private void DrawGroup(RectTransform area, List<Run> runs, float scale)
    {
        if (area == null) return;

        // Clear the previous drawing.
        var old = new List<GameObject>();
        foreach (Transform child in area) old.Add(child.gameObject);
        foreach (GameObject g in old) Destroy(g);

        for (int i = 0; i < runs.Count; i++)
            BuildRow(area, i, runs.Count, runs[i], scale);
    }

    private void BuildRow(RectTransform area, int index, int count, Run run, float scale)
    {
        // One row = a label line above a bar track. Rows split the area evenly.
        GameObject rowObj = new GameObject("Row " + run.label, typeof(RectTransform));
        rowObj.transform.SetParent(area, false);

        RectTransform row = rowObj.GetComponent<RectTransform>();
        row.anchorMin = new Vector2(0f, 1f - (index + 1f) / count);
        row.anchorMax = new Vector2(1f, 1f - index / (float)count);
        row.offsetMin = new Vector2(6f, 4f);
        row.offsetMax = new Vector2(-6f, -4f);

        // Label
        GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(row, false);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.52f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TMP_Text label = labelObj.GetComponent<TextMeshProUGUI>();
        label.text = LabelFor(run);
        label.fontSize = labelFontSize;
        label.alignment = TextAlignmentOptions.BottomLeft;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.enableWordWrapping = false;
        label.color = Color.white;

        // Track
        GameObject trackObj = new GameObject("Track", typeof(RectTransform), typeof(Image));
        trackObj.transform.SetParent(row, false);

        RectTransform track = trackObj.GetComponent<RectTransform>();
        track.anchorMin = new Vector2(0f, 0.04f);
        track.anchorMax = new Vector2(1f, 0.48f);
        track.offsetMin = Vector2.zero;
        track.offsetMax = Vector2.zero;
        trackObj.GetComponent<Image>().color = TrackColor;

        // Fill (its right edge is controlled by anchorMax.x, so it scales with the track)
        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(track, false);

        RectTransform fill = fillObj.GetComponent<RectTransform>();
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        Color startColor = run.limit >= 0f && run.isCpu ? LimitedColor : OkColor;
        Color endColor = run.killed ? KilledColor : startColor;
        Image fillImage = fillObj.GetComponent<Image>();
        fillImage.color = startColor;

        // Limit marker (white line, a little taller than the track)
        if (run.limit >= 0f)
        {
            float x = Mathf.Clamp01(run.limit / scale);

            GameObject markerObj = new GameObject("Limit", typeof(RectTransform), typeof(Image));
            markerObj.transform.SetParent(track, false);

            RectTransform marker = markerObj.GetComponent<RectTransform>();
            marker.anchorMin = new Vector2(x, 0f);
            marker.anchorMax = new Vector2(x, 1f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(4f, 12f);
            marker.anchoredPosition = Vector2.zero;
            markerObj.GetComponent<Image>().color = Color.white;
        }

        float target = Mathf.Clamp01(run.value / scale);
        StartCoroutine(Fill(fill, fillImage, target, index * 0.25f, startColor, endColor));
    }

    private IEnumerator Fill(RectTransform fill, Image image, float target,
                             float delay, Color from, Color to)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(fillSeconds, 0.01f);
            float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);   // ease out

            fill.anchorMax = new Vector2(target * eased, 1f);
            image.color = Color.Lerp(from, to, Mathf.Clamp01(t) * Mathf.Clamp01(t));
            yield return null;
        }

        fill.anchorMax = new Vector2(target, 1f);
        image.color = to;
    }

    private static string LabelFor(Run run)
    {
        string text = "<b>" + run.label + "</b>   ";

        if (run.isCpu)
        {
            string how = run.trials > 1
                ? "average of " + run.trials + " trials " +
                  run.min.ToString("0.0", CultureInfo.InvariantCulture) + "-" +
                  run.max.ToString("0.0", CultureInfo.InvariantCulture) + "%:  "
                : "measured ";
            text += how + run.value.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            text += run.limit >= 0f
                ? "   (limit " + run.limit.ToString("0", CultureInfo.InvariantCulture) + "%)"
                : "   (no limit)";
            return text;
        }

        if (run.killed)
        {
            text += "reached " + run.value.ToString("0", CultureInfo.InvariantCulture) + " MB   " +
                    "<color=#ff7777>KILLED by the OOM killer (exit 137)</color>";
        }
        else
        {
            text += "peak " + run.value.ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        text += run.limit >= 0f
            ? "   (limit " + run.limit.ToString("0", CultureInfo.InvariantCulture) + " MB)"
            : "   (no limit)";
        return text;
    }

    // Each experiment in the file starts with "##### <label>".
    private static List<Run> Parse(string raw)
    {
        var runs = new List<Run>();
        string[] blocks = raw.Split(new[] { "##### " }, System.StringSplitOptions.RemoveEmptyEntries);

        foreach (string block in blocks)
        {
            string[] lines = block.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) continue;

            var run = new Run { label = lines[0].Trim() };

            string share = Find(lines, "Measured CPU share");
            string cpuMax = Find(lines, "Configured cpu.max");
            string memMax = Find(lines, "Configured memory.max");
            string peak = Find(lines, "Peak RSS");
            string exit = Find(lines, "Exit status");

            if (share != null)
            {
                run.isCpu = true;
                run.value = ParseFloat(share.Replace("%", ""));

                // cpu.max looks like "20000 100000" (quota period) or "n/a" / "max"
                string[] quota = cpuMax == null ? new string[0] : cpuMax.Split(' ');
                if (quota.Length == 2)
                {
                    float period = ParseFloat(quota[1]);
                    if (period > 0f)
                        run.limit = ParseFloat(quota[0]) / period * 100f;
                }
            }
            else if (memMax != null)
            {
                run.isCpu = false;
                run.value = peak != null ? ParseFloat(peak) : LastAllocated(lines);

                // memory.max is bytes, or "max" when unlimited
                if (float.TryParse(memMax, NumberStyles.Float,
                                   CultureInfo.InvariantCulture, out float bytes))
                    run.limit = bytes / 1048576f;

                run.killed = exit == "137";
            }
            else
            {
                continue;
            }

            runs.Add(run);
        }

        return MergeTrials(runs);
    }

    // Labels like "CPU trial 3: quota 20%" are repeats of the same setup:
    // merge them into one run ("CPU: quota 20%") holding the average.
    private static List<Run> MergeTrials(List<Run> runs)
    {
        var merged = new List<Run>();
        var byKey = new Dictionary<string, Run>();
        var sums = new Dictionary<string, float>();

        foreach (Run run in runs)
        {
            Match m = Regex.Match(run.label, @"^(\w+) trial \d+:\s*(.+)$");
            if (!m.Success)
            {
                merged.Add(run);
                continue;
            }

            string key = m.Groups[1].Value + ": " + m.Groups[2].Value;

            if (!byKey.TryGetValue(key, out Run group))
            {
                group = new Run
                {
                    label = key,
                    isCpu = run.isCpu,
                    limit = run.limit,
                    killed = run.killed,
                    trials = 0,
                    min = run.value,
                    max = run.value
                };
                byKey[key] = group;
                sums[key] = 0f;
                merged.Add(group);
            }

            group.trials++;
            group.min = Mathf.Min(group.min, run.value);
            group.max = Mathf.Max(group.max, run.value);
            sums[key] += run.value;
            group.value = sums[key] / group.trials;
        }

        return merged;
    }

    private static string Find(string[] lines, string key)
    {
        foreach (string line in lines)
        {
            if (line.StartsWith(key, System.StringComparison.Ordinal))
            {
                int colon = line.IndexOf(':');
                if (colon >= 0) return line.Substring(colon + 1).Trim();
            }
        }
        return null;
    }

    private static float LastAllocated(string[] lines)
    {
        float last = 0f;
        foreach (string line in lines)
        {
            if (!line.StartsWith("Allocated ", System.StringComparison.Ordinal)) continue;
            string[] parts = line.Split(' ');
            if (parts.Length >= 2) last = ParseFloat(parts[1]);
        }
        return last;
    }

    private static float ParseFloat(string text)
    {
        return float.TryParse(text.Trim(), NumberStyles.Float,
                              CultureInfo.InvariantCulture, out float value) ? value : 0f;
    }
}
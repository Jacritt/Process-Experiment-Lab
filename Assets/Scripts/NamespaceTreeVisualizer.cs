using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Draws the saved "ps" output of each environment as an indented process tree
// (PID / PPID relationships), plus a big "N processes visible" counter.
// Attach to an empty GameObject and fill in the six slots in the Inspector.
public class NamespaceTreeVisualizer : MonoBehaviour
{
    [Header("Where each tree is drawn (empty RectTransforms inside each column)")]
    public RectTransform hostArea;
    public RectTransform isolatedArea;
    public RectTransform noProcArea;

    [Header("Big process counters")]
    public TMP_Text hostCount;
    public TMP_Text isolatedCount;
    public TMP_Text noProcCount;

    [Header("Look")]
    public float maxRowHeight = 28f;
    public float indent = 30f;

    private static readonly Color NodeColor = new Color(0.18f, 0.28f, 0.42f);
    private static readonly Color RootColor = new Color(0.16f, 0.45f, 0.30f);
    private static readonly Color ThisScriptColor = new Color(0.80f, 0.48f, 0.10f);
    private static readonly Color LineColor = new Color(1f, 1f, 1f, 0.9f);

    private class Node
    {
        public int pid;
        public int ppid;
        public string name;
        public List<Node> kids = new List<Node>();
    }

    public void SetVisible(bool visible)
    {
        foreach (RectTransform area in new[] { hostArea, isolatedArea, noProcArea })
            if (area != null) area.gameObject.SetActive(visible);

        foreach (TMP_Text count in new[] { hostCount, isolatedCount, noProcCount })
            if (count != null) count.gameObject.SetActive(visible);
    }

    // Pass the raw text of each results file.
    public void Draw(string host, string isolated, string noProc)
    {
        Canvas.ForceUpdateCanvases();
        DrawOne(hostArea, hostCount, host);
        DrawOne(isolatedArea, isolatedCount, isolated);
        DrawOne(noProcArea, noProcCount, noProc);
    }

    private void DrawOne(RectTransform area, TMP_Text count, string text)
    {
        if (area == null) return;

        // Clear the previous drawing.
        var old = new List<GameObject>();
        foreach (Transform child in area) old.Add(child.gameObject);
        foreach (GameObject g in old) Destroy(g);

        List<Node> roots = Parse(text, out int myPid, out int total);

        if (count != null)
        {
            string word = total == 1 ? "process" : "processes";
            count.text = "<size=150%><b>" + total + "</b></size>\n" + word + " visible";
        }

        if (total == 0)
        {
            float topInset = 0f;

            if (myPid >= 0)
            {
                // The script's own process exists in this namespace, but ps
                // can't list it without /proc: draw it as a faded "ghost" box.
                Color ghost = new Color(ThisScriptColor.r, ThisScriptColor.g, ThisScriptColor.b, 0.35f);
                float ghostWidth = Mathf.Min(Mathf.Max(area.rect.width - 12f, 60f), 280f);

                GameObject box = CreateNode(area, "this script  (" + myPid + ")",
                                            new Vector2(6f, 0f), new Vector2(ghostWidth, 30f),
                                            ghost, 18f);

                Outline outline = box.AddComponent<Outline>();
                outline.effectColor = ThisScriptColor;
                outline.effectDistance = new Vector2(2f, -2f);

                topInset = 50f;
            }

            CreateMessage(area,
                "PID " + (myPid >= 0 ? myPid.ToString() : "?") +
                " exists, but ps can't list it\n(no /proc mounted in this namespace)",
                topInset);
            return;
        }

        // Shrink rows so the whole tree fits in the area.
        float areaHeight = Mathf.Max(area.rect.height, 100f);
        float rowH = Mathf.Min(maxRowHeight, areaHeight / total);
        float boxH = Mathf.Max(rowH - 3f, 8f);
        float font = Mathf.Clamp(boxH * 0.7f, 8f, 20f);
        float areaWidth = area.rect.width;

        int row = 0;

        void Place(Node n, int depth, int parentRow)
        {
            int myRow = row++;
            float x = 6f + depth * indent;

            if (parentRow >= 0)
            {
                float vx = (x - indent) + 10f;
                float top = -(parentRow * rowH + boxH);
                float bottom = -(myRow * rowH + boxH * 0.5f);

                // vertical segment down from the parent, then a stub across to this node
                CreateLine(area, new Vector2(0.5f, 1f), new Vector2(vx, top),
                           new Vector2(3f, top - bottom));
                CreateLine(area, new Vector2(0f, 0.5f), new Vector2(vx, bottom),
                           new Vector2(x - vx, 3f));
            }

            Color color = NodeColor;
            if (n.pid == myPid) color = ThisScriptColor;
            else if (parentRow < 0) color = RootColor;

            // Box only as wide as its label, so the shape reads as a tree of
            // nodes and not as table rows.
            string label = n.name + "  (" + n.pid + ")";
            float maxWidth = Mathf.Max(areaWidth - x - 4f, 60f);
            float width = Mathf.Min(maxWidth, label.Length * font * 0.55f + 24f);
            CreateNode(area, label,
                       new Vector2(x, -(myRow * rowH)), new Vector2(width, boxH),
                       color, font);

            foreach (Node kid in n.kids)
                Place(kid, depth + 1, myRow);
        }

        foreach (Node root in roots)
            Place(root, 0, -1);
    }

    // Reads rows like "  133     1 chronyd-starter" and the "My PID:" header line.
    private static List<Node> Parse(string text, out int myPid, out int total)
    {
        myPid = -1;
        var all = new List<Node>();

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();

            Match m = Regex.Match(line, @"^My PID:\s*(\d+)");
            if (m.Success)
            {
                myPid = int.Parse(m.Groups[1].Value);
                continue;
            }

            string[] parts = line.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3 &&
                int.TryParse(parts[0], out int pid) &&
                int.TryParse(parts[1], out int ppid))
            {
                all.Add(new Node
                {
                    pid = pid,
                    ppid = ppid,
                    name = string.Join(" ", parts, 2, parts.Length - 2)
                });
            }
        }

        total = all.Count;

        var byPid = new Dictionary<int, Node>();
        foreach (Node n in all) byPid[n.pid] = n;

        var roots = new List<Node>();
        foreach (Node n in all)
        {
            if (n.ppid != n.pid && byPid.TryGetValue(n.ppid, out Node parent))
                parent.kids.Add(n);
            else
                roots.Add(n);   // parent is outside this view (e.g. PPID 0)
        }

        return roots;
    }

    private static GameObject CreateNode(RectTransform parent, string label,
                                   Vector2 position, Vector2 size,
                                   Color color, float fontSize)
    {
        GameObject box = new GameObject(label, typeof(RectTransform), typeof(Image));
        box.transform.SetParent(parent, false);

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        box.GetComponent<Image>().color = color;

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(box.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(6f, 0f);
        textRect.offsetMax = new Vector2(-4f, 0f);

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.enableWordWrapping = false;
        text.color = Color.white;

        return box;
    }

    private static void CreateLine(RectTransform parent, Vector2 pivot,
                                   Vector2 position, Vector2 size)
    {
        GameObject line = new GameObject("Line", typeof(RectTransform), typeof(Image));
        line.transform.SetParent(parent, false);

        RectTransform rect = line.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        line.GetComponent<Image>().color = LineColor;

        line.transform.SetAsFirstSibling();   // keep connectors behind the boxes
    }

    private static void CreateMessage(RectTransform parent, string message, float topInset)
    {
        GameObject obj = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(10f, 10f);
        rect.offsetMax = new Vector2(-10f, -10f - topInset);

        TMP_Text text = obj.GetComponent<TextMeshProUGUI>();
        text.text = message;
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
    }
}
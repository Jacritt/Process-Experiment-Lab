using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Draws an "About this lab" card on top of the scene: what the lab is for and
// what the results show. Everything is created in code, so the only scene setup
// is an empty GameObject with this script on it.
//
//  - Pick a Preset (Namespaces or Cgroups) for ready-made wording, or choose
//    Custom and write your own in the text boxes.
//  - The card opens when the scene starts (Show On Start) and has a "Got it"
//    button. An "About this lab" button in the top-right corner reopens it.
public class LabInfoPanel : MonoBehaviour
{
    public enum Preset { Custom, Namespaces, Cgroups }

    public Preset preset = Preset.Namespaces;

    [Header("Text (used when Preset = Custom)")]
    public string title = "About this lab";
    [TextArea(3, 10)] public string purpose = "";
    [TextArea(4, 14)] public string results = "";
    [TextArea(2, 6)] public string takeaway = "";

    [Header("Behaviour")]
    public bool showOnStart = true;
    public string openButtonLabel = "About this lab";
    public Button openButton;            // optional: use your own button instead
    public float bodyFontSize = 30f;     // the text shrinks to fit if needed

    private GameObject overlay;

    // ---- Preset wording (edit freely; numbers come from the latest run) ----

    private const string NamespacesTitle = "Lab: Process isolation with namespaces";

    private const string NamespacesPurpose =
            "A namespace gives a process its own private view of part of the system. This lab uses two: " +
        "a PID namespace, which has its own process list where the first process becomes PID 1, and a " +
        "UTS namespace, which has its own hostname. They are created by hand with unshare, the same " +
        "Linux feature that containers use for isolation. The command ps is run on the host and inside " +
        "new namespaces to show how the view changes, and what else is needed for it to work: a " +
        "matching /proc.";

    private const string NamespacesResults =
        "• <b>Host:</b> 29 processes in a tree rooted at systemd (PID 1). " +
        "Every process has a PID that is unique machine-wide.\n" +
        "• <b>Isolate</b> (unshare --pid --uts --mount-proc): only 2 processes. bash is PID 1 " +
        "and ps is its child. The hostname is lab-container, and the namespace IDs differ from the host's.\n" +
        "• <b>No fresh /proc</b> (same, without --mount-proc): ps fails with \"lookup self\". " +
        "The namespace exists, but /proc is still the host's, so it doesn't match.";

    private const string NamespacesTakeaway =
        "Isolation needs both a new namespace and a fresh /proc. Namespaces only change what a " +
        "process can see, not how much it can use. That is the job of cgroups, the next lab.";

    private const string CgroupsTitle = "Lab: Limiting resources with cgroups";

    private const string CgroupsPurpose =
        "Namespaces control what a process can see. Cgroups (control groups) control how much CPU " +
        "and memory it can use. Each test runs inside its own cgroup, created with systemd-run. " +
        "Docker's --cpus and --memory flags rely on the same kernel feature.";

    private const string CgroupsResults =
        "• <b>CPU:</b> the quotas hold. Each setup ran 5 times. A 20% quota gave an average of " +
        "20.0% (range 19.8-20.1%) and a 50% quota gave 50.2%. With no limit, a process used about 99.9%.\n" +
        "• <b>Memory:</b> with no limit, allocating 200 MB works (peak 210 MB). With a 100 MB limit, " +
        "the same program is killed by the kernel's OOM killer after reaching 90 MB (exit status 137, " +
        "which means SIGKILL). Python's own ~10 MB counts toward the limit.";

    private const string CgroupsTakeaway =
        "A CPU limit slows a process down. A memory limit stops it. Together with namespaces, " +
        "these are the building blocks of a container.";

    private void Start()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("LabInfoPanel: no Canvas found in the scene.");
            return;
        }

        // The "open" button goes in first so the card (added later) covers it.
        if (openButton == null)
        {
            openButton = CreateButton(canvas.transform, openButtonLabel,
                                      new Vector2(1f, 1f), new Vector2(-20f, -20f),
                                      new Vector2(230f, 50f));
        }
        openButton.onClick.AddListener(() => overlay.SetActive(true));

        BuildCard(canvas.transform);
        overlay.SetActive(showOnStart);
    }

    private void BuildCard(Transform canvas)
    {
        string cardTitle = title, cardPurpose = purpose, cardResults = results, cardTakeaway = takeaway;

        if (preset == Preset.Namespaces)
        {
            cardTitle = NamespacesTitle;
            cardPurpose = NamespacesPurpose;
            cardResults = NamespacesResults;
            cardTakeaway = NamespacesTakeaway;
        }
        else if (preset == Preset.Cgroups)
        {
            cardTitle = CgroupsTitle;
            cardPurpose = CgroupsPurpose;
            cardResults = CgroupsResults;
            cardTakeaway = CgroupsTakeaway;
        }

        // Dim background that covers the whole screen.
        overlay = new GameObject("Lab Info Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas, false);
        Stretch(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        overlay.transform.SetAsLastSibling();

        // The card itself.
        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlay.transform, false);
        Stretch(card.GetComponent<RectTransform>(), new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f));
        card.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.27f, 0.98f);

        // Title
        TMP_Text titleText = CreateText(card.transform, "Title", cardTitle, 44f,
                                        TextAlignmentOptions.Center, true);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -20f);
        titleRect.sizeDelta = new Vector2(-60f, 70f);
        titleText.fontStyle = FontStyles.Bold;

        // Body: purpose, results and takeaway as three short sections.
        string body = "<b>What this lab is about</b>\n" + cardPurpose +
                      "\n\n<b>What the results show</b>\n" + cardResults;

        if (!string.IsNullOrWhiteSpace(cardTakeaway))
            body += "\n\n<b>Takeaway</b>\n" + cardTakeaway;

        TMP_Text bodyText = CreateText(card.transform, "Body", body, bodyFontSize,
                                       TextAlignmentOptions.TopLeft, true);
        RectTransform bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(40f, 110f);
        bodyRect.offsetMax = new Vector2(-40f, -105f);

        // Shrink the text if it doesn't fit, instead of overflowing the card.
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMax = bodyFontSize;
        bodyText.fontSizeMin = 14f;

        // Close button
        Button close = CreateButton(card.transform, "Got it",
                                    new Vector2(0.5f, 0f), new Vector2(0f, 25f),
                                    new Vector2(240f, 60f));
        close.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        close.onClick.AddListener(() => overlay.SetActive(false));
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content,
                                       float fontSize, TextAlignmentOptions alignment,
                                       bool wrap)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        TMP_Text text = obj.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.enableWordWrapping = wrap;
        text.color = Color.white;
        return text;
    }

    // anchor = corner/edge the button hangs from; position is measured from it.
    private static Button CreateButton(Transform parent, string label,
                                       Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject("Button " + label, typeof(RectTransform),
                                        typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = obj.GetComponent<Image>();
        image.color = new Color(0.22f, 0.50f, 0.80f);

        TMP_Text text = CreateText(obj.transform, "Label", label, 26f,
                                   TextAlignmentOptions.Center, false);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one);

        return obj.GetComponent<Button>();
    }
}
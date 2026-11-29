using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shows saved namespace results for three environments:
//   host  |  isolated (own PID + UTS namespace)  |  isolated, no /proc mounted
// Nothing is visible until Show Results is clicked.
//
// The process-tree view (Trees) is the main display. The three text slots and
// the Toggle Button are OPTIONAL: leave them empty for a trees-only scene.
public class Lab4NamespaceController : MonoBehaviour
{
    public Button showButton;
    public TMP_Text statusText;             // optional hint line

    [Header("Process-tree view")]
    public NamespaceTreeVisualizer trees;

    [Header("Optional: raw text view (leave empty for trees only)")]
    public TMP_Text hostText;
    public TMP_Text isolatedText;
    public TMP_Text noProcText;
    public Button toggleButton;             // "Switch View" between tree and text
    public float fontSize = 22;

    [Header("Result files inside <project>/results/")]
    public string hostFile = "ns_host.txt";
    public string isolatedFile = "ns_isolated.txt";
    public string noProcFile = "ns_no_mountproc.txt";

    private ScrollRect[] scrollViews = new ScrollRect[0];
    private bool resultsShown;
    private bool showingTrees = true;

    private void Start()
    {
        // Set up whichever text columns exist; skip the ones left empty.
        TMP_Text[] texts = { hostText, isolatedText, noProcText };
        scrollViews = new ScrollRect[texts.Length];

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;

            // Fixed size: each column scrolls, so the text must not shrink.
            texts[i].enableAutoSizing = false;
            texts[i].fontSize = fontSize;
            texts[i].text = "";

            // Remember the column's scroll view, then hide it until the click.
            scrollViews[i] = texts[i].GetComponentInParent<ScrollRect>();
            if (scrollViews[i] != null)
                scrollViews[i].gameObject.SetActive(false);
        }

        if (trees != null)
            trees.SetVisible(false);

        if (toggleButton != null)
        {
            toggleButton.onClick.AddListener(ToggleView);
            toggleButton.gameObject.SetActive(false);
        }

        if (showButton != null)
            showButton.onClick.AddListener(ShowResults);

        SetStatus("Click Show Results to compare the host with isolated namespaces.");
    }

    private void ShowResults()
    {
        string host = ResultsReader.Read(hostFile);
        string isolated = ResultsReader.Read(isolatedFile);
        string noProc = ResultsReader.Read(noProcFile);

        if (hostText != null) hostText.text = "<b>HOST</b>\n" + host;
        if (isolatedText != null) isolatedText.text = "<b>ISOLATED</b>\n" + isolated;
        if (noProcText != null) noProcText.text = "<b>NO /proc</b>\n" + noProc;

        SetStatus("Compare the PID, process count and namespace IDs in each column.");

        resultsShown = true;
        if (toggleButton != null)
            toggleButton.gameObject.SetActive(trees != null && HasTextColumns());

        ApplyView();

        // The trees need their areas to be active before they are drawn.
        if (trees != null)
            trees.Draw(host, isolated, noProc);
    }

    private void ToggleView()
    {
        if (!resultsShown || trees == null) return;
        showingTrees = !showingTrees;
        ApplyView();
    }

    // Show either the trees or the scrolling text, never both.
    private void ApplyView()
    {
        bool useTrees = trees != null && showingTrees;

        foreach (ScrollRect scroll in scrollViews)
            if (scroll != null)
                scroll.gameObject.SetActive(!useTrees);

        if (trees != null)
            trees.SetVisible(useTrees);

        if (!useTrees && HasTextColumns())
        {
            StopAllCoroutines();
            StartCoroutine(ScrollToTop());
        }
    }

    private bool HasTextColumns()
    {
        return hostText != null || isolatedText != null || noProcText != null;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }

    // Layout updates a frame after the text changes, so wait one frame,
    // then put every column's scroll view back at the top.
    private IEnumerator ScrollToTop()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        foreach (ScrollRect scroll in scrollViews)
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
    }
}


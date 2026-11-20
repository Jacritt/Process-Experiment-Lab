using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shows saved namespace results side by side:
//   host  |  isolated (own PID + UTS namespace)  |  isolated, no /proc mounted
// Each column's scroll view stays hidden until Show Results is clicked.
public class Lab4NamespaceController : MonoBehaviour
{
    public Button showButton;
    public TMP_Text hostText;
    public TMP_Text isolatedText;
    public TMP_Text noProcText;
    public TMP_Text statusText;

    public float fontSize = 22;

    // File names inside <project>/results/ (change in the Inspector if needed).
    public string hostFile = "ns_host.txt";
    public string isolatedFile = "ns_isolated.txt";
    public string noProcFile = "ns_no_mountproc.txt";

    private ScrollRect[] scrollViews;

    private void Start()
    {
        TMP_Text[] texts = { hostText, isolatedText, noProcText };
        scrollViews = new ScrollRect[texts.Length];

        for (int i = 0; i < texts.Length; i++)
        {
            // Fixed size: each column scrolls, so the text must not shrink.
            texts[i].enableAutoSizing = false;
            texts[i].fontSize = fontSize;
            texts[i].text = "";

            // Remember the column's scroll view, then hide it until the click.
            scrollViews[i] = texts[i].GetComponentInParent<ScrollRect>();
            if (scrollViews[i] != null)
                scrollViews[i].gameObject.SetActive(false);
        }

        showButton.onClick.AddListener(ShowResults);
        statusText.text = "Click Show Results to compare the host with isolated namespaces.";
    }

    private void ShowResults()
    {
        // Reveal the scroll views first, then fill them in.
        foreach (ScrollRect scroll in scrollViews)
            if (scroll != null)
                scroll.gameObject.SetActive(true);

        hostText.text = "<b>HOST</b>\n" + ResultsReader.Read(hostFile);
        isolatedText.text = "<b>ISOLATED</b>\n" + ResultsReader.Read(isolatedFile);
        noProcText.text = "<b>NO /proc</b>\n" + ResultsReader.Read(noProcFile);
        statusText.text = "Compare the PID, process count and namespace IDs in each column.";

        StopAllCoroutines();
        StartCoroutine(ScrollToTop());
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

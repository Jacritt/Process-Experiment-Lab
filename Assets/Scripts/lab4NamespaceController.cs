using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shows saved namespace results side by side:
//   host  |  isolated (own PID + UTS namespace)  |  isolated, no /proc mounted
public class Lab4NamespaceController : MonoBehaviour
{
    public Button showButton;
    public TMP_Text hostText;
    public TMP_Text isolatedText;
    public TMP_Text noProcText;
    public TMP_Text statusText;

    // File names inside <project>/results/ (change in the Inspector if needed).
    public string hostFile = "ns_host.txt";
    public string isolatedFile = "ns_isolated.txt";
    public string noProcFile = "ns_no_mountproc.txt";

    private void Start()
    {
        foreach (TMP_Text t in new[] { hostText, isolatedText, noProcText })
        {
            t.enableAutoSizing = true;   // long process lists shrink to fit
            t.fontSizeMin = 10;
            t.fontSizeMax = 20;
            t.text = "";
        }

        showButton.onClick.AddListener(ShowResults);
        statusText.text = "Click Show Results to compare the host with isolated namespaces.";
    }

    private void ShowResults()
    {
        hostText.text = "<b>HOST</b>\n" + ResultsReader.Read(hostFile);
        isolatedText.text = "<b>ISOLATED</b>\n" + ResultsReader.Read(isolatedFile);
        noProcText.text = "<b>NO /proc</b>\n" + ResultsReader.Read(noProcFile);
        statusText.text = "Compare the PID, process count and namespace IDs in each column.";
    }
}

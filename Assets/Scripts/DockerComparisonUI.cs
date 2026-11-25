using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DockerComparisonUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button runNormalButton;
    public Button runUnshareButton;
    public Button runDockerButton;

    [Header("Panels")]
    public Text normalOutput;
    public Text unshareOutput;
    public Text dockerOutput;
    public Text statusText;

    [Header("Comparison Table (optional)")]
    public Text hostnameRow;
    public Text pidRow;
    public Text processCountRow;
    public Text setupTimeRow;

    DockerExperimentRunner runner;
    ExperimentResult lastNormal, lastUnshare, lastDocker;

    void Start()
    {
        runner = GetComponent<DockerExperimentRunner>();
        runNormalButton.onClick.AddListener(() => StartCoroutine(RunOne("normal",
            p => lastNormal = p, normalOutput)));
        runUnshareButton.onClick.AddListener(() => StartCoroutine(RunOne("unshare",
            p => lastUnshare = p, unshareOutput)));
        runDockerButton.onClick.AddListener(() => StartCoroutine(RunOne("docker",
            p => lastDocker = p, dockerOutput)));
        statusText.text = "Ready. Start the bridge on the VM first";
    }

    IEnumerator RunOne(string name, System.Action<ExperimentResult> store, Text panel)
    {
        SetBusy(true, $"Running {name}...");
        panel.text = "Running...";
        yield return runner.Run(name,
            p => { store(p); panel.text = Format(p); SetBusy(false, $"{name} finished ({p.seconds}s)"); RefreshComparison(); },
            e => { panel.text = "ERROR\n" + e; SetBusy(false, $"{name} failed.");
                });
    }

    string Format(ExperimentResult r)
    {
        return $"$ {r.command}\n\n" +
            $"exit={r.exit_code} time={r.seconds}s\n\n" +
            r.stdout + (string.IsNullOrEmpty(r.stderr) ? "" : "\n[stderr]\n" +
            r.stderr);
    }

    void SetBusy(bool busy, string msg) 
    {
        runNormalButton.interactable = !busy;
        runUnshareButton.interactable = !busy;
        runDockerButton.interactable = !busy;
        statusText.text = msg;
    }

    // comparison table
    void RefreshComparison()
    {
        if (lastNormal == null && lastUnshare == null && lastDocker == null) return;

        hostnameRow.text = $"Hostname       | {Host(lastNormal)} | {Host(lastUnshare)} | {Host(lastDocker)}";
        pidRow.text = $"PID            | {Pid(lastNormal)}  | {Pid(lastUnshare)}  | {Pid(lastDocker)}";
        processCountRow.text = $"Processes      | {Count(lastNormal)} | {Count(lastUnshare)} | {Count(lastDocker)}";
        setupTimeRow.text = $"Run time (s)   | {Secs(lastNormal)} | {Secs(lastUnshare)} | {Secs(lastDocker)}";
    }

    static string Host(ExperimentResult r) => r == null ? "-" : Extract(r.stdout, "Hostname: ");
    static string Pid(ExperimentResult r) => r == null ? "-" : Extract(r.stdout, "PID: ");
    static string Secs(ExperimentResult r) => r == null ? "-" : r.seconds.ToString("0.00");
    static string Count(ExperimentResult r)
    {
        if (r == null) return "-";
        int i = r.stdout.IndexOf("--- processes ---");
        if (i < 0) return "?";
        string tail = r.stdout.Substring(i);
        return tail.Split('\n', System.StringSplitOptions.RemoveEmptyEntries).Length.ToString();
    }
    static string Extract(string s, string key)
    {
        int i = s.IndexOf(key);
        if (i < 0) return "?";
        int start = i + key.Length;
        int end = s.IndexOf('\n', start);
        return s.Substring(start, (end < 0 ? s.Length : end) - start).Trim();
    }
}

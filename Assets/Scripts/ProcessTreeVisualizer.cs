
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class ProcessTreeVisualizer : MonoBehaviour
{
    public Button runButton;
    public RectTransform treeArea;
    public TMP_Text statusText;

    private readonly List<GameObject> createdObjects =
        new List<GameObject>();

    private void Start()
    {
        runButton.onClick.AddListener(RunExperiment);
        statusText.text = "Click Run Process Tree to begin.";
    }

    public void RunExperiment()
    {
        StopAllCoroutines();
        StartCoroutine(RunLinuxExperiment());
    }


    private IEnumerator RunLinuxExperiment()
    {
        ClearTree();
        statusText.text = "Running Linux processes...";

        Process process = null;
        string output = "";
        string errors = "";
        int exitCode = -1;
        string launchError = null;

        try
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "wsl.exe";
            info.Arguments =
                "--exec python3 /home/josh/process-lab/process_tree.py";
            info.UseShellExecute = false;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.CreateNoWindow = true;

            process = new Process();
            process.StartInfo = info;
            process.Start();

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null)
                    stdout.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data != null)
                    stderr.AppendLine(e.Data);
            };

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch (Exception ex)
        {
            launchError = ex.Message;
        }

        // Yield outside the try-catch block.
        if (launchError != null)
        {
            statusText.text = "Could not start Linux:\n" + launchError;
            if (process != null)
                process.Dispose();
            yield break;
        }

        while (!process.HasExited)
            yield return null;

        // Let asynchronous output callbacks finish.
        yield return null;

        try
        {
            exitCode = process.ExitCode;
        }
        catch (Exception ex)
        {
            errors = ex.Message;
        }

        process.Dispose();

        // The callbacks collected output while the process ran.
        // Give them a moment to finish before reading the buffers.
        // The process has exited, so its streams should now be complete.
        if (exitCode != 0)
        {
            statusText.text = "Experiment failed:\n" + errors;
            yield break;
        }

        // Run the experiment again to collect the output synchronously.
        // This avoids depending on asynchronous callback timing.
        try
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "wsl.exe";
            info.Arguments =
                "--exec python3 /home/josh/process-lab/process_tree.py";
            info.UseShellExecute = false;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.CreateNoWindow = true;

            using (Process retry = Process.Start(info))
            {
                output = retry.StandardOutput.ReadToEnd();
                errors = retry.StandardError.ReadToEnd();
                retry.WaitForExit();
                exitCode = retry.ExitCode;
            }
        }
        catch (Exception ex)
        {
            statusText.text = "Could not read experiment output:\n" + ex.Message;
            yield break;
        }

        if (exitCode != 0)
        {
            statusText.text = "Experiment failed:\n" + errors;
            yield break;
        }

        DrawTree(output);
    }


    private void DrawTree(string output)
    {
        int parentPid = -1;
        var children = new List<(int number, int pid, int ppid)>();

        foreach (string line in output.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Trim().Split('|');

            if (parts.Length == 2 && parts[0] == "PARENT")
            {
                int.TryParse(parts[1], out parentPid);
            }
            else if (parts.Length == 4 && parts[0] == "CHILD")
            {
                if (int.TryParse(parts[1], out int number) &&
                    int.TryParse(parts[2], out int pid) &&
                    int.TryParse(parts[3], out int ppid))
                {
                    children.Add((number, pid, ppid));
                }
            }
        }

        if (parentPid < 0 || children.Count == 0)
        {
            statusText.text =
                "Could not read process information.\nRaw output:\n" + output;
            return;
        }

        // Draw the parent at the top.
        CreateNode(
            $"PARENT PROCESS\nPID: {parentPid}",
            new Vector2(0, 105),
            new Vector2(240, 65)
        );

        // Draw each child beneath the parent.
        float[] xPositions = { -200, 0, 200 };

        for (int i = 0; i < children.Count; i++)
        {
            var child = children[i];
            float x = xPositions[Mathf.Min(i, xPositions.Length - 1)];

            CreateNode(
                $"CHILD {child.number}\nPID: {child.pid}\nPPID: {child.ppid}",
                new Vector2(x, -35),
                new Vector2(190, 85)
            );

            CreateLine(
                new Vector2(0, 72),
                new Vector2(x, 8)
            );
        }

        statusText.text =
            $"Experiment complete!\nParent PID: {parentPid}\n" +
            $"Child processes created: {children.Count}";
    }

    private void CreateNode(
        string label,
        Vector2 position,
        Vector2 size)
    {
        GameObject node = new GameObject(
            label.Replace("\n", " "),
            typeof(RectTransform),
            typeof(Image)
        );

        node.transform.SetParent(treeArea, false);

        RectTransform rect = node.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image background = node.GetComponent<Image>();
        background.color = new Color(0.18f, 0.28f, 0.42f);

        GameObject textObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(node.transform, false);

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(5, 5);
        textRect.offsetMax = new Vector2(-5, -5);

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 19;
        text.color = Color.white;

        createdObjects.Add(node);
    }

    private void CreateLine(Vector2 start, Vector2 end)
    {
        GameObject lineObject = new GameObject(
            "Connection",
            typeof(RectTransform),
            typeof(Image)
        );

        lineObject.transform.SetParent(treeArea, false);

        RectTransform rect =
            lineObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Vector2 difference = end - start;
        rect.anchoredPosition = (start + end) / 2f;
        rect.sizeDelta = new Vector2(difference.magnitude, 3);
        rect.localRotation = Quaternion.Euler(
            0, 0, Mathf.Atan2(difference.y, difference.x)
                * Mathf.Rad2Deg
        );

        lineObject.GetComponent<Image>().color = Color.white;

        // Keep connectors behind the process boxes.
        lineObject.transform.SetAsFirstSibling();
        createdObjects.Add(lineObject);
    }

    private void ClearTree()
    {
        foreach (GameObject obj in createdObjects)
        {
            if (obj != null)
                Destroy(obj);
        }

        createdObjects.Clear();
    }
}


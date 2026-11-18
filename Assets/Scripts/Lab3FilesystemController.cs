

using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Lab3FilesystemController : MonoBehaviour
{
    [Header("Buttons")]
    public Button runExperimentButton;
    public Button normalViewButton;
    public Button restrictedViewButton;

    [Header("Comparison Displays")]
    public TMP_Text normalOutputText;
    public TMP_Text restrictedOutputText;
    public TMP_Text statusText;

    [Header("Filesystem Panels")]
    public GameObject normalFilesystemPanel;
    public GameObject restrictedFilesystemPanel;

    private void Start()
    {
        runExperimentButton.onClick.AddListener(ShowComparison);
        normalViewButton.onClick.AddListener(ShowNormal);
        restrictedViewButton.onClick.AddListener(ShowRestricted);

        normalOutputText.text = "Click Normal View or Run Experiment.";
        restrictedOutputText.text = "Click Restricted View or Run Experiment.";
        statusText.text = "Ready.";
    }

    private void ShowNormal()
    {
        normalFilesystemPanel.SetActive(true);
        restrictedFilesystemPanel.SetActive(false);

        normalOutputText.text = RunPythonScript("normal");
        statusText.text = "Normal filesystem displayed.";
    }

    private void ShowRestricted()
    {
        normalFilesystemPanel.SetActive(false);
        restrictedFilesystemPanel.SetActive(true);

        restrictedOutputText.text = RunPythonScript("restricted");
        statusText.text = "Restricted filesystem displayed.";
    }

    private void ShowComparison()
    {
        normalFilesystemPanel.SetActive(true);
        restrictedFilesystemPanel.SetActive(true);

        normalOutputText.text = RunPythonScript("normal");

        string restricted = RunPythonScript("restricted");

        restrictedOutputText.text =
            restricted +
            "\n\n================================\n" +
            "EXPERIMENT SUMMARY\n\n" +
            "The two directory structures are different.\n" +
            "A chroot environment can change the apparent\n" +
            "root directory seen by a process.\n\n" +
            "IMPORTANT: This demonstration is a simulation.\n" +
            "It does not execute the chroot command.";

        statusText.text = "Side-by-side comparison completed.";
    }

    private string GetWslPath(string windowsPath)
    {
        ProcessStartInfo info = new ProcessStartInfo();
        info.FileName = "wsl.exe";
        info.Arguments = "--exec wslpath -a \"" + windowsPath + "\"";
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.CreateNoWindow = true;

        using (Process process = new Process())
        {
            process.StartInfo = info;
            process.Start();

            string output = process.StandardOutput.ReadToEnd().Trim();
            string errors = process.StandardError.ReadToEnd();

            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new Exception(errors);

            return output;
        }
    }

    private string RunPythonScript(string mode)
    {
        try
        {
            string windowsPath = Path.Combine(
                Application.streamingAssetsPath,
                "LinuxScripts",
                "filesystem_demo.py"
            );

            string wslPath = GetWslPath(windowsPath);

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = "wsl.exe";
            startInfo.Arguments =
                "--exec python3 \"" + wslPath + "\" " + mode;

            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.CreateNoWindow = true;

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();

                string output = process.StandardOutput.ReadToEnd();
                string errors = process.StandardError.ReadToEnd();

                process.WaitForExit();

                if (process.ExitCode == 0)
                    return output;

                return "Experiment failed:\n" + errors;
            }
        }
        catch (Exception ex)
        {
            return "Error:\n" + ex.Message;
        }
    }
}


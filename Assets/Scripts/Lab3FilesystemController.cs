
using System;
using System.Diagnostics;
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

        string output = RunPythonScript("normal");
        normalOutputText.text = output;

        statusText.text = "Normal filesystem displayed.";
    }

    private void ShowRestricted()
    {
        normalFilesystemPanel.SetActive(false);
        restrictedFilesystemPanel.SetActive(true);

        string output = RunPythonScript("restricted");
        restrictedOutputText.text = output;

        statusText.text = "Restricted filesystem displayed.";
    }

    private void ShowComparison()
    {
        normalFilesystemPanel.SetActive(true);
        restrictedFilesystemPanel.SetActive(true);

        string normal = RunPythonScript("normal");
        string restricted = RunPythonScript("restricted");

        normalOutputText.text = normal;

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

    private string RunPythonScript(string mode)
    {
        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();

            startInfo.FileName = "wsl.exe";
            startInfo.Arguments =
                "--exec python3 /home/josh/process-lab/filesystem_demo.py " + mode;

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


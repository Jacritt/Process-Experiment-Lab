

using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProcessExperimentController : MonoBehaviour
{
    public Button runButton;
    public TMP_Text resultsText;

    private void Start()
    {
        runButton.onClick.AddListener(RunExperiment);
        resultsText.text =
            "Click the Basics button to learn about Linux processes.";
    }

    private void RunExperiment()
    {
        resultsText.text = "Loading Linux Process Basics...";

        try
        {
            string windowsPath = Path.Combine(
                Application.streamingAssetsPath,
                "LinuxScripts",
                "basics_info.py"
            );

            string wslPath = GetWslPath(windowsPath);

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = "wsl.exe";
            startInfo.Arguments =
                "--exec python3 \"" + wslPath + "\"";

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

                resultsText.text = process.ExitCode == 0
                    ? output
                    : "Unable to load Basics information:\n" + errors;
            }
        }
        catch (Exception ex)
        {
            resultsText.text = "Error:\n" + ex.Message;
        }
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
}


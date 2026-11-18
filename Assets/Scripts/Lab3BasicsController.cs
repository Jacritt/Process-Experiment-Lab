

using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Lab3BasicsController : MonoBehaviour
{
    public Button basicsButton;
    public TMP_Text resultsText;

    private void Start()
    {
        basicsButton.onClick.AddListener(ShowBasics);
        resultsText.text = "Click Basics to learn about chroot.";
    }

    private void ShowBasics()
    {
        try
        {
            string windowsPath = Path.Combine(
                Application.streamingAssetsPath,
                "LinuxScripts",
                "lab3_basics.py"
            );

            ProcessStartInfo pathInfo = new ProcessStartInfo();
            pathInfo.FileName = "wsl.exe";
            pathInfo.Arguments =
                "--exec wslpath -a \"" + windowsPath + "\"";

            pathInfo.UseShellExecute = false;
            pathInfo.RedirectStandardOutput = true;
            pathInfo.RedirectStandardError = true;
            pathInfo.CreateNoWindow = true;

            string wslPath;

            using (Process pathProcess = new Process())
            {
                pathProcess.StartInfo = pathInfo;
                pathProcess.Start();

                wslPath = pathProcess.StandardOutput.ReadToEnd().Trim();
                string pathErrors = pathProcess.StandardError.ReadToEnd();

                pathProcess.WaitForExit();

                if (pathProcess.ExitCode != 0 || string.IsNullOrEmpty(wslPath))
                {
                    resultsText.text =
                        "Unable to locate Python file:\n" + pathErrors;
                    return;
                }
            }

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
                    : "Unable to load Lab 3 information:\n" + errors;
            }
        }
        catch (Exception ex)
        {
            resultsText.text = "Error:\n" + ex.Message;
        }
    }
}


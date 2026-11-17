
using System;
using System.Diagnostics;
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
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = "wsl.exe";
            startInfo.Arguments =
                "--exec python3 /home/josh/process-lab/lab3_basics.py";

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



using System;
using System.Diagnostics;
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
        resultsText.text = "Click the Basics button to learn about Linux processes.";
    }

    private void RunExperiment()
    {
        resultsText.text = "Loading Linux Process Basics...";

        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = "wsl.exe";
            startInfo.Arguments =
                "--exec python3 /home/josh/process-lab/basics_info.py";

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
                {
                    resultsText.text = output;
                }
                else
                {
                    resultsText.text =
                        "Unable to load Basics information:\n" + errors;
                }
            }
        }
        catch (Exception ex)
        {
            resultsText.text = "Error:\n" + ex.Message;
        }
    }
}

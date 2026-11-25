using System;

[Serializable]
public class ExperimentResult
{
    public bool ok;
    public int exit_code;
    public string stdout;
    public string stderr;
    public float seconds;
    public string command;
    public string error;
}
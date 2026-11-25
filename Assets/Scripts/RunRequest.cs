using System;
[Serializable]
public class RunRequest
{
    public string experiment;
    public RunRequest(string name) { experiment = name;  }
}
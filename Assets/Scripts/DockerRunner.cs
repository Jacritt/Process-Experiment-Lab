using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class Experiment5Runner : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text statusText, containerStatusText;
    public TMP_Text normalOutputText, manualOutputText, dockerOutputText;
    public TMP_Text comparisonText;

    [Header("WSL2")]
    public string wslExecutable = "wsl.exe";
    public string wslDistribution = "Ubuntu";

    [Header("Docker")]
    public string dockerExecutable = "docker.exe";
    public string dockerImage = "python:3.12-slim";
    public string containerName = "aos-exp5-comparison";
    [Range(0.1f, 4f)] public float dockerCpuLimit = 0.5f;
    public int dockerMemoryLimitMb = 256;

    [Header("Equivalent workload")]
    [Min(2)] public int workloadSeconds = 8;
    [Min(16)] public int memoryMegabytes = 128;
    [Min(0.5f)] public float statsIntervalSeconds = 1.5f;

    bool busy;

    // Normal Linux: unrestricted baseline.
    [TextArea(3, 8)]
    public string normalCommand =
        "echo 'NORMAL LINUX'; " +
        "echo Hostname: $(hostname); " +
        "echo PID: $$; " +
        "ps -o pid,ppid,comm | head -10; " +
        "i=0; while [ $i -lt 1000000 ]; " +
        "do i=$((i+1)); done; " +
        "echo Workload completed: $i iterations";



    class Result
    {
        public int code;
        public string stdout, stderr;
    }

    class Measurement
    {
        public bool valid;
        public double elapsed, cpu, rssMb;
    }

    void Start()
    {
        Status("Ready");
        ContainerStatus("Container: Not checked");
        if (comparisonText) comparisonText.text = "Press Run Comparison to measure all three environments.";
        StartCoroutine(CheckDocker());
    }

    // Hook these methods to the four existing toolbar buttons.
    public void RunNormal() { if (!busy) StartCoroutine(RunNormalRoutine()); }
    public void RunManual() { if (!busy) StartCoroutine(RunOneWsl(true)); }
    public void RunDocker() { if (!busy) StartCoroutine(RunOneDocker()); }
    public void RunComparison() { if (!busy) StartCoroutine(Compare()); }
    public void StopAll() { StartCoroutine(StopContainer()); }

    string PythonWorkload()
    {
        int seconds = Mathf.Max(2, workloadSeconds);
        int memory = Mathf.Max(16, memoryMegabytes);
        return "import time,resource; " +
            "data=bytearray(" + memory + "*1024*1024); " +
            "start=time.perf_counter(); c0=time.process_time(); " +
            "end=start+" + seconds + "; x=0; " +
            "exec('while time.perf_counter()<end: x+=1'); " +
            "e=time.perf_counter()-start; c=time.process_time()-c0; " +
            "r=resource.getrusage(resource.RUSAGE_SELF).ru_maxrss; " +
            "print('Iterations:',x); " +
            "print('METRIC|elapsed='+str(e)+'|cpu='+str(c)+'|rss_kb='+str(r),flush=True)";
    }

    IEnumerator CheckDocker()
    {
        Result r = null;
        yield return Process(dockerExecutable,
            new[] { "info", "--format", "{{.ServerVersion}}" }, x => r = x);
        if (r != null && r.code == 0)
        {
            Status("Docker: Connected");
            ContainerStatus("Container: Stopped");
        }
        else
        {
            Status("Docker: Not connected");
            ContainerStatus("Container: Unavailable");
        }
    }

    private IEnumerator RunNormalRoutine()
    {
        busy = true;

        Status("Running Normal Linux...");
        normalOutputText.text = "Executing baseline workload...\n";

        Result result = null;

        yield return Process(
            wslExecutable,
            new string[]
            {
                "-d", wslDistribution,
                "--", "bash", "-lc", normalCommand
            },
            r => result = r
        );

        normalOutputText.text += Format(result);

        Status("Normal Linux completed");
        busy = false;
    }



    IEnumerator RunOneWsl(bool manual)
    {
        busy = true;
        TMP_Text panel = manual ? manualOutputText : normalOutputText;
        string label = manual ? "MANUAL ISOLATION" : "NORMAL LINUX";
        if (panel) panel.text = label + "\n";
        Status("Running " + label);

        string[] args = manual
            ? new[] { "-d", wslDistribution, "-u", "root", "--",
                "unshare", "--fork", "--pid", "--mount-proc", "--uts",
                "python3", "-c", PythonWorkload() }
            : new[] { "-d", wslDistribution, "--",
                "python3", "-c", PythonWorkload() };

        Result r = null;
        yield return Process(wslExecutable, args, x => r = x);
        if (panel) panel.text += Format(r);
        Status(label + (r != null && r.code == 0 ? " completed" : " failed"));
        busy = false;
    }

    IEnumerator RunOneDocker()
    {
        busy = true;
        if (dockerOutputText) dockerOutputText.text = "";
        yield return DockerWorkload();
        busy = false;
    }

    IEnumerator Compare()
    {
        busy = true;
        if (normalOutputText) normalOutputText.text = "NORMAL LINUX\n";
        if (manualOutputText) manualOutputText.text = "MANUAL ISOLATION\n";
        if (dockerOutputText) dockerOutputText.text = "DOCKER\n";
        if (comparisonText) comparisonText.text = "Running equivalent workloads...\n";

        string py = PythonWorkload();
        Result nr = null, mr = null;

        Status("Comparison 1/3: Normal Linux");
        yield return Process(wslExecutable,
            new[] { "-d", wslDistribution, "--", "python3", "-c", py },
            x => nr = x);
        if (normalOutputText) normalOutputText.text += Format(nr);

        Status("Comparison 2/3: Manual Isolation");
        yield return Process(wslExecutable,
            new[] { "-d", wslDistribution, "-u", "root", "--",
                "unshare", "--fork", "--pid", "--mount-proc", "--uts",
                "python3", "-c", py }, x => mr = x);
        if (manualOutputText) manualOutputText.text += Format(mr);

        Status("Comparison 3/3: Docker");
        yield return DockerWorkload();

        Measurement n = Parse(nr == null ? "" : nr.stdout);
        Measurement m = Parse(mr == null ? "" : mr.stdout);
        Measurement d = Parse(dockerOutputText ? dockerOutputText.text : "");

        if (comparisonText) comparisonText.text = Comparison(n, m, d);
        Status(n.valid && m.valid && d.valid
            ? "Comparison completed" : "Comparison completed with errors");
        busy = false;
    }

    IEnumerator DockerWorkload()
    {
        ContainerStatus("Container: Preparing");
        AddDocker("Image: " + dockerImage + "\nDocker limits: " +
            dockerCpuLimit + " CPU, " + dockerMemoryLimitMb + " MiB RAM\n");

        Result r = null;
        yield return Process(dockerExecutable,
            new[] { "info", "--format", "{{.ServerVersion}}" }, x => r = x);
        if (r == null || r.code != 0)
        {
            AddDocker("Docker engine unavailable:\n" + Format(r));
            ContainerStatus("Container: Unavailable");
            yield break;
        }

        yield return Process(dockerExecutable, new[] { "rm", "-f", containerName }, null);

        Result pull = null;
        yield return Process(dockerExecutable, new[] { "pull", dockerImage }, x => pull = x);
        if (pull == null || pull.code != 0)
        {
            AddDocker("Image pull failed:\n" + Format(pull));
            ContainerStatus("Container: Image unavailable");
            yield break;
        }

        Result start = null;
        yield return Process(dockerExecutable, new[] {
            "run", "-d", "--name", containerName,
            "--cpus=" + dockerCpuLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "--memory=" + dockerMemoryLimitMb + "m",
            "--memory-swap=" + dockerMemoryLimitMb + "m",
            dockerImage, "python", "-c", PythonWorkload()
        }, x => start = x);

        if (start == null || start.code != 0)
        {
            AddDocker("Container start failed:\n" + Format(start));
            ContainerStatus("Container: Start failed");
            yield break;
        }

        AddDocker("Container ID: " + start.stdout.Trim() + "\n");
        ContainerStatus("Container: Running");

        float elapsed = 0f;
        float interval = Mathf.Max(0.5f, statsIntervalSeconds);
        while (elapsed < workloadSeconds + 1f)
        {
            Result stats = null;
            yield return Process(dockerExecutable, new[] {
                "stats", "--no-stream", "--format",
                "{{.CPUPerc}} | {{.MemUsage}} | {{.MemPerc}}", containerName
            }, x => stats = x);
            if (stats != null && stats.code == 0)
                AddDocker("Stats: " + stats.stdout.Trim() + "\n");
            yield return new WaitForSecondsRealtime(interval);
            elapsed += interval;
        }

        Result wait = null, logs = null;
        yield return Process(dockerExecutable, new[] { "wait", containerName }, x => wait = x);
        yield return Process(dockerExecutable, new[] { "logs", containerName }, x => logs = x);
        AddDocker("\n--- Workload output ---\n" + Format(logs));
        ContainerStatus("Container: Workload completed");
    }

    IEnumerator StopContainer()
    {
        Result r = null;
        yield return Process(dockerExecutable, new[] { "rm", "-f", containerName }, x => r = x);
        ContainerStatus("Container: Stopped");
        AddDocker("\nExperiment container stopped/removed.\n");
    }

    IEnumerator Process(string exe, string[] args, Action<Result> done)
    {
        Task<Result> task = Task.Run(() => Execute(exe, args));
        while (!task.IsCompleted) yield return null;
        if (task.IsFaulted)
            done?.Invoke(new Result
            {
                code = -1,
                stdout = "",
                stderr = task.Exception.GetBaseException().Message
            });
        else
            done?.Invoke(task.Result);
    }

    Result Execute(string exe, string[] args)
    {
        var info = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = WindowsArgs(args),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using (var p = new System.Diagnostics.Process())
        {
            p.StartInfo = info;
            p.Start();
            Task<string> o = p.StandardOutput.ReadToEndAsync();
            Task<string> e = p.StandardError.ReadToEndAsync();
            p.WaitForExit();
            return new Result { code = p.ExitCode, stdout = o.Result, stderr = e.Result };
        }
    }

    static string WindowsArgs(string[] args)
    {
        var q = new List<string>();
        foreach (string a in args) q.Add(Quote(a));
        return string.Join(" ", q);
    }

    static string Quote(string s)
    {
        if (s.Length > 0 && s.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
            return s;
        var b = new StringBuilder("\"");
        int slash = 0;
        foreach (char c in s)
        {
            if (c == '\\') slash++;
            else if (c == '"') { b.Append('\\', slash * 2 + 1).Append('"'); slash = 0; }
            else { b.Append('\\', slash).Append(c); slash = 0; }
        }
        b.Append('\\', slash * 2).Append('"');
        return b.ToString();
    }

    static Measurement Parse(string output)
    {
        var m = new Measurement();
        Match x = Regex.Match(output ?? "",
            @"METRIC\|elapsed=([0-9.]+)\|cpu=([0-9.]+)\|rss_kb=([0-9.]+)");
        if (!x.Success) return m;
        double e, c, rss;
        if (!double.TryParse(x.Groups[1].Value, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out e) ||
            !double.TryParse(x.Groups[2].Value, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out c) ||
            !double.TryParse(x.Groups[3].Value, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out rss)) return m;
        m.valid = true; m.elapsed = e; m.cpu = c; m.rssMb = rss / 1024.0;
        return m;
    }

    static string Cell(Measurement m, int field)
    {
        if (m == null || !m.valid) return "N/A";
        double v = field == 0 ? m.elapsed : field == 1 ? m.cpu : m.rssMb;
        return v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
    }

    static string Comparison(Measurement n, Measurement m, Measurement d)
    {
        var b = new StringBuilder();
        b.AppendLine("RESOURCE COMPARISON");
        b.AppendLine("Same workload executed sequentially in each environment.");
        b.AppendLine();
        b.AppendLine("Metric                 Normal      Manual      Docker");
        b.AppendLine("-------------------------------------------------------");
        b.AppendLine("Elapsed seconds".PadRight(22) + Cell(n, 0).PadLeft(10) + Cell(m, 0).PadLeft(12) + Cell(d, 0).PadLeft(12));
        b.AppendLine("CPU seconds".PadRight(22) + Cell(n, 1).PadLeft(10) + Cell(m, 1).PadLeft(12) + Cell(d, 1).PadLeft(12));
        b.AppendLine("Peak RSS MiB".PadRight(22) + Cell(n, 2).PadLeft(10) + Cell(m, 2).PadLeft(12) + Cell(d, 2).PadLeft(12));
        b.AppendLine();
        b.AppendLine("N/A means the workload did not emit a valid measurement.");
        b.AppendLine("Peak RSS is process-level memory; Docker stats samples are shown in the Docker panel.");
        b.AppendLine("Docker limits are configured limits, not measured usage.");
        return b.ToString();
    }

    static string Format(Result r)
    {
        if (r == null) return "No process result.\n";
        return (r.stdout ?? "") +
            (string.IsNullOrWhiteSpace(r.stderr) ? "" : "\n[stderr]\n" + r.stderr) +
            "\nExit code: " + r.code + "\n";
    }

    void Status(string s) { if (statusText) statusText.text = ">>> " + s; }
    void ContainerStatus(string s) { if (containerStatusText) containerStatusText.text = ">>> " + s; }
    void AddDocker(string s) { if (dockerOutputText) dockerOutputText.text += s; }
}

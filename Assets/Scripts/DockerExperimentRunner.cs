using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class DockerExperimentRunner : MonoBehaviour
{
    const string URL = "http://127.0.0.1:8000/run";

    public IEnumerator Run(string experiment,
        System.Action<ExperimentResult> onDone,
        System.Action<string> onError)
    {
        var req = new RunRequest(experiment);
        string body = JsonUtility.ToJson(req);
        using var www = new UnityWebRequest(URL, "POST");
        byte[] raw = System.Text.Encoding.UTF8.GetBytes(body);
        www.uploadHandler = new UploadHandlerRaw(raw);
        www.downloadHandler = new DownloadHandlerBuffer();
        www.SetRequestHeader("Content-Type", "application/json");
        www.timeout = 70;

        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke($"HTTP error: {www.error}");
            yield break;
        }

        try
        {
            var result = JsonUtility.FromJson<ExperimentResult>(www.downloadHandler.text);
            if (!string.IsNullOrEmpty(result.error))
                onError?.Invoke(result.error);
            else
                onDone?.Invoke(result);
        }
        catch (System.Exception e)
        {
            onError?.Invoke($"Parse error: {e.Message}");
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class AiClient : MonoBehaviour
{
    [Header("OpenAI Settings")]
    public string apiKey;
    public string model = "gpt-4o-mini";
    public ProceduralObjectFactory factory;

    public IEnumerator SendPrompt(string userPrompt, string worldJson, System.Action<string> onOk, System.Action<string> onErr)
    {
        int maxRetries = 3;
        float retryDelay = 2f;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            string url = "https://api.openai.com/v1/chat/completions";

            var body = new
            {
                model = model,
                messages = new object[]
                {
                    new { role = "system", content = "You are an AI level designer working in a Unity 3D world. Use only the prefabs listed. Make world to loog realistic. If amount of objects is not specified, then decide on your own, how much shoud there be to look more realistic. Respond with pure JSON: { 'add': [], 'remove': [] }." },
                    new { role = "user", content = $"Available prefabs:\n{JsonConvert.SerializeObject(factory.prefabCatalog, Formatting.Indented)}\n\nCurrent world:\n{worldJson}\n\nUser prompt:\n{userPrompt}" }
                },
                temperature = 0.3
            };

            string json = JsonConvert.SerializeObject(body);
            byte[] data = System.Text.Encoding.UTF8.GetBytes(json);

            using (var www = new UnityWebRequest(url, "POST"))
            {
                www.uploadHandler = new UploadHandlerRaw(data);
                www.downloadHandler = new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                www.SetRequestHeader("Authorization", "Bearer " + apiKey);

                Debug.Log($"📤 Sending to ChatGPT ({model}), attempt {attempt}/{maxRetries}");
                yield return www.SendWebRequest();

                if (www.result == UnityWebRequest.Result.Success)
                {
                    onOk?.Invoke(www.downloadHandler.text);
                    yield break;
                }

                string error = $"{www.responseCode} {www.error}";
                Debug.LogError($"❌ ChatGPT error: {error}");

                if ((int)www.responseCode == 503 || (int)www.responseCode == 502 || (int)www.responseCode == 408)
                {
                    if (attempt < maxRetries)
                    {
                        Debug.LogWarning($"🔁 Retrying in {retryDelay}s...");
                        yield return new WaitForSeconds(retryDelay);
                        continue;
                    }
                }

                onErr?.Invoke(error);
                yield break;
            }
        }
    }
}

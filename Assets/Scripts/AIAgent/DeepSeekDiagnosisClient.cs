using System;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class DeepSeekDiagnosisClient : MonoBehaviour
{
    [SerializeField] private string serviceUrl = "ws://127.0.0.1:8787/ws/diagnosis";

    private const int MaxMessageBytes = 64 * 1024;
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private CancellationTokenSource pending;
    public bool IsRunning => pending != null;
    public string DisplayText { get; private set; }
    public string Severity { get; private set; }

    public void Cancel()
    {
        var request = pending;
        pending = null;
        request?.Cancel();
        DisplayText = null;
        Severity = null;
    }

    private void OnDisable() => Cancel();

    public async Task DiagnoseAsync(SingleChargerAllData charger, bool stopped, string sessionApiKey = null)
    {
        if (!isActiveAndEnabled || IsRunning || charger?.sensorData == null ||
            string.IsNullOrWhiteSpace(charger.gunData?.gunID)) return;

        var sensor = charger.sensorData;
        var deviceId = charger.gunData.gunID;
        Severity = null;
        sessionApiKey = sessionApiKey?.Trim();
        if (!Uri.TryCreate(serviceUrl, UriKind.Absolute, out var endpoint) || endpoint.Scheme != "ws" ||
            !IPAddress.TryParse(endpoint.DnsSafeHost, out var ip) || !IPAddress.IsLoopback(ip))
        {
            DisplayText = $"{deviceId}  ·  诊断服务地址必须是本机回环地址。";
            return;
        }

        if (!string.IsNullOrEmpty(sessionApiKey) && !IsValidApiKey(sessionApiKey))
        {
            DisplayText = $"{deviceId}  ·  API Key 格式有误，请检查粘贴的内容。";
            return;
        }

        var requestId = Guid.NewGuid().ToString("N");
        var request = new CancellationTokenSource(TimeSpan.FromSeconds(55));
        pending = request;
        DisplayText = $"{deviceId}  ·  正在连接本机诊断服务…";

        try
        {
            using (var socket = new ClientWebSocket())
            {
                socket.Options.Proxy = new WebProxy();
                if (!string.IsNullOrEmpty(sessionApiKey))
                    socket.Options.SetRequestHeader("Authorization", "Bearer " + sessionApiKey);
                using (var connect = CancellationTokenSource.CreateLinkedTokenSource(request.Token))
                {
                    connect.CancelAfter(TimeSpan.FromSeconds(4));
                    await socket.ConnectAsync(endpoint, connect.Token);
                }

                // StationDataGenerate produces simulated readings. No electrical readings are available here.
                var json = JsonConvert.SerializeObject(new
                {
                    request_id = requestId,
                    device_id = deviceId,
                    source = "simulation",
                    device_status = charger.gunData.status,
                    stopped,
                    temperature_c = sensor.temperature,
                    humidity_percent = sensor.humidity,
                    high_temperature_threshold_c = StationDataGenerate.HighTemperatureThreshold
                });
                await socket.SendAsync(new ArraySegment<byte>(Utf8.GetBytes(json)),
                    WebSocketMessageType.Text, true, request.Token);

                while (pending == request)
                {
                    var response = await ReadMessageAsync(socket, request.Token);
                    if (pending != request) return;
                    if ((string)response["request_id"] != requestId || (string)response["device_id"] != deviceId)
                        continue;

                    switch ((string)response["type"])
                    {
                        case "stream_status":
                            DisplayText = $"{deviceId}  ·  {(string)response["message"]}";
                            break;
                        case "error":
                            DisplayText = $"{deviceId}  ·  诊断失败\n{(string)response["message"]}";
                            return;
                        case "final_payload":
                            ApplyResult(deviceId, response);
                            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", request.Token);
                            return;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            if (pending == request && Severity == null)
                DisplayText = $"{deviceId}  ·  连接或诊断超时，请确认本机服务已启动后重试。";
        }
        catch (Exception)
        {
            if (pending == request && Severity == null)
                DisplayText = $"{deviceId}  ·  无法取得诊断结果，请检查本机诊断服务后重试。";
        }
        finally
        {
            if (pending == request) pending = null;
            request.Dispose();
        }
    }

    internal static bool IsValidApiKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 512) return false;
        foreach (char character in key)
        {
            if (character <= ' ' || character >= '\u007f') return false;
        }
        return true;
    }

    private void ApplyResult(string deviceId, JObject response)
    {
        var severity = (string)response["severity"];
        var label = severity == "fault" ? "故障停运" : severity == "warning" ? "高温预警" :
            severity == "normal" ? "暂未发现异常" : throw new InvalidDataException("Unknown diagnosis severity.");
        var engine = (string)response["engine"] == "deepseek" ? "DeepSeek" : "本地规则";
        var assessment = (string)response["assessment"];
        var nextStep = (string)response["next_step"];
        if (string.IsNullOrWhiteSpace(assessment) || string.IsNullOrWhiteSpace(nextStep))
            throw new InvalidDataException("Incomplete diagnosis result.");
        var notice = (string)response["notice"];
        if (!string.IsNullOrWhiteSpace(notice)) notice = $"\n{notice}";
        Severity = severity;
        DisplayText = $"{deviceId}  ·  {label}  ·  {engine}  ·  模拟数据{notice}\n" +
            $"诊断说明  {assessment}\n建议  {nextStep}";
    }

    private static async Task<JObject> ReadMessageAsync(ClientWebSocket socket, CancellationToken token)
    {
        var buffer = new ArraySegment<byte>(new byte[4096]);
        using (var message = new MemoryStream())
        {
            WebSocketReceiveResult part;
            do
            {
                part = await socket.ReceiveAsync(buffer, token);
                if (part.MessageType != WebSocketMessageType.Text || message.Length + part.Count > MaxMessageBytes)
                    throw new InvalidDataException("Invalid diagnosis message.");
                message.Write(buffer.Array, buffer.Offset, part.Count);
            } while (!part.EndOfMessage);
            return JObject.Parse(Utf8.GetString(message.GetBuffer(), 0, (int)message.Length));
        }
    }
}

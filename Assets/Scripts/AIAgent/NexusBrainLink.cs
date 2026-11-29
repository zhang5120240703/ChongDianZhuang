using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class NexusBrainLink : MonoBehaviour
{
    [Header("云端大脑 WebSocket 地址")]
    public string cloudBrainUrl; // 局域网测试填电脑IP

    // 拖拽挂载你的 UI 与 3D 控制器
    [Header("全息躯体控制器")]
    public HolographicController holoController;

    private ClientWebSocket _webSocket;
    private CancellationTokenSource _cts;

    private void Start()
    {
        ConnectToBrain();
    }

    private async void ConnectToBrain()
    {
        _webSocket = new ClientWebSocket();
        _cts = new CancellationTokenSource();

        try
        {
            Debug.Log($"[Nexus-Link] 正在建立与云端大脑的量子级纠缠: {cloudBrainUrl}");
            await _webSocket.ConnectAsync(new Uri(cloudBrainUrl), _cts.Token);
            Debug.Log("[Nexus-Link] 🟢 神经链路打通，全息躯体已上线监听！");

            _ = ReceiveLoop();
        }
        catch (Exception e)
        {
            Debug.LogError($"[Nexus-Link] 🔴 脑波连接失败: {e.Message}");
            // 工业级实现需在此处加入指数退避重连机制 (Exponential Backoff)
        }
    }

    private async Task ReceiveLoop()
    {
        var buffer = new byte[8192];
        while (_webSocket.State == WebSocketState.Open)
        {
            try
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                string jsonMessage = Encoding.UTF8.GetString(buffer, 0, result.Count);

                // 【架构师之眼】：在子线程中解析 JSON，避免阻塞 Unity 主线程
                ProcessNeuroSignal(jsonMessage);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Nexus-Link] 接收异常或链路断开: {e.Message}");
                break;
            }
        }
    }

    private void ProcessNeuroSignal(string json)
    {
        try
        {
            JObject parsed = JObject.Parse(json);
            string msgType = parsed["type"]?.ToString();

            if (msgType == "stream_status")
            {
                string statusMsg = parsed["message"]?.ToString();
                // 委托给主线程分发器：更新打字机 UI
                UnityMainThreadDispatcher.Instance.Enqueue(() => {
                    holoController.UpdateCyberTypewriter(statusMsg);
                });
            }
            else if (msgType == "final_payload")
            {
                // 强制反序列化为你定义的 TwinSystemPayload 类 (代码见之前的契约定义)
                var payloadStr = parsed["data"].ToString();
                TwinSystemPayload payload = JsonConvert.DeserializeObject<TwinSystemPayload>(payloadStr);

                // 委托给主线程分发器：触发 3D 高亮和终极派单 UI
                UnityMainThreadDispatcher.Instance.Enqueue(() => {
                    holoController.TriggerFatalAlarm(payload);
                });
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[Nexus-Link] 数据契约撕裂 (解析失败): {e.Message}");
        }
    }

    /// <summary>
    /// 供其他脚本调用：将 Unity 的实时传感器数据通过 WebSocket 发送给 Python 大脑
    /// </summary>
    public void SendTelemetryData(string deviceId, SensorData sensorData)
    {
        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            // 组装成 JSON 格式
            var telemetryPayload = new
            {
                type = "telemetry",
                device_id = deviceId,
                data = new
                {
                    temperature = sensorData.temperature,
                    humidity = sensorData.humidity,
                    smokeDensity = sensorData.smokeDensity,
                    voltage_v = 750.0, // 补充大模型图谱需要的电气特征
                    voltage_ripple_noise_mv = UnityEngine.Random.Range(10, 50)
                }
            };

            string jsonString = JsonConvert.SerializeObject(telemetryPayload);
            var buffer = Encoding.UTF8.GetBytes(jsonString);

            // 异步发送数据，不阻塞主线程
            _webSocket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, _cts.Token);
        }
    }

    private void OnDestroy()
    {
        _cts?.Cancel();
        if (_webSocket != null) _webSocket.Dispose();
    }
}
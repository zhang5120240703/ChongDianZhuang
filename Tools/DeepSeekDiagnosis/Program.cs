using System.Net;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:8787");
builder.Services.AddHttpClient<DeepSeekModel>(client =>
{
    client.BaseAddress = new Uri("https://api.deepseek.com/");
    client.Timeout = TimeSpan.FromSeconds(35);
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(new[] { "Authorization" });
var app = builder.Build();
var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
var localOnly = Environment.GetEnvironmentVariable("DEEPSEEK_LOCAL_ONLY") == "1";
var environmentKey = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")?.Trim();

app.MapGet("/ws/diagnosis", async (HttpContext context, DeepSeekModel model) =>
{
    // Native Unity clients send no Origin. Reject browser pages that can reach localhost.
    if (!context.WebSockets.IsWebSocketRequest || context.Request.Headers.ContainsKey("Origin") ||
        context.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
    deadline.CancelAfter(TimeSpan.FromSeconds(48));
    var token = deadline.Token;

    Task SendAsync(object packet) => socket.SendAsync(
        new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(packet, json)),
        WebSocketMessageType.Text, true, token);

    try
    {
        var request = await ReadRequestAsync(socket, json, token);
        if (request == null || !request.IsValid())
        {
            await SendAsync(new
            {
                type = "error", request_id = request?.RequestId, device_id = request?.DeviceId,
                message = "诊断请求缺少有效的设备编号、温度或数据来源。"
            });
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", token);
            return;
        }

        var local = request.Assess();
        var result = local;
        string engine = "local_rules";
        string? notice = null;
        var authorization = context.Request.Headers.Authorization;
        string? apiKey = authorization.Count == 0 ? environmentKey :
            AuthenticationHeaderValue.TryParse(authorization.ToString(), out var header) &&
            header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) ? header.Parameter : null;
        if (!localOnly && !string.IsNullOrWhiteSpace(apiKey))
        {
            await SendAsync(new
            {
                type = "stream_status", request.RequestId, request.DeviceId,
                message = "DeepSeek 正在分析当前设备…"
            });
            var response = await model.AnalyzeAsync(request, local, apiKey, token);
            notice = response.Notice;
            if (response.Advice != null)
            {
                result = response.Advice;
                engine = "deepseek";
            }
        }
        else
        {
            notice = localOnly
                ? "服务以本地规则模式运行。"
                : "请在诊断面板输入 DeepSeek API Key，当前已使用本地规则。";
        }

        await SendAsync(new
        {
            type = "final_payload", request.RequestId, request.DeviceId, engine, notice,
            local.Severity, result.Assessment, result.NextStep
        });
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", token);
    }
    catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
    {
        // The Unity client cancels the socket when the user leaves the selected device.
    }
    catch (Exception ex) when (ex is InvalidDataException or JsonException)
    {
        if (socket.State == WebSocketState.Open)
            await socket.CloseOutputAsync(WebSocketCloseStatus.InvalidPayloadData, "", token);
    }
});

app.UseWebSockets();
app.Run();

static async Task<DiagnosisRequest?> ReadRequestAsync(
    WebSocket socket, JsonSerializerOptions json, CancellationToken token)
{
    var chunk = new ArraySegment<byte>(new byte[2048]);
    using var message = new MemoryStream();
    WebSocketReceiveResult part;
    do
    {
        part = await socket.ReceiveAsync(chunk, token);
        if (part.MessageType != WebSocketMessageType.Text || message.Length + part.Count > 8192)
            throw new InvalidDataException("Invalid diagnosis request.");
        message.Write(chunk.Array!, chunk.Offset, part.Count);
    } while (!part.EndOfMessage);
    return JsonSerializer.Deserialize<DiagnosisRequest>(message.GetBuffer().AsSpan(0, (int)message.Length), json);
}

internal sealed record DiagnosisRequest(
    string? RequestId, string? DeviceId, string? Source, string? DeviceStatus, bool? Stopped,
    double? TemperatureC, double? HumidityPercent, double? HighTemperatureThresholdC)
{
    public bool IsValid() =>
        RequestId is { Length: > 0 and <= 64 } && DeviceId is { Length: > 0 and <= 80 } &&
        Source == "simulation" && Stopped.HasValue && DeviceStatus is { Length: <= 80 } &&
        TemperatureC is >= -80 and <= 250 && HighTemperatureThresholdC is > 0 and <= 150 &&
        (HumidityPercent == null || HumidityPercent is >= 0 and <= 100);

    public DiagnosisAdvice Assess()
    {
        if (Stopped == true)
            return new("fault", "模拟设备状态显示故障停运。当前采样不足以定位具体部件。",
                "核对故障记录和采样时间，由运维人员确认设备状态。");
        if (TemperatureC >= HighTemperatureThresholdC)
            return new("warning", $"模拟温度 {TemperatureC:F1} °C 达到项目预警阈值 {HighTemperatureThresholdC:F0} °C。",
                "复核温度趋势、环境温度和散热状态，以实测读数确认。");
        return new("normal", $"本次模拟采样温度 {TemperatureC:F1} °C，低于项目预警阈值 {HighTemperatureThresholdC:F0} °C。",
            "继续观察温度趋势和设备状态。");
    }
}

internal sealed record DiagnosisAdvice(string Severity, string Assessment, string NextStep);

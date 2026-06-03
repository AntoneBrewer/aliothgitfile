using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AliothStarlightNova.App.Services;

public sealed class ApiService : IDisposable
{
    private const int Port = 58421;

    private readonly ILogger<ApiService> _logger;
    private readonly DeviceManager _deviceManager;
    private readonly ISceneManager _sceneManager;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;

    public ApiService(ILogger<ApiService> logger, DeviceManager deviceManager, ISceneManager sceneManager)
    {
        _logger = logger;
        _deviceManager = deviceManager;
        _sceneManager = sceneManager;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://localhost:{Port}/");

        try
        {
            _listener.Start();
            _ = Task.Run(() => AcceptLoopAsync(_cts.Token));
            _logger.LogInformation("API listening on http://localhost:{Port}", Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start API listener");
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listener?.Stop();
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var ctx = await _listener!.GetContextAsync();
                _ = Task.Run(() => HandleAsync(ctx, ct), ct);
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "API listener loop error");
            }
        }
    }

    private async Task HandleAsync(HttpListenerContext ctx, CancellationToken ct)
    {
        var req = ctx.Request;
        var res = ctx.Response;

        try
        {
            var path = req.Url?.AbsolutePath.TrimEnd('/') ?? string.Empty;

            if (req.HttpMethod == "GET" && path == "/devices")
            {
                var devices = _deviceManager.Devices.Values.Select(d => new
                {
                    d.Info.Id,
                    d.Info.Name,
                    Type = d.Info.Type.ToString(),
                    BrandId = d.Info.BrandId,
                    Status = d.Info.Status.ToString()
                });

                await WriteJsonAsync(res, devices);
                return;
            }

            if (req.HttpMethod == "GET" && path == "/scenes")
            {
                var scenes = _sceneManager.Scenes.Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Description
                });

                await WriteJsonAsync(res, scenes);
                return;
            }

            if (req.HttpMethod == "POST" && path.StartsWith("/devices/") && path.EndsWith("/color"))
            {
                var deviceId = ExtractId(path);
                if (string.IsNullOrWhiteSpace(deviceId) || !_deviceManager.Devices.TryGetValue(deviceId, out var device))
                {
                    await WriteErrorAsync(res, 404, "Device not found");
                    return;
                }

                var body = await ReadBodyAsync(req);
                if (!TryParseRgb(body, out var color))
                {
                    await WriteErrorAsync(res, 400, "Invalid color payload");
                    return;
                }

                await device.SetColorAsync(color, ct);
                await WriteJsonAsync(res, new { ok = true });
                return;
            }

            await WriteErrorAsync(res, 404, "Not found");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "API request handling error");
            await WriteErrorAsync(res, 500, "Internal error");
        }
        finally
        {
            res.Close();
        }
    }

    private static string? ExtractId(string path)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? parts[1] : null;
    }

    private static async Task<string> ReadBodyAsync(HttpListenerRequest req)
    {
        using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
        return await reader.ReadToEndAsync();
    }

    private static bool TryParseRgb(string json, out RgbColor color)
    {
        color = default;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("r", out var r) || !root.TryGetProperty("g", out var g) || !root.TryGetProperty("b", out var b))
                return false;

            color = new RgbColor((byte)r.GetInt32(), (byte)g.GetInt32(), (byte)b.GetInt32());
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task WriteJsonAsync(HttpListenerResponse res, object payload, int statusCode = 200)
    {
        var json = JsonSerializer.Serialize(payload);
        var bytes = Encoding.UTF8.GetBytes(json);

        res.StatusCode = statusCode;
        res.ContentType = "application/json";
        res.ContentLength64 = bytes.Length;
        await res.OutputStream.WriteAsync(bytes);
    }

    private static Task WriteErrorAsync(HttpListenerResponse res, int statusCode, string message)
        => WriteJsonAsync(res, new { error = message }, statusCode);

    public void Dispose()
    {
        Stop();
        _listener?.Close();
        _cts?.Dispose();
    }
}
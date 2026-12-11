using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoreAccounting.Infrastructure.Services;

public sealed class GeminiAccountTranslationService(
    IConfiguration config,
    ILogger<GeminiAccountTranslationService> logger) : IAccountTranslationService
{
    private const int MaxCacheEntries = 2000;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.OrdinalIgnoreCase);

    public static string BuildGeminiApiUrl(string model)
    {
        var safeModel = string.IsNullOrWhiteSpace(model) ? "gemini-3.5-flash-lite" : model.Trim();
        return $"https://generativelanguage.googleapis.com/v1beta/models/{safeModel}:generateContent";
    }

    public static string BuildVertexExpressUrl(string model)
    {
        var safeModel = string.IsNullOrWhiteSpace(model) ? "gemini-3.5-flash-lite" : model.Trim();
        return $"https://aiplatform.googleapis.com/v1/publishers/google/models/{safeModel}:generateContent";
    }

    public async Task<AccountTranslateResult> TranslateSingleAsync(
        string nameId,
        string? accountTypeNameId,
        string? accountTypeNameZh,
        CancellationToken ct)
    {
        var trimmed = nameId.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return new AccountTranslateResult(false, string.Empty, "Nama akun (ID) wajib diisi terlebih dahulu.");

        var cacheKey = $"{accountTypeNameId ?? ""}|{trimmed}";
        if (_cache.TryGetValue(cacheKey, out var cachedZh))
            return new AccountTranslateResult(true, cachedZh, null);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            return new AccountTranslateResult(false, string.Empty, "GEMINI_API_KEY belum dikonfigurasi di server (.env).");

        var prompt =
            $"Translate this Indonesian accounting Chart of Accounts name into official Chinese GAAP (企业会计准则) Simplified Chinese.\n" +
            $"Account Name (ID): {trimmed}\n" +
            $"Account Category: {accountTypeNameId ?? "General"} ({accountTypeNameZh ?? ""})\n" +
            $"Rules: Reply with ONLY the concise Simplified Chinese account name. No quotes, no markdown, no explanation. Preserve bank/branch/project proper nouns if present.";

        var text = await CallGeminiAsync(apiKey, ResolveModel(), prompt, ct);
        var cleaned = CleanSingleLine(text);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return new AccountTranslateResult(
                false,
                string.Empty,
                "Gagal menghubungi layanan AI Gemini. Periksa API key atau koneksi internet server, atau isi manual.");
        }

        StoreCache(cacheKey, cleaned);
        return new AccountTranslateResult(true, cleaned, null);
    }

    private string? ResolveApiKey() =>
        config["Ai:ApiKey"] ?? config["GEMINI_API_KEY"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");

    private string ResolveModel() =>
        config["Ai:Model"] ?? config["GEMINI_MODEL"] ?? Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? "gemini-3.5-flash-lite";

    private async Task<string?> CallGeminiAsync(string apiKey, string model, string prompt, CancellationToken ct)
    {
        var customBase = config["Ai:BaseUrl"];
        var primaryUrl = !string.IsNullOrWhiteSpace(customBase) ? customBase.Trim() : BuildGeminiApiUrl(model);

        var (text, status) = await SendGenerateContentAsync(primaryUrl, apiKey, prompt, ct);
        if (!string.IsNullOrWhiteSpace(text))
            return text;

        if (string.IsNullOrWhiteSpace(customBase) &&
            apiKey.StartsWith("AQ.", StringComparison.Ordinal) &&
            status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            var (vertexText, _) = await SendGenerateContentAsync(BuildVertexExpressUrl(model), apiKey, prompt, ct);
            return vertexText;
        }

        return null;
    }

    private async Task<(string? Text, HttpStatusCode? Status)> SendGenerateContentAsync(
        string url, string apiKey, string prompt, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
            req.Content = JsonContent.Create(new
            {
                contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
                generationConfig = new { temperature = 0.1, maxOutputTokens = 256 }
            });

            using var resp = await Http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var errBody = await resp.Content.ReadAsStringAsync(ct);
                var snippet = errBody.Length > 300 ? errBody[..300] : errBody;
                logger.LogWarning("Gemini translation request to {Host} returned HTTP {StatusCode}: {Body}",
                    new Uri(url).Host, (int)resp.StatusCode, snippet);
                return (null, resp.StatusCode);
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
            {
                var first = cands[0];
                if (first.TryGetProperty("content", out var content) &&
                    content.TryGetProperty("parts", out var parts) &&
                    parts.GetArrayLength() > 0)
                {
                    string? fallbackText = null;
                    foreach (var part in parts.EnumerateArray())
                    {
                        if (!part.TryGetProperty("text", out var txt)) continue;
                        var val = txt.GetString();
                        if (string.IsNullOrWhiteSpace(val)) continue;
                        var isThought = part.TryGetProperty("thought", out var th) && th.ValueKind == JsonValueKind.True;
                        if (!isThought) return (val, resp.StatusCode);
                        fallbackText = val;
                    }
                    return (fallbackText, resp.StatusCode);
                }
            }

            return (null, resp.StatusCode);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Gemini translation request to {Host} failed.", new Uri(url).Host);
            return (null, null);
        }
    }

    private void StoreCache(string key, string value)
    {
        if (_cache.Count >= MaxCacheEntries) _cache.Clear();
        _cache[key] = value;
    }

    private static string CleanSingleLine(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return raw.Replace("\r", "").Replace("\n", " ").Trim().Trim('"', '\'', '`');
    }
}

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Airbox;

/// <summary>
/// The Airbox API client. Make it with your API key, then call its resources: <c>client.Messages.SendAsync(...)</c>.
/// </summary>
public sealed class AirboxClient : IDisposable
{
    /// <summary>The production API. <c>AIRBOX_BASE_URL</c> in the environment points the client elsewhere.</summary>
    public const string DefaultBaseUrl = "https://crm.fintelligence.kz/api/v1";

    /// <summary>The SDK's version, sent in the user agent.</summary>
    public const string Version = "0.1.0";

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private readonly string _apiKey;
    private readonly string _baseUrl;

    /// <summary>Messages: send one, or read one back with its status.</summary>
    public Messages Messages { get; }

    /// <param name="apiKey">A test key sends to the simulator, a live key to your connected channels.</param>
    /// <param name="baseUrl">Another API address, such as a staging one.</param>
    /// <param name="httpClient">Your own <see cref="HttpClient"/>, for example from <c>IHttpClientFactory</c>.</param>
    public AirboxClient(string? apiKey, string? baseUrl = null, HttpClient? httpClient = null)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new ArgumentException("An API key is required.", nameof(apiKey));
        }

        _apiKey = apiKey;
        _baseUrl = (baseUrl ?? Environment.GetEnvironmentVariable("AIRBOX_BASE_URL") ?? DefaultBaseUrl).TrimEnd('/');
        _ownsHttp = httpClient is null;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        Messages = new Messages(this);
    }

    internal async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, string? idempotencyKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, _baseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd("airbox-dotnet/" + Version);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        }

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var status = (int)response.StatusCode;
        JsonElement data = default;

        if (raw.Length > 0)
        {
            try
            {
                using var document = JsonDocument.Parse(raw);
                data = document.RootElement.Clone();
            }
            catch (JsonException) when (!response.IsSuccessStatusCode)
            {
                // A refusal that is not JSON still becomes an AirboxException below.
            }
            catch (JsonException)
            {
                throw new AirboxException("invalid_response", "The API did not answer with JSON.", status, null);
            }
        }

        if (response.IsSuccessStatusCode)
        {
            return data;
        }

        var code = "http_" + status;
        var message = "The request failed.";
        string? requestId = null;

        if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
        {
            code = Read(error, "code") ?? code;
            message = Read(error, "message") ?? message;
            requestId = Read(error, "request_id");
        }

        throw new AirboxException(code, message, status, requestId);
    }

    private static string? Read(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Disposes the inner <see cref="HttpClient"/> when the client made it.</summary>
    public void Dispose()
    {
        if (_ownsHttp)
        {
            _http.Dispose();
        }
    }
}

/// <summary>Messages: send one to a customer on WhatsApp or Instagram, and read one back with its status.</summary>
public sealed class Messages
{
    private readonly AirboxClient _client;

    internal Messages(AirboxClient client) => _client = client;

    /// <summary>Sends a text, a template, an image or a voice message.</summary>
    public Task<JsonElement> SendAsync(SendMessageRequest message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Post, "/messages", message, options?.IdempotencyKey, cancellationToken);

    /// <summary>A message by its id, with its current status.</summary>
    public Task<JsonElement> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Get, "/messages/" + Uri.EscapeDataString(id), null, null, cancellationToken);
}

/// <summary>A request the API refused, or one that never reached it.</summary>
public sealed class AirboxException : Exception
{
    /// <summary>The API's own code, such as <c>outside_window</c>.</summary>
    public string Code { get; }

    /// <summary>The HTTP status, 0 when no answer came.</summary>
    public int Status { get; }

    /// <summary>What to quote to support.</summary>
    public string? RequestId { get; }

    /// <summary>Makes the exception from the API's answer.</summary>
    public AirboxException(string code, string message, int status, string? requestId)
        : base(requestId is null ? $"{code}: {message}" : $"{code}: {message} ({requestId})")
    {
        Code = code;
        Status = status;
        RequestId = requestId;
    }
}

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
    public const string DefaultBaseUrl = "https://api.airboxhq.dev/v1";

    /// <summary>The SDK's version, sent in the user agent.</summary>
    public const string Version = "0.10.0";

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private readonly string _apiKey;
    private readonly string _baseUrl;

    /// <summary>Messages: send one, or read one back with its status.</summary>
    public Messages Messages { get; }

    /// <summary>Templates: list the approved ones and send one.</summary>
    public Templates Templates { get; }

    /// <summary>Media: upload a file to send by its id, or download one.</summary>
    public MediaResource Media { get; }

    /// <summary>Contacts: record or withdraw a customer's consent.</summary>
    public Contacts Contacts { get; }

    /// <summary>Channels: your connected channels with their status, limits and rules.</summary>
    public Channels Channels { get; }

    /// <summary>Test: write to your workspace as a made-up customer. A test key only.</summary>
    public TestResource Test { get; }

    /// <summary>Connect link: the page where a client connects its WhatsApp number and Instagram account. A live key only.</summary>
    public ConnectLinkResource ConnectLink { get; }

    /// <summary>Workspace: the workspace this key belongs to, and what is left to go live.</summary>
    public WorkspaceResource Workspace { get; }

    /// <summary>Webhooks: verify the events Airbox sends to your webhook address. It needs no API key, see <see cref="Airbox.Webhooks"/>.</summary>
    public WebhooksResource Webhooks { get; }

    /// <param name="apiKey">A test key sends to the simulator, a live key to your connected channels.</param>
    /// <param name="baseUrl">Another API address, such as a staging one.</param>
    /// <param name="httpClient">Your own <see cref="HttpClient"/>, for example from <c>IHttpClientFactory</c>.</param>
    public AirboxClient(string? apiKey, string? baseUrl = null, HttpClient? httpClient = null)
        : this(apiKey, baseUrl, httpClient, false)
    {
    }

    internal AirboxClient(string? apiKey, string? baseUrl, HttpClient? httpClient, bool accountKey)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new ArgumentException("An API key is required.", nameof(apiKey));
        }

        if (!accountKey && apiKey.StartsWith("abx_acct_", StringComparison.Ordinal))
        {
            throw new ArgumentException("This is an account key (abx_acct_). Use AirboxAccountClient for an account key, and AirboxClient for a workspace key.", nameof(apiKey));
        }

        _apiKey = apiKey;
        _baseUrl = (baseUrl ?? Environment.GetEnvironmentVariable("AIRBOX_BASE_URL") ?? DefaultBaseUrl).TrimEnd('/');
        _ownsHttp = httpClient is null;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        Messages = new Messages(this);
        Templates = new Templates(this);
        Media = new MediaResource(this);
        Contacts = new Contacts(this);
        Channels = new Channels(this);
        Test = new TestResource(this);
        ConnectLink = new ConnectLinkResource(this);
        Workspace = new WorkspaceResource(this);
        Webhooks = new WebhooksResource();
    }

    internal async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, string? idempotencyKey, CancellationToken cancellationToken)
    {
        HttpContent? content = body switch
        {
            null => null,
            HttpContent raw => raw,
            _ => JsonContent.Create(body, body.GetType(), options: Json),
        };
        var (answer, status) = await RequestAsync(method, path, content, "application/json", idempotencyKey, cancellationToken).ConfigureAwait(false);

        if (answer.Length == 0)
        {
            return default;
        }

        try
        {
            using var document = JsonDocument.Parse(answer);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new AirboxException("invalid_response", "The API did not answer with JSON.", status, null);
        }
    }

    internal async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, string? idempotencyKey, CancellationToken cancellationToken)
    {
        var data = await SendAsync(method, path, body, idempotencyKey, cancellationToken).ConfigureAwait(false);
        return Decode<T>(data);
    }

    internal async Task<IReadOnlyList<T>> ListAsync<T>(string path, CancellationToken cancellationToken)
    {
        var data = await SendAsync(HttpMethod.Get, path, null, null, cancellationToken).ConfigureAwait(false);

        if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("data", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            return Decode<List<T>>(items);
        }

        throw new AirboxException("invalid_response", "The API answer has no data list.", 200, null);
    }

    private static T Decode<T>(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Undefined || data.ValueKind == JsonValueKind.Null)
        {
            throw new AirboxException("invalid_response", "The API answered with no content.", 200, null);
        }

        try
        {
            return data.Deserialize<T>(Json) ?? throw new AirboxException("invalid_response", "The API answered with no content.", 200, null);
        }
        catch (JsonException)
        {
            throw new AirboxException("invalid_response", "The API answer has an unexpected shape.", 200, null);
        }
    }

    /// <summary>Sends one request and returns the answer's bytes. A non-2xx answer throws <see cref="AirboxException"/>.</summary>
    internal async Task<(byte[] Body, int Status)> RequestAsync(HttpMethod method, string path, HttpContent? content, string accept, string? idempotencyKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, _baseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        request.Headers.UserAgent.ParseAdd("airbox-dotnet/" + Version);
        request.Content = content;

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var raw = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        var status = (int)response.StatusCode;

        if (response.IsSuccessStatusCode)
        {
            return (raw, status);
        }

        var code = "http_" + status;
        var message = "The request failed.";
        string? requestId = null;

        if (raw.Length > 0)
        {
            try
            {
                using var document = JsonDocument.Parse(raw);
                var data = document.RootElement;

                if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                {
                    code = Read(error, "code") ?? code;
                    message = Read(error, "message") ?? message;
                    requestId = Read(error, "request_id");
                }
            }
            catch (JsonException)
            {
                // A refusal that is not JSON still becomes an AirboxException below.
            }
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

    /// <summary>Sends any message, the body as the API takes it.</summary>
    public Task<JsonElement> SendAsync(SendMessageRequest message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Post, "/messages", message, options?.IdempotencyKey, cancellationToken);

    /// <summary>A message by its id, with its current status.</summary>
    public Task<JsonElement> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Get, "/messages/" + Uri.EscapeDataString(id), null, null, cancellationToken);

    /// <summary>Sends a text. An empty channel means <c>auto</c>, the channel the customer last wrote on.</summary>
    public Task<JsonElement> SendTextAsync(SendTextParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "text",
            Text = new Text { Body = message.Body },
        }, options, cancellationToken);

    /// <summary>Sends an image by <c>Url</c> or <c>MediaId</c>, with an optional caption.</summary>
    public Task<JsonElement> SendImageAsync(SendImageParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "image",
            Image = new Image { Url = message.Url, MediaId = message.MediaId, Caption = message.Caption },
        }, options, cancellationToken);

    /// <summary>Sends a video by <c>Url</c> or <c>MediaId</c>, with an optional caption.</summary>
    public Task<JsonElement> SendVideoAsync(SendVideoParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "video",
            Video = new Image { Url = message.Url, MediaId = message.MediaId, Caption = message.Caption },
        }, options, cancellationToken);

    /// <summary>Sends an audio file by <c>Url</c> or <c>MediaId</c>.</summary>
    public Task<JsonElement> SendAudioAsync(SendAudioParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "audio",
            Audio = new Voice { Url = message.Url, MediaId = message.MediaId },
        }, options, cancellationToken);

    /// <summary>Sends a voice message by <c>Url</c> or <c>MediaId</c>.</summary>
    public Task<JsonElement> SendVoiceAsync(SendVoiceParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "voice",
            Voice = new Voice { Url = message.Url, MediaId = message.MediaId },
        }, options, cancellationToken);

    /// <summary>Sends a document by <c>Url</c> or <c>MediaId</c>, with the <c>Filename</c> the customer sees and an optional caption.</summary>
    public Task<JsonElement> SendDocumentAsync(SendDocumentParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "document",
            Document = new Document { Url = message.Url, MediaId = message.MediaId, Filename = message.Filename, Caption = message.Caption },
        }, options, cancellationToken);

    /// <summary>Sends a text with 1 to 3 reply buttons. A tap comes back in <c>message.received</c> as <c>button_reply</c>.</summary>
    public Task<JsonElement> SendButtonsAsync(SendButtonsParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "buttons",
            Buttons = new Buttons { Header = message.Header, Body = message.Body, Footer = message.Footer, Options = message.Options },
        }, options, cancellationToken);

    /// <summary>Sends a list that opens from its <c>Button</c>, up to 10 rows in all. A choice comes back as <c>list_reply</c>. WhatsApp only.</summary>
    public Task<JsonElement> SendListAsync(SendListParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "list",
            List = new ListMessage { Header = message.Header, Body = message.Body, Footer = message.Footer, Button = message.Button, Sections = message.Sections },
        }, options, cancellationToken);

    /// <summary>Sends a point on the map, with an optional name and address. WhatsApp only.</summary>
    public Task<JsonElement> SendLocationAsync(SendLocationParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        SendAsync(new SendMessageRequest
        {
            To = message.To,
            Channel = Resolve(message.Channel, "auto"),
            Type = "location",
            Location = new Location { Latitude = message.Latitude, Longitude = message.Longitude, Name = message.Name, Address = message.Address },
        }, options, cancellationToken);

    internal static string Resolve(string? value, string fallback) => string.IsNullOrEmpty(value) ? fallback : value;
}

/// <summary>Templates: list the approved WhatsApp templates and send one.</summary>
public sealed class Templates
{
    private readonly AirboxClient _client;

    internal Templates(AirboxClient client) => _client = client;

    /// <summary>The approved templates.</summary>
    public Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken = default) =>
        _client.ListAsync<Template>("/templates", cancellationToken);

    /// <summary>Sends the template called <paramref name="name"/>. An empty channel means <c>whatsapp</c>.</summary>
    public Task<JsonElement> SendAsync(string name, SendTemplateParams message, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Post, "/messages", new TemplateBody
        {
            To = message.To,
            Channel = Messages.Resolve(message.Channel, "whatsapp"),
            Type = "template",
            Template = new TemplateContent { Name = name, Language = message.Language, Parameters = message.Parameters },
        }, options?.IdempotencyKey, cancellationToken);

    private sealed class TemplateBody
    {
        public string? To { get; set; }
        public string? Channel { get; set; }
        public string? Type { get; set; }
        public TemplateContent? Template { get; set; }
    }

    private sealed class TemplateContent
    {
        public string? Name { get; set; }
        public string? Language { get; set; }
        public object? Parameters { get; set; }
    }
}

/// <summary>Media: upload a file to send by its id, and download one.</summary>
public sealed class MediaResource
{
    private readonly AirboxClient _client;

    internal MediaResource(AirboxClient client) => _client = client;

    /// <summary>Uploads the bytes. An empty channel means <c>whatsapp</c>, a missing file name <c>file</c>.</summary>
    public Task<Media> UploadAsync(byte[] file, UploadParams? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        options ??= new UploadParams();
        var part = new ByteArrayContent(file);
        part.Headers.ContentType = MediaTypeHeaderValue.Parse(string.IsNullOrEmpty(options.ContentType) ? "application/octet-stream" : options.ContentType);

        var form = new MultipartFormDataContent();
        form.Add(part, "file", string.IsNullOrEmpty(options.FileName) ? "file" : options.FileName);
        form.Add(new StringContent(Messages.Resolve(options.Channel, "whatsapp")), "channel");

        return _client.SendAsync<Media>(HttpMethod.Post, "/media", form, null, cancellationToken);
    }

    /// <summary>Uploads what the stream holds. The stream stays open and yours to dispose.</summary>
    public async Task<Media> UploadAsync(Stream file, UploadParams? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        return await UploadAsync(buffer.ToArray(), options, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The bytes of the file with this id.</summary>
    public async Task<byte[]> DownloadAsync(string id, CancellationToken cancellationToken = default)
    {
        var (body, _) = await _client.RequestAsync(HttpMethod.Get, "/media/" + Uri.EscapeDataString(id), null, "*/*", null, cancellationToken).ConfigureAwait(false);
        return body;
    }
}

/// <summary>Contacts: your customers, their conversations, and whether they agreed to be written to.</summary>
public sealed class Contacts
{
    private readonly AirboxClient _client;

    internal Contacts(AirboxClient client) => _client = client;

    /// <summary>A page of the contacts your key's mode has dealt with, newest first. Filter by phone, page with <c>Limit</c> and <c>After</c>.</summary>
    public Task<Page<Contact>> ListAsync(ListContactsParams? query = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Page<Contact>>(HttpMethod.Get, "/contacts" + Query(("phone", query?.Phone), ("limit", Number(query?.Limit)), ("after", query?.After)), null, null, cancellationToken);

    /// <summary>A contact by its id.</summary>
    public Task<Contact> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Contact>(HttpMethod.Get, "/contacts/" + Uri.EscapeDataString(id), null, null, cancellationToken);

    /// <summary>A page of the conversation with a contact, both ways and newest first. Page with <c>Limit</c> and <c>After</c>, the id of the last message.</summary>
    public Task<Page<ConversationMessage>> ListMessagesAsync(string id, ListMessagesParams? query = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Page<ConversationMessage>>(HttpMethod.Get, "/contacts/" + Uri.EscapeDataString(id) + "/messages" + Query(("limit", Number(query?.Limit)), ("after", query?.After)), null, null, cancellationToken);

    /// <summary>Records the customer's consent. The phone is in E.164, such as <c>+77011234567</c>.</summary>
    public Task<Consent> GrantConsentAsync(string phone, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Consent>(HttpMethod.Post, Path(phone), null, null, cancellationToken);

    /// <summary>Records that the customer withdrew consent.</summary>
    public Task<Consent> WithdrawConsentAsync(string phone, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Consent>(HttpMethod.Delete, Path(phone), null, null, cancellationToken);

    private static string Path(string phone) => "/contacts/" + Uri.EscapeDataString(phone) + "/consent";

    /// <summary>The query string of the values given, each encoded, so a <c>+</c> goes as <c>%2B</c>.</summary>
    private static string Query(params (string Name, string? Value)[] pairs)
    {
        var given = pairs.Where(pair => !string.IsNullOrEmpty(pair.Value)).Select(pair => pair.Name + "=" + Uri.EscapeDataString(pair.Value!)).ToList();

        return given.Count == 0 ? "" : "?" + string.Join("&", given);
    }

    private static string? Number(int? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Channels: your channels with their status, limits and rules.</summary>
public sealed class Channels
{
    private readonly AirboxClient _client;

    internal Channels(AirboxClient client) => _client = client;

    /// <summary>Your channels.</summary>
    public Task<IReadOnlyList<Channel>> ListAsync(CancellationToken cancellationToken = default) =>
        _client.ListAsync<Channel>("/channels", cancellationToken);
}

/// <summary>Connect link: one page where your client connects its WhatsApp number and Instagram account, and signs in at Meta, never at Airbox. A live key only.</summary>
public sealed class ConnectLinkResource
{
    private readonly AirboxClient _client;

    internal ConnectLinkResource(AirboxClient client) => _client = client;

    /// <summary>Makes the link and replaces the open one. It works for 7 days, once for each channel. A test key gets the <c>live_key_required</c> error. The same idempotency key with the same body within 24 hours returns the first link.</summary>
    public Task<ConnectLink> CreateAsync(ConnectLinkParams? link = null, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync<ConnectLink>(HttpMethod.Post, "/connect_link", link ?? new ConnectLinkParams(), options?.IdempotencyKey, cancellationToken);

    /// <summary>The open link.</summary>
    public Task<ConnectLink> GetAsync(CancellationToken cancellationToken = default) =>
        _client.SendAsync<ConnectLink>(HttpMethod.Get, "/connect_link", null, null, cancellationToken);

    /// <summary>Closes the open link. The API answers with nothing.</summary>
    public Task RevokeAsync(CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Delete, "/connect_link", null, null, cancellationToken);
}

/// <summary>Workspace: the workspace this key belongs to.</summary>
public sealed class WorkspaceResource
{
    private readonly AirboxClient _client;

    internal WorkspaceResource(AirboxClient client) => _client = client;

    /// <summary>The workspace's id and name, who claims it, whether it is live, and the steps left to go live.</summary>
    public Task<CurrentWorkspace> GetAsync(CancellationToken cancellationToken = default) =>
        _client.SendAsync<CurrentWorkspace>(HttpMethod.Get, "/workspace", null, null, cancellationToken);
}

/// <summary>Test: write to your workspace as a made-up customer.</summary>
public sealed class TestResource
{
    private readonly AirboxClient _client;

    internal TestResource(AirboxClient client) => _client = client;

    /// <summary>Writes a message as a customer. Only a test key may call it, otherwise the API answers <c>test_key_required</c>.</summary>
    public Task<InboundMessage> InboundAsync(InboundParams message, CancellationToken cancellationToken = default) =>
        _client.SendAsync<InboundMessage>(HttpMethod.Post, "/test/inbound", new InboundBody
        {
            From = message.From,
            Text = string.IsNullOrEmpty(message.Text) && !string.IsNullOrEmpty(message.Type) ? null : new Text { Body = message.Text },
            Name = message.Name,
            Type = message.Type,
            Caption = message.Caption,
            Location = message.Location,
            ButtonReply = message.ButtonReply,
            ListReply = message.ListReply,
            ReplyTo = message.ReplyTo,
        }, null, cancellationToken);

    /// <summary>Writes a reaction as a customer. Only a test key may call it.</summary>
    public Task<Reaction> ReactionAsync(ReactionParams reaction, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Reaction>(HttpMethod.Post, "/test/inbound", new ReactionBody
        {
            From = reaction.From,
            Type = "reaction",
            Reaction = new ReactionContent { MessageId = reaction.MessageId, Emoji = reaction.Emoji, Action = reaction.Action },
        }, null, cancellationToken);

    /// <summary>Writes an edit as a customer of a text they wrote. Only a test key may call it.</summary>
    public Task<Edit> EditAsync(EditParams edit, CancellationToken cancellationToken = default) =>
        _client.SendAsync<Edit>(HttpMethod.Post, "/test/inbound", new EditBody
        {
            From = edit.From,
            Type = "edit",
            Edit = new EditContent { MessageId = edit.MessageId, Text = edit.Text },
        }, null, cancellationToken);

    private sealed class InboundBody
    {
        public string? From { get; set; }
        public Text? Text { get; set; }
        public string? Name { get; set; }
        public string? Type { get; set; }
        public string? Caption { get; set; }
        public Location? Location { get; set; }
        public ButtonOption? ButtonReply { get; set; }
        public ListRow? ListReply { get; set; }
        public ReplyTo? ReplyTo { get; set; }
    }

    private sealed class ReactionBody
    {
        public string? From { get; set; }
        public string? Type { get; set; }
        public ReactionContent? Reaction { get; set; }
    }

    private sealed class ReactionContent
    {
        public string? MessageId { get; set; }
        public string? Emoji { get; set; }
        public string? Action { get; set; }
    }

    private sealed class EditBody
    {
        public string? From { get; set; }
        public string? Type { get; set; }
        public EditContent? Edit { get; set; }
    }

    private sealed class EditContent
    {
        public string? MessageId { get; set; }
        public string? Text { get; set; }
    }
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

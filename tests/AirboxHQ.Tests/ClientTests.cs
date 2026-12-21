using System.Net;
using System.Text;
using System.Text.Json;
using Airbox;
using Xunit;

namespace AirboxHQ.Tests;

public sealed class Recorded
{
    public HttpMethod Method { get; init; } = HttpMethod.Get;
    public string Url { get; init; } = "";
    public string Path { get; init; } = "";
    public Dictionary<string, string> Headers { get; init; } = new();
    public string? ContentType { get; init; }
    public byte[] Body { get; init; } = Array.Empty<byte>();
    public string Text => Encoding.UTF8.GetString(Body);
    public JsonElement Json => JsonDocument.Parse(Body).RootElement;
}

public sealed class FakeHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly byte[] _answer;
    private readonly string _answerType;

    public Recorded? Last { get; private set; }

    public FakeHandler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        : this(Encoding.UTF8.GetBytes(json), "application/json", status)
    {
    }

    public FakeHandler(byte[] answer, string answerType, HttpStatusCode status = HttpStatusCode.OK)
    {
        _answer = answer;
        _answerType = answerType;
        _status = status;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }

        var body = request.Content is null ? Array.Empty<byte>() : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        Last = new Recorded
        {
            Method = request.Method,
            Url = request.RequestUri!.AbsoluteUri,
            Path = request.RequestUri.AbsolutePath,
            Headers = headers,
            ContentType = request.Content?.Headers.ContentType?.ToString(),
            Body = body,
        };

        var response = new HttpResponseMessage(_status) { Content = new ByteArrayContent(_answer) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(_answerType);
        return response;
    }
}

public class ClientTests
{
    private static (AirboxClient Client, FakeHandler Handler) Make(FakeHandler handler) =>
        (new AirboxClient("key_test", "https://api.example/v1/", new HttpClient(handler)), handler);

    private const string SentAnswer = "{\"id\":\"m1\",\"status\":\"queued\"}";

    [Fact]
    public async Task SendKeepsTheBodyAsGivenAndSendsTheIdempotencyKey()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer, HttpStatusCode.Accepted));
        var data = await client.Messages.SendAsync(
            new SendMessageRequest { To = "+77011234567", Channel = "whatsapp", Type = "text", Text = new Text { Body = "Hi" } },
            new RequestOptions { IdempotencyKey = "order-1" });

        var last = handler.Last!;
        Assert.Equal(HttpMethod.Post, last.Method);
        Assert.Equal("/v1/messages", last.Path);
        Assert.Equal("Bearer key_test", last.Headers["Authorization"]);
        Assert.Equal("order-1", last.Headers["Idempotency-Key"]);
        Assert.Equal("airbox-dotnet/0.12.0", last.Headers["User-Agent"]);
        Assert.StartsWith("application/json", last.ContentType);
        Assert.Equal("{\"to\":\"+77011234567\",\"channel\":\"whatsapp\",\"type\":\"text\",\"text\":{\"body\":\"Hi\"}}", last.Text);
        Assert.Equal("m1", data.GetProperty("id").GetString());
    }

    [Fact]
    public async Task GetReadsAMessage()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"m1\",\"status\":\"read\"}"));
        var data = await client.Messages.GetAsync("m1");

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/messages/m1", handler.Last.Path);
        Assert.False(handler.Last.Headers.ContainsKey("Idempotency-Key"));
        Assert.Equal("read", data.GetProperty("status").GetString());
    }

    [Fact]
    public async Task SendTextDefaultsToAuto()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendTextAsync(new SendTextParams { To = "+77011234567", Body = "Hi" }, new RequestOptions { IdempotencyKey = "k1" });

        Assert.Equal("/v1/messages", handler.Last!.Path);
        Assert.Equal("k1", handler.Last.Headers["Idempotency-Key"]);
        Assert.Equal("{\"to\":\"+77011234567\",\"channel\":\"auto\",\"type\":\"text\",\"text\":{\"body\":\"Hi\"}}", handler.Last.Text);
    }

    [Fact]
    public async Task SendTextKeepsAGivenChannelAndTreatsEmptyAsAuto()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendTextAsync(new SendTextParams { To = "1", Body = "Hi", Channel = "instagram" });
        Assert.Equal("instagram", handler.Last!.Json.GetProperty("channel").GetString());

        await client.Messages.SendTextAsync(new SendTextParams { To = "1", Body = "Hi", Channel = "" });
        Assert.Equal("auto", handler.Last.Json.GetProperty("channel").GetString());
    }

    [Fact]
    public async Task SendImageByUrlWithCaptionLeavesNullsOut()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendImageAsync(new SendImageParams { To = "+77011234567", Url = "https://x/y.png", Caption = "Look" }, new RequestOptions { IdempotencyKey = "k2" });

        Assert.Equal("k2", handler.Last!.Headers["Idempotency-Key"]);
        Assert.Equal("{\"to\":\"+77011234567\",\"channel\":\"auto\",\"type\":\"image\",\"image\":{\"url\":\"https://x/y.png\",\"caption\":\"Look\"}}", handler.Last.Text);
    }

    [Fact]
    public async Task SendVideoByMediaIdUsesSnakeCase()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendVideoAsync(new SendVideoParams { To = "+77011234567", MediaId = "med1" });

        Assert.Equal("{\"to\":\"+77011234567\",\"channel\":\"auto\",\"type\":\"video\",\"video\":{\"media_id\":\"med1\"}}", handler.Last!.Text);
    }

    [Fact]
    public async Task SendAudioAndVoice()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendAudioAsync(new SendAudioParams { To = "1", Url = "https://x/a.mp3" });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"auto\",\"type\":\"audio\",\"audio\":{\"url\":\"https://x/a.mp3\"}}", handler.Last!.Text);

        await client.Messages.SendVoiceAsync(new SendVoiceParams { To = "1", MediaId = "m2", Channel = "whatsapp" });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"whatsapp\",\"type\":\"voice\",\"voice\":{\"media_id\":\"m2\"}}", handler.Last.Text);
    }

    [Fact]
    public async Task SendDocumentButtonsListAndLocationLeaveNullsOut()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Messages.SendDocumentAsync(new SendDocumentParams { To = "1", Url = "https://x/1042.pdf", Filename = "invoice-1042.pdf" });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"auto\",\"type\":\"document\",\"document\":{\"url\":\"https://x/1042.pdf\",\"filename\":\"invoice-1042.pdf\"}}", handler.Last!.Text);

        await client.Messages.SendButtonsAsync(new SendButtonsParams { To = "1", Body = "When?", Options = new List<ButtonOption> { new() { Id = "today", Title = "Today" } } });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"auto\",\"type\":\"buttons\",\"buttons\":{\"body\":\"When?\",\"options\":[{\"id\":\"today\",\"title\":\"Today\"}]}}", handler.Last.Text);

        await client.Messages.SendListAsync(new SendListParams
        {
            To = "1",
            Body = "When?",
            Button = "Pick",
            Sections = new List<ListSection> { new() { Title = "Today", Rows = new List<ListRow> { new() { Id = "today-18", Title = "18:00" } } } },
            Channel = "whatsapp",
        });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"whatsapp\",\"type\":\"list\",\"list\":{\"body\":\"When?\",\"button\":\"Pick\",\"sections\":[{\"title\":\"Today\",\"rows\":[{\"id\":\"today-18\",\"title\":\"18:00\"}]}]}}", handler.Last.Text);

        await client.Messages.SendLocationAsync(new SendLocationParams { To = "1", Latitude = 43.238949, Longitude = 76.889709, Name = "Pickup point" });
        Assert.Equal("{\"to\":\"1\",\"channel\":\"auto\",\"type\":\"location\",\"location\":{\"latitude\":43.238949,\"longitude\":76.889709,\"name\":\"Pickup point\"}}", handler.Last.Text);
    }

    [Fact]
    public async Task InboundTapIsSentAndReadBack()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"i2\",\"type\":\"button_reply\",\"button_reply\":{\"id\":\"today\",\"title\":\"Today\",\"reply_to\":\"m1\"}}"));
        var message = await client.Test.InboundAsync(new InboundParams { From = "1", Type = "button_reply", ButtonReply = new ButtonOption { Id = "today", Title = "Today" } });

        Assert.Equal("{\"from\":\"1\",\"type\":\"button_reply\",\"button_reply\":{\"id\":\"today\",\"title\":\"Today\"}}", handler.Last!.Text);
        Assert.Equal("m1", message.ButtonReply!.ReplyTo);
    }

    [Fact]
    public async Task TemplatesListReturnsTypedTemplates()
    {
        var (client, handler) = Make(new FakeHandler("{\"data\":[{\"name\":\"order_ready\",\"language\":\"ru\",\"category\":\"utility\",\"parameters\":[\"1\",\"2\"],\"body\":\"Hello {{1}}\",\"extra\":true}]}"));
        var templates = await client.Templates.ListAsync();

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/templates", handler.Last.Path);
        var template = Assert.Single(templates);
        Assert.Equal("order_ready", template.Name);
        Assert.Equal("ru", template.Language);
        Assert.Equal("utility", template.Category);
        Assert.Equal(new[] { "1", "2" }, template.Parameters);
        Assert.Equal("Hello {{1}}", template.Body);
    }

    [Fact]
    public async Task TemplatesSendWithAListDefaultsToWhatsApp()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Templates.SendAsync(
            "order_ready",
            new SendTemplateParams { To = "+77011234567", Language = "ru", Parameters = new List<string> { "Asel", "1042" } },
            new RequestOptions { IdempotencyKey = "k3" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/messages", handler.Last.Path);
        Assert.Equal("k3", handler.Last.Headers["Idempotency-Key"]);
        Assert.Equal("{\"to\":\"+77011234567\",\"channel\":\"whatsapp\",\"type\":\"template\",\"template\":{\"name\":\"order_ready\",\"language\":\"ru\",\"parameters\":[\"Asel\",\"1042\"]}}", handler.Last.Text);
    }

    [Fact]
    public async Task TemplatesSendWithADictionaryKeepsTheKeysAndLeavesParametersOutWhenNull()
    {
        var (client, handler) = Make(new FakeHandler(SentAnswer));
        await client.Templates.SendAsync(
            "order_ready",
            new SendTemplateParams { To = "1", Language = "ru", Parameters = new Dictionary<string, string> { ["customerName"] = "Asel" } });
        Assert.Equal("Asel", handler.Last!.Json.GetProperty("template").GetProperty("parameters").GetProperty("customerName").GetString());

        await client.Templates.SendAsync("plain", new SendTemplateParams { To = "1", Language = "ru" });
        Assert.False(handler.Last.Json.GetProperty("template").TryGetProperty("parameters", out _));
    }

    [Fact]
    public async Task MediaUploadSendsMultipartFromBytes()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"med1\",\"channel\":\"whatsapp\",\"mime_type\":\"image/png\",\"size\":3,\"expires_at\":\"2026-12-09T00:00:00+00:00\"}", HttpStatusCode.Created));
        var media = await client.Media.UploadAsync(new byte[] { 1, 2, 3 }, new UploadParams { FileName = "a.png", ContentType = "image/png" });

        var last = handler.Last!;
        Assert.Equal(HttpMethod.Post, last.Method);
        Assert.Equal("/v1/media", last.Path);
        Assert.StartsWith("multipart/form-data; boundary=", last.ContentType);
        var text = Encoding.Latin1.GetString(last.Body);
        Assert.Contains("name=file; filename=a.png", text);
        Assert.Contains("Content-Type: image/png", text);
        Assert.Contains("name=channel", text);
        Assert.Contains("\r\n\r\nwhatsapp\r\n", text);
        Assert.Contains("\u0001\u0002\u0003", text);
        Assert.Equal("med1", media.Id);
        Assert.Equal("image/png", media.MimeType);
        Assert.Equal(3, media.Size);
        Assert.Equal("whatsapp", media.Channel);
    }

    [Fact]
    public async Task MediaUploadFromAStreamUsesDefaults()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"med2\"}"));
        using var stream = new MemoryStream(new byte[] { 9, 8 });
        await client.Media.UploadAsync(stream, new UploadParams { Channel = "instagram" });

        var text = Encoding.Latin1.GetString(handler.Last!.Body);
        Assert.Contains("name=file; filename=file", text);
        Assert.Contains("Content-Type: application/octet-stream", text);
        Assert.Contains("\r\n\r\ninstagram\r\n", text);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task MediaDownloadReturnsBytesWithAnyAccept()
    {
        var bytes = new byte[] { 0, 255, 10, 13, 128 };
        var (client, handler) = Make(new FakeHandler(bytes, "image/png"));
        var data = await client.Media.DownloadAsync("med1");

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/media/med1", handler.Last.Path);
        Assert.Equal("*/*", handler.Last.Headers["Accept"]);
        Assert.Equal(bytes, data);
    }

    [Fact]
    public async Task MediaDownloadDecodesAnErrorStatus()
    {
        var (client, _) = Make(new FakeHandler("{\"error\":{\"code\":\"media_not_found\",\"message\":\"No such file.\",\"request_id\":\"req_9\"}}", HttpStatusCode.NotFound));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.Media.DownloadAsync("nope"));

        Assert.Equal("media_not_found", error.Code);
        Assert.Equal(404, error.Status);
        Assert.Equal("req_9", error.RequestId);
    }

    [Fact]
    public async Task GrantConsentEncodesThePlus()
    {
        var (client, handler) = Make(new FakeHandler("{\"phone\":\"+77011234567\",\"contact_id\":\"c1\",\"channel\":\"whatsapp\",\"granted\":true,\"recorded_at\":\"2026-12-02T10:00:00+00:00\"}"));
        var consent = await client.Contacts.GrantConsentAsync("+77011234567");

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("https://api.example/v1/contacts/%2B77011234567/consent", handler.Last.Url);
        Assert.Empty(handler.Last.Body);
        Assert.True(consent.Granted);
        Assert.Equal("c1", consent.ContactId);
        Assert.Equal("+77011234567", consent.Phone);
    }

    private const string ContactJson = "{\"id\":\"c1\",\"name\":\"Asel\",\"phone\":\"+77011234567\",\"instagram_id\":null,\"channel\":\"whatsapp\",\"free_text_until\":\"2026-12-05T10:00:00+00:00\",\"consent\":true,\"opted_out\":false,\"last_message_at\":\"2026-12-04T10:00:00+00:00\",\"created_at\":\"2026-12-01T10:00:00+00:00\"}";

    [Fact]
    public async Task ContactsListFindsOneByPhone()
    {
        var (client, handler) = Make(new FakeHandler("{\"data\":[" + ContactJson + "],\"has_more\":false}"));
        var page = await client.Contacts.ListAsync(new ListContactsParams { Phone = "+77011234567" });

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("https://api.example/v1/contacts?phone=%2B77011234567", handler.Last.Url);
        Assert.False(page.HasMore);
        var contact = Assert.Single(page.Data);
        Assert.Equal("c1", contact.Id);
        Assert.Equal("Asel", contact.Name);
        Assert.Equal("+77011234567", contact.Phone);
        Assert.Null(contact.InstagramId);
        Assert.Equal("whatsapp", contact.Channel);
        Assert.Equal("2026-12-05T10:00:00+00:00", contact.FreeTextUntil);
        Assert.True(contact.Consent);
        Assert.False(contact.OptedOut);
        Assert.Equal("2026-12-04T10:00:00+00:00", contact.LastMessageAt);
        Assert.Equal("2026-12-01T10:00:00+00:00", contact.CreatedAt);
    }

    [Fact]
    public async Task ContactsListPagesAndLeavesOutWhatIsNotGiven()
    {
        var (client, handler) = Make(new FakeHandler("{\"data\":[],\"has_more\":true}"));

        var page = await client.Contacts.ListAsync(new ListContactsParams { Limit = 2, After = "c1" });
        Assert.Equal("https://api.example/v1/contacts?limit=2&after=c1", handler.Last!.Url);
        Assert.True(page.HasMore);
        Assert.Empty(page.Data);

        await client.Contacts.ListAsync();
        Assert.Equal("https://api.example/v1/contacts", handler.Last!.Url);
    }

    [Fact]
    public async Task ContactsGetReadsOne()
    {
        var (client, handler) = Make(new FakeHandler(ContactJson));
        var contact = await client.Contacts.GetAsync("c1");

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/contacts/c1", handler.Last.Path);
        Assert.Equal("c1", contact.Id);
        Assert.True(contact.Consent);
    }

    [Fact]
    public async Task ContactsGetThrowsNotFound()
    {
        var (client, _) = Make(new FakeHandler("{\"error\":{\"code\":\"not_found\",\"message\":\"No such contact.\",\"request_id\":\"req_4\"}}", HttpStatusCode.NotFound));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.Contacts.GetAsync("c9"));

        Assert.Equal("not_found", error.Code);
        Assert.Equal(404, error.Status);
    }

    [Fact]
    public async Task ContactsListMessagesRunsBothWays()
    {
        var json = "{\"data\":[{\"direction\":\"outbound\",\"id\":\"m2\",\"contact_id\":\"c1\",\"to\":\"+77011234567\",\"channel\":\"whatsapp\",\"type\":\"text\",\"text\":{\"body\":\"Tomorrow\"},\"status\":\"read\",\"sent_by\":\"api\",\"created_at\":\"2026-12-04T10:01:00+00:00\",\"sent_at\":\"2026-12-04T10:01:01+00:00\",\"delivered_at\":\"2026-12-04T10:01:02+00:00\",\"read_at\":\"2026-12-04T10:02:00+00:00\",\"error\":null},{\"direction\":\"inbound\",\"id\":\"i1\",\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"name\":\"Asel\",\"channel\":\"whatsapp\",\"type\":\"voice\",\"voice\":{\"media_id\":\"med_1\"},\"received_at\":\"2026-12-04T10:00:00+00:00\",\"free_text_until\":\"2026-12-05T10:00:00+00:00\"}],\"has_more\":true}";
        var (client, handler) = Make(new FakeHandler(json));
        var page = await client.Contacts.ListMessagesAsync("c1", new ListMessagesParams { Limit = 50 });

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("https://api.example/v1/contacts/c1/messages?limit=50", handler.Last.Url);
        Assert.True(page.HasMore);
        Assert.Equal(new[] { "outbound", "inbound" }, page.Data.Select(message => message.Direction));

        var reply = page.Data[0];
        Assert.Equal("Tomorrow", reply.Text!.Body);
        Assert.Equal("read", reply.Status);
        Assert.Equal("+77011234567", reply.To);
        Assert.Equal("2026-12-04T10:02:00+00:00", reply.ReadAt);

        var voice = page.Data[1];
        Assert.Equal("Asel", voice.Name);
        Assert.Equal("2026-12-04T10:00:00+00:00", voice.ReceivedAt);
        Assert.Null(voice.Text);
        Assert.Equal("med_1", voice.Extra!["voice"].GetProperty("media_id").GetString());

        await client.Contacts.ListMessagesAsync("c1", new ListMessagesParams { After = "m2" });
        Assert.Equal("https://api.example/v1/contacts/c1/messages?after=m2", handler.Last!.Url);
    }

    [Fact]
    public async Task WithdrawConsentUsesDelete()
    {
        var (client, handler) = Make(new FakeHandler("{\"phone\":\"+77011234567\",\"granted\":false}"));
        var consent = await client.Contacts.WithdrawConsentAsync("+77011234567");

        Assert.Equal(HttpMethod.Delete, handler.Last!.Method);
        Assert.Equal("https://api.example/v1/contacts/%2B77011234567/consent", handler.Last.Url);
        Assert.False(consent.Granted);
    }

    [Fact]
    public async Task ChannelsListHealthHasNoFreeRepliesUntilMetaSendsThemAndNamesAnUnverifiedBusiness()
    {
        var json = "{\"data\":[{\"channel\":\"whatsapp\",\"status\":\"connected\",\"health\":{\"status\":\"limited\",\"reasons\":[{\"part\":\"business\",\"status\":\"limited\",\"cause\":\"business_not_verified\"}],\"name_status\":\"approved\",\"checked_at\":\"2026-12-08T10:00:00+05:00\",\"free_replies\":null}},{\"channel\":\"whatsapp\",\"status\":\"connected\",\"health\":{\"status\":\"available\",\"reasons\":[]}}]}";
        var (client, _) = Make(new FakeHandler(json));
        var channels = await client.Channels.ListAsync();

        Assert.Null(channels[0].Health!.FreeReplies);
        Assert.Null(channels[1].Health!.FreeReplies);
        Assert.Equal("business_not_verified", channels[0].Health!.Reasons![0].Cause);
    }

    [Fact]
    public async Task ChannelsListReturnsTypedChannels()
    {
        var json = "{\"data\":[{\"channel\":\"whatsapp\",\"status\":\"connected\",\"disconnect_reason\":null,\"sends_to\":\"whatsapp\",\"account\":{\"address\":\"+7 727\",\"name\":\"Zerno\",\"url\":\"https://wa.me/1\"},\"quality\":\"high\",\"limits\":{\"new_customers_per_day\":2000,\"new_customers_last_24h\":12,\"messages_per_second\":80},\"health\":{\"status\":\"blocked\",\"reasons\":[{\"part\":\"account\",\"status\":\"blocked\",\"cause\":\"payment_failed\"},{\"part\":\"business\",\"status\":\"limited\",\"cause\":null}],\"name_status\":\"approved\",\"checked_at\":\"2026-12-08T10:00:00+05:00\",\"free_replies\":{\"used\":812,\"limit\":1000,\"month\":\"2026-12\",\"runs_out_on\":\"2026-12-27\",\"as_of\":\"2026-12-21T08:00:00+05:00\"}},\"rules\":{\"free_text_window_hours\":24,\"templates\":true,\"receipts\":[\"delivered\",\"read\"]},\"alerts\":[],\"whatsapp\":{\"shared_with_phone_app\":false}},{\"channel\":\"instagram\",\"status\":\"disconnected\",\"disconnect_reason\":\"access_revoked\",\"quality\":null,\"account\":null,\"new_key\":1}]}";
        var (client, handler) = Make(new FakeHandler(json));
        var channels = await client.Channels.ListAsync();

        Assert.Equal("/v1/channels", handler.Last!.Path);
        Assert.Equal(2, channels.Count);
        var first = channels[0];
        Assert.Equal("whatsapp", first.Name);
        Assert.Equal("Zerno", first.Account!.Name);
        Assert.Equal("high", first.Quality);
        Assert.Equal(2000, first.Limits!.NewCustomersPerDay);
        Assert.Equal(80, first.Limits.MessagesPerSecond);
        Assert.Equal(24, first.Rules!.FreeTextWindowHours);
        Assert.True(first.Rules.Templates);
        Assert.Equal(new[] { "delivered", "read" }, first.Rules.Receipts);
        Assert.Empty(first.Alerts!);
        Assert.False(first.WhatsApp!.SharedWithPhoneApp);
        Assert.Equal(12, first.Limits.NewCustomersLast24h);
        Assert.Equal("blocked", first.Health!.Status);
        Assert.Equal(2, first.Health.Reasons!.Count);
        Assert.Equal("account", first.Health.Reasons[0].Part);
        Assert.Equal("payment_failed", first.Health.Reasons[0].Cause);
        Assert.Equal("limited", first.Health.Reasons[1].Status);
        Assert.Null(first.Health.Reasons[1].Cause);
        Assert.Equal("approved", first.Health.NameStatus);
        Assert.Equal(812, first.Health.FreeReplies!.Used);
        Assert.Equal(1000, first.Health.FreeReplies.Limit);
        Assert.Equal("2026-12", first.Health.FreeReplies.Month);
        Assert.Equal("2026-12-27", first.Health.FreeReplies.RunsOutOn);
        Assert.Equal("2026-12-21T08:00:00+05:00", first.Health.FreeReplies.AsOf);
        Assert.Null(channels[1].Health);
        Assert.Null(first.DisconnectReason);
        Assert.Equal("access_revoked", channels[1].DisconnectReason);
        Assert.Null(channels[1].Quality);
        Assert.Null(channels[1].Account);
    }

    [Fact]
    public async Task TestInboundSendsTheBodyAndReturnsTheMessage()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"i1\",\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"name\":\"Asel\",\"channel\":\"simulator\",\"type\":\"text\",\"text\":{\"body\":\"Hello\"},\"received_at\":\"2026-12-02T10:00:00+00:00\",\"free_text_until\":\"2026-12-03T10:00:00+00:00\"}", HttpStatusCode.Accepted));
        var message = await client.Test.InboundAsync(new InboundParams { From = "+77011234567", Text = "Hello", Name = "Asel" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/test/inbound", handler.Last.Path);
        Assert.Equal("{\"from\":\"+77011234567\",\"text\":{\"body\":\"Hello\"},\"name\":\"Asel\"}", handler.Last.Text);
        Assert.Equal("i1", message.Id);
        Assert.Equal("simulator", message.Channel);
        Assert.Equal("Hello", message.Text!.Body);
        Assert.Equal("2026-12-03T10:00:00+00:00", message.FreeTextUntil);
    }

    [Fact]
    public async Task ACustomerWithNoNumberIsReadAndAnsweredByUserId()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"i3\",\"contact_id\":\"c2\",\"from\":null,\"user_id\":\"KZ.13491208655302741918\",\"username\":\"asel\",\"name\":\"Asel\",\"channel\":\"simulator\",\"type\":\"text\",\"text\":{\"body\":\"Hello\"}}", HttpStatusCode.Accepted));
        var inbound = await client.Test.InboundAsync(new InboundParams { From = "KZ.13491208655302741918", Text = "Hello" });

        Assert.Equal("{\"from\":\"KZ.13491208655302741918\",\"text\":{\"body\":\"Hello\"}}", handler.Last!.Text);
        Assert.Null(inbound.From);
        Assert.Equal("KZ.13491208655302741918", inbound.UserId);
        Assert.Equal("asel", inbound.Username);

        var (sender, sent) = Make(new FakeHandler("{\"id\":\"m2\",\"to\":\"KZ.13491208655302741918\",\"user_id\":\"KZ.13491208655302741918\",\"username\":null,\"status\":\"queued\"}", HttpStatusCode.Accepted));
        var message = await sender.Messages.SendTextAsync(new SendTextParams { To = inbound.UserId, Body = "Hi" });

        Assert.Contains("\"to\":\"KZ.13491208655302741918\"", sent.Last!.Text);
        Assert.Equal("KZ.13491208655302741918", message.GetProperty("user_id").GetString());
        Assert.Equal(JsonValueKind.Null, message.GetProperty("username").ValueKind);
    }

    [Fact]
    public async Task AStoryReplyIsSentAndReadBack()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"i4\",\"type\":\"text\",\"text\":{\"body\":\"Nice\"},\"reply_to\":{\"type\":\"story\",\"id\":\"st1\",\"url\":null},\"edited_at\":\"2026-10-09T09:31:00+00:00\"}", HttpStatusCode.Accepted));
        var message = await client.Test.InboundAsync(new InboundParams { From = "1", Text = "Nice", ReplyTo = new ReplyTo { Type = "story", Id = "st1" } });

        Assert.Equal("{\"from\":\"1\",\"text\":{\"body\":\"Nice\"},\"reply_to\":{\"type\":\"story\",\"id\":\"st1\"}}", handler.Last!.Text);
        Assert.Equal("story", message.ReplyTo!.Type);
        Assert.Equal("st1", message.ReplyTo.Id);
        Assert.Null(message.ReplyTo.Url);
        Assert.Equal("2026-10-09T09:31:00+00:00", message.EditedAt);

        var (plain, _) = Make(new FakeHandler("{\"id\":\"i5\",\"reply_to\":null,\"edited_at\":null}"));
        var none = await plain.Test.InboundAsync(new InboundParams { From = "1", Text = "Hi" });
        Assert.Null(none.ReplyTo);
        Assert.Null(none.EditedAt);
    }

    [Fact]
    public async Task AConversationMessageCarriesReplyToAndEditedAt()
    {
        var (client, _) = Make(new FakeHandler("{\"data\":[{\"direction\":\"inbound\",\"id\":\"m1\",\"from\":\"ig1\",\"channel\":\"instagram\",\"type\":\"text\",\"reply_to\":{\"type\":\"story\",\"id\":\"st1\",\"url\":\"https://example.com/s\"},\"edited_at\":\"2026-10-09T09:31:00+00:00\"}],\"has_more\":false}"));
        var page = await client.Contacts.ListMessagesAsync("c1");

        var message = Assert.Single(page.Data);
        Assert.Equal("https://example.com/s", message.ReplyTo!.Url);
        Assert.Equal("2026-10-09T09:31:00+00:00", message.EditedAt);
    }

    [Fact]
    public async Task ATestReactionIsSentAndReadBack()
    {
        var (client, handler) = Make(new FakeHandler("{\"message_id\":\"m1\",\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"user_id\":null,\"username\":null,\"channel\":\"simulator\",\"emoji\":\"x\",\"action\":\"added\",\"reacted_at\":\"2026-10-09T09:30:00+00:00\"}", HttpStatusCode.Accepted));
        var reaction = await client.Test.ReactionAsync(new ReactionParams { From = "+77011234567", MessageId = "m1", Emoji = "x" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/test/inbound", handler.Last.Path);
        Assert.Equal("{\"from\":\"+77011234567\",\"type\":\"reaction\",\"reaction\":{\"message_id\":\"m1\",\"emoji\":\"x\"}}", handler.Last.Text);
        Assert.Equal("m1", reaction.MessageId);
        Assert.Equal("added", reaction.Action);
        Assert.Equal("simulator", reaction.Channel);
        Assert.Null(reaction.UserId);

        var (taker, taken) = Make(new FakeHandler("{\"message_id\":null,\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"user_id\":null,\"username\":null,\"channel\":\"simulator\",\"emoji\":\"\",\"action\":\"removed\",\"reacted_at\":\"2026-10-09T09:30:00+00:00\"}", HttpStatusCode.Accepted));
        var removed = await taker.Test.ReactionAsync(new ReactionParams { From = "+77011234567", MessageId = "m1", Action = "removed" });

        Assert.Equal("{\"from\":\"+77011234567\",\"type\":\"reaction\",\"reaction\":{\"message_id\":\"m1\",\"action\":\"removed\"}}", taken.Last!.Text);
        Assert.Null(removed.MessageId);
        Assert.Equal("removed", removed.Action);
        Assert.Equal("", removed.Emoji);
    }

    [Fact]
    public async Task ATestEditIsSentAndReadBack()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"m1\",\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"user_id\":null,\"username\":null,\"channel\":\"simulator\",\"text\":\"New\",\"edit_count\":2,\"edited_at\":\"2026-10-09T09:30:00+00:00\"}", HttpStatusCode.Accepted));
        var edit = await client.Test.EditAsync(new EditParams { From = "+77011234567", MessageId = "m1", Text = "New" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/test/inbound", handler.Last.Path);
        Assert.Equal("{\"from\":\"+77011234567\",\"type\":\"edit\",\"edit\":{\"message_id\":\"m1\",\"text\":\"New\"}}", handler.Last.Text);
        Assert.Equal("m1", edit.Id);
        Assert.Equal("New", edit.Text);
        Assert.Equal(2, edit.EditCount);
        Assert.Equal("2026-10-09T09:30:00+00:00", edit.EditedAt);
    }

    [Fact]
    public async Task AContactWithNoPhoneHasAUserId()
    {
        var (client, _) = Make(new FakeHandler("{\"id\":\"c2\",\"name\":\"Asel\",\"phone\":null,\"user_id\":\"KZ.13491208655302741918\",\"username\":\"asel\",\"instagram_id\":null,\"channel\":\"whatsapp\"}"));
        var contact = await client.Contacts.GetAsync("c2");

        Assert.Null(contact.Phone);
        Assert.Equal("KZ.13491208655302741918", contact.UserId);
        Assert.Equal("asel", contact.Username);
    }

    [Fact]
    public async Task TestInboundForAMediaTypeCanLeaveTextOut()
    {
        var (client, handler) = Make(new FakeHandler("{\"id\":\"i2\",\"text\":null,\"free_text_until\":null}"));
        var message = await client.Test.InboundAsync(new InboundParams { From = "1", Type = "image", Caption = "Look" });

        Assert.Equal("{\"from\":\"1\",\"type\":\"image\",\"caption\":\"Look\"}", handler.Last!.Text);
        Assert.Null(message.Text);
        Assert.Null(message.FreeTextUntil);
    }

    [Fact]
    public async Task AnErrorAnswerBecomesAnAirboxException()
    {
        var (client, _) = Make(new FakeHandler("{\"error\":{\"code\":\"outside_window\",\"message\":\"Use a template.\",\"request_id\":\"req_1\",\"message_id\":\"m9\"}}", HttpStatusCode.UnprocessableEntity));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.Messages.SendTextAsync(new SendTextParams { To = "1", Body = "Hi" }));

        Assert.Equal("outside_window", error.Code);
        Assert.Equal("Use a template.", error.Message.Split(": ")[1].Split(" (")[0]);
        Assert.Equal(422, error.Status);
        Assert.Equal("req_1", error.RequestId);
    }

    [Fact]
    public async Task AnErrorThatIsNotJsonStillThrows()
    {
        var (client, _) = Make(new FakeHandler("<html>bad gateway</html>", HttpStatusCode.BadGateway));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.Channels.ListAsync());

        Assert.Equal("http_502", error.Code);
        Assert.Equal(502, error.Status);
        Assert.Null(error.RequestId);
    }

    [Fact]
    public void ARequestWithoutAKeyIsRefused()
    {
        Assert.Throws<ArgumentException>(() => new AirboxClient(""));
    }
}

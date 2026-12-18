using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Airbox;
using Xunit;

namespace AirboxHQ.Tests;

public class WebhookTests
{
    private const string Secret = "whsec_YWlyYm94LXNkay10ZXN0LXNlY3JldC0zMi1ieXRlcyE=";
    private const string VectorBody = """{"type":"webhook.test","timestamp":"2026-10-09T09:30:00+00:00","workspace":{"id":"0199c5e2-0d4b-7e21-a3f6-8c2b1e7d9a40","name":"Smile Clinic"},"data":{"message":"Checking the webhook address. If this event arrived, everything is set up."}}""";
    private const string VectorSignature = "v1,6olGQmjZo1MmlZQTg8z4rjCca/jJazwp8JlQuAUA1ww=";

    private static string Sign(string id, string timestamp, string body)
    {
        var key = Convert.FromBase64String(Secret["whsec_".Length..]);

        return "v1," + Convert.ToBase64String(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{id}.{timestamp}.{body}")));
    }

    private static Dictionary<string, string> HeadersAt(string body, long offset)
    {
        var timestamp = (DateTimeOffset.UtcNow.ToUnixTimeSeconds() + offset).ToString();

        return new Dictionary<string, string>
        {
            ["webhook-id"] = "msg_1",
            ["webhook-timestamp"] = timestamp,
            ["webhook-signature"] = Sign("msg_1", timestamp, body),
        };
    }

    private static Dictionary<string, string> Headers(string body) => HeadersAt(body, 0);

    private static string Envelope(string type, string data) =>
        "{\"type\":\"" + type + "\",\"mode\":\"live\",\"timestamp\":\"2026-10-09T09:30:00+00:00\",\"workspace\":{\"id\":\"ws_1\",\"name\":\"Smile Clinic\"},\"data\":" + data + "}";

    private static string TestBody() => Envelope("webhook.test", "{\"message\":\"Hello\"}");

    [Fact]
    public void TheFixedVectorVerifies()
    {
        var headers = new Dictionary<string, string>
        {
            ["webhook-id"] = "msg_test_1",
            ["webhook-timestamp"] = "1760002200",
            ["webhook-signature"] = VectorSignature,
        };

        var verified = Webhooks.Verify(VectorBody, headers, Secret, TimeSpan.FromDays(365 * 100));

        var test = Assert.IsType<WebhookTestEvent>(verified);
        Assert.Equal("webhook.test", test.Type);
        Assert.False(string.IsNullOrEmpty(test.Data.Message));
        Assert.Equal("Smile Clinic", test.Workspace!.Name);
        Assert.Null(test.Mode);
        Assert.Equal("msg_test_1", test.Id);

        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(VectorBody, headers, Secret));
    }

    [Fact]
    public void EachEventParsesToItsType()
    {
        var message = "{\"id\":\"m1\",\"to\":\"+77011234567\",\"contact_id\":\"c1\",\"channel\":\"whatsapp\",\"type\":\"text\",\"text\":{\"body\":\"Hi\"},\"status\":\"refused\",\"error\":{\"code\":\"no_consent\",\"message\":\"No.\"},\"sent_by\":\"api\",\"created_at\":\"2026-10-09T09:30:00+00:00\",\"sent_at\":null,\"delivered_at\":null,\"read_at\":null}";
        var inbound = "{\"id\":\"m1\",\"contact_id\":\"c1\",\"from\":null,\"name\":null,\"channel\":\"whatsapp\",\"type\":\"voice\",\"voice\":{\"media_id\":\"med_1\",\"mime_type\":\"audio/ogg\",\"sha256\":null,\"expires_at\":null},\"received_at\":\"2026-10-09T09:30:00+00:00\",\"free_text_until\":null}";
        var channel = "{\"channel\":\"whatsapp\",\"status\":\"connected\",\"disconnect_reason\":null,\"sends_to\":\"whatsapp\",\"account\":{\"address\":\"+7 727 355 00 00\",\"name\":null,\"url\":null},\"quality\":\"high\",\"limits\":{\"new_customers_per_day\":2000,\"new_customers_last_24h\":140,\"messages_per_second\":80},\"rules\":{\"free_text_window_hours\":24,\"templates\":true,\"receipts\":[\"delivered\"]},\"alerts\":[]}";

        var body = Envelope("message.received", inbound);
        var received = Assert.IsType<MessageReceivedEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("2026-10-09T09:30:00+00:00", received.Timestamp);
        Assert.Equal(WebhookMode.Live, received.Mode);
        Assert.Equal("msg_1", received.Id);
        Assert.Equal("ws_1", received.Workspace!.Id);
        Assert.Equal("voice", received.Data.Type);
        Assert.Equal("med_1", received.Data.Voice!.MediaId);
        Assert.Null(received.Data.Voice.Sha256);

        body = Envelope("message.reaction", "{\"message_id\":null,\"contact_id\":\"c1\",\"from\":\"+77011234567\",\"user_id\":null,\"username\":null,\"channel\":\"whatsapp\",\"emoji\":\"x\",\"action\":\"added\",\"reacted_at\":\"2026-10-09T09:30:00+00:00\"}");
        var reaction = Assert.IsType<MessageReactionEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("message.reaction", reaction.Type);
        Assert.Equal("msg_1", reaction.Id);
        Assert.Equal(WebhookMode.Live, reaction.Mode);
        Assert.Equal("ws_1", reaction.Workspace!.Id);
        Assert.Null(reaction.Data.MessageId);
        Assert.Equal("x", reaction.Data.Emoji);
        Assert.Equal("added", reaction.Data.Action);

        body = Envelope("message.edited", "{\"id\":\"m1\",\"contact_id\":\"c1\",\"from\":null,\"user_id\":null,\"username\":null,\"channel\":\"instagram\",\"text\":\"New\",\"edit_count\":1,\"edited_at\":\"2026-10-09T09:30:00+00:00\"}");
        var edited = Assert.IsType<MessageEditedEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("message.edited", edited.Type);
        Assert.Equal("msg_1", edited.Id);
        Assert.Equal(WebhookMode.Live, edited.Mode);
        Assert.Equal("m1", edited.Data.Id);
        Assert.Equal("New", edited.Data.Text);
        Assert.Equal(1, edited.Data.EditCount);
        Assert.Null(edited.Data.From);

        body = Envelope("message.status", message);
        var status = Assert.IsType<MessageStatusEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("refused", status.Data.Status);
        Assert.Equal("no_consent", status.Data.Error!.Code);
        Assert.Equal("Hi", status.Data.Text!.Body);

        body = Envelope("message.refused", message);
        var refused = Assert.IsType<MessageRefusedEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("m1", refused.Data.Id);

        body = Envelope("channel.updated", channel);
        var updated = Assert.IsType<ChannelUpdatedEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("whatsapp", updated.Data.Name);
        Assert.Equal(80, updated.Data.Limits!.MessagesPerSecond);

        body = TestBody();
        var test = Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, Headers(body), Secret));
        Assert.Equal("Hello", test.Data.Message);
    }

    [Fact]
    public void AnUnknownTypeGivesTheGenericEvent()
    {
        var body = Envelope("template.approved", "{\"name\":\"order_ready\"}");

        var unknown = Assert.IsType<UnknownWebhookEvent>(Webhooks.Verify(body, Headers(body), Secret));

        Assert.Equal("template.approved", unknown.Type);
        Assert.Equal("msg_1", unknown.Id);
        Assert.Equal("order_ready", unknown.Data.GetProperty("name").GetString());
    }

    [Fact]
    public void ABytePayloadVerifiesToo()
    {
        var body = TestBody();

        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(Encoding.UTF8.GetBytes(body), Headers(body), Secret));
    }

    [Fact]
    public void AChangedBodyAWrongSecretAndANonJsonBodyAreRefused()
    {
        var body = TestBody();

        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body.Replace("Hello", "Hellp"), Headers(body), Secret));
        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, Headers(body), "whsec_b3RoZXItc2VjcmV0"));
        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify("not json", Headers("not json"), Secret));
    }

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public void ATimestampMoreThan300SecondsOffIsRefused(long offset)
    {
        var body = TestBody();

        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, HeadersAt(body, offset), Secret));
    }

    [Fact]
    public void TheToleranceCanChange()
    {
        var body = TestBody();

        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, HeadersAt(body, -290), Secret));
        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, HeadersAt(body, -600), Secret, TimeSpan.FromHours(1)));
    }

    [Theory]
    [InlineData("webhook-id")]
    [InlineData("webhook-timestamp")]
    [InlineData("webhook-signature")]
    public void MissingHeadersAreRefused(string name)
    {
        var body = TestBody();
        var headers = Headers(body);
        headers.Remove(name);

        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, headers, Secret));
        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, new Dictionary<string, string>(), Secret));
    }

    [Theory]
    [InlineData("17600x2200")]
    [InlineData("-1760002200")]
    [InlineData("1760002200.5")]
    public void ATimestampThatIsNotDigitsIsRefused(string timestamp)
    {
        var body = TestBody();
        var headers = Headers(body);
        headers["webhook-timestamp"] = timestamp;
        headers["webhook-signature"] = Sign("msg_1", timestamp, body);

        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, headers, Secret));
    }

    [Fact]
    public void OnlyV1SignaturesCount()
    {
        var body = TestBody();
        var headers = Headers(body);
        var signature = headers["webhook-signature"];

        headers["webhook-signature"] = "v2," + signature[3..];
        Assert.Throws<WebhookVerificationException>(() => Webhooks.Verify(body, headers, Secret));

        headers["webhook-signature"] = "v1,wrong " + signature;
        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, headers, Secret));

        headers["webhook-signature"] = "v2,other " + signature + " v1,AAAA";
        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, headers, Secret));
    }

    [Fact]
    public void HeaderNamesAreCaseInsensitive()
    {
        var body = TestBody();
        var headers = Headers(body).Select(h => KeyValuePair.Create(h.Key.ToUpperInvariant(), h.Value)).ToList();

        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, headers, Secret));
    }

    [Fact]
    public void ASecretWithoutThePrefixWorks()
    {
        var body = TestBody();

        Assert.IsType<WebhookTestEvent>(Webhooks.Verify(body, Headers(body), Secret["whsec_".Length..]));
    }

    [Fact]
    public void ABadOrMissingSecretIsAConfigurationError()
    {
        var body = TestBody();

        foreach (var secret in new[] { "whsec_", "whsec_!!not base64!!" })
        {
            var error = Assert.Throws<InvalidOperationException>(() => Webhooks.Verify(body, Headers(body), secret));
            Assert.Contains("whsec_", error.Message);
        }

        if (Environment.GetEnvironmentVariable("AIRBOX_WEBHOOK_SECRET") is null)
        {
            Assert.Throws<InvalidOperationException>(() => Webhooks.Verify(body, Headers(body)));
        }
    }

    [Fact]
    public void TheClientVerifiesToo()
    {
        var body = TestBody();
        using var client = new AirboxClient("key_test");

        Assert.IsType<WebhookTestEvent>(client.Webhooks.Verify(body, Headers(body), Secret));
    }
}

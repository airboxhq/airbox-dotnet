using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Airbox;

/// <summary>An event that is not from Airbox, or not fresh: a header is missing, the timestamp is stale, no signature matches or the body is not an event. Answer 400 on it.</summary>
public sealed class WebhookVerificationException : Exception
{
    /// <summary>Makes the exception with what was wrong.</summary>
    public WebhookVerificationException(string message)
        : base("Webhook verification failed: " + message)
    {
    }
}

/// <summary>The workspace an event belongs to.</summary>
public sealed class WebhookWorkspace
{
    /// <summary>The workspace's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The workspace's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

/// <summary>Whether an event is test or live.</summary>
public enum WebhookMode
{
    /// <summary>From the simulator, or the test event.</summary>
    Test,

    /// <summary>From a real channel.</summary>
    Live,
}

/// <summary>The data of a <c>webhook.test</c> event.</summary>
public sealed class WebhookTestData
{
    /// <summary>A line for a person.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

/// <summary>A verified event. Switch on its type to reach the typed <c>Data</c>.</summary>
public abstract record WebhookEvent
{
    /// <summary>The event's <c>webhook-id</c> header, the same on every retry, so skip an id you have handled.</summary>
    public string Id { get; init; } = "";

    /// <summary>What happened, such as <c>message.received</c>.</summary>
    public string Type { get; init; } = "";

    /// <summary><see cref="WebhookMode.Test"/> for the simulator and the test event, <see cref="WebhookMode.Live"/> for real channels, so one address can hear both. Null on events sent before 12 December 2026.</summary>
    public WebhookMode? Mode { get; init; }

    /// <summary>When the event happened.</summary>
    public string? Timestamp { get; init; }

    /// <summary>The workspace the event belongs to.</summary>
    public WebhookWorkspace? Workspace { get; init; }
}

/// <summary><c>message.received</c>: a customer wrote to you.</summary>
public sealed record MessageReceivedEvent : WebhookEvent
{
    /// <summary>The customer's message.</summary>
    public InboundMessage Data { get; init; } = new();
}

/// <summary><c>message.reaction</c>: a customer reacted to a message, or took the reaction back.</summary>
public sealed record MessageReactionEvent : WebhookEvent
{
    /// <summary>The reaction.</summary>
    public Reaction Data { get; init; } = new();
}

/// <summary><c>message.edited</c>: a customer edited a message.</summary>
public sealed record MessageEditedEvent : WebhookEvent
{
    /// <summary>The edit, with the new text.</summary>
    public Edit Data { get; init; } = new();
}

/// <summary><c>message.status</c>: a message you sent moved on, for example to <c>delivered</c>.</summary>
public sealed record MessageStatusEvent : WebhookEvent
{
    /// <summary>The message with its new status.</summary>
    public Message Data { get; init; } = new();
}

/// <summary><c>message.refused</c>: a message you sent was refused, and its <c>Error</c> says why.</summary>
public sealed record MessageRefusedEvent : WebhookEvent
{
    /// <summary>The refused message.</summary>
    public Message Data { get; init; } = new();
}

/// <summary><c>channel.updated</c>: a channel changed, for example it was disconnected.</summary>
public sealed record ChannelUpdatedEvent : WebhookEvent
{
    /// <summary>The channel as it is now.</summary>
    public Channel Data { get; init; } = new();
}

/// <summary><c>webhook.test</c>: sent when you test the address.</summary>
public sealed record WebhookTestEvent : WebhookEvent
{
    /// <summary>The test's line.</summary>
    public WebhookTestData Data { get; init; } = new();
}

/// <summary>An event of a type this SDK does not know yet, with its raw data. A new event never breaks a receiver.</summary>
public sealed record UnknownWebhookEvent : WebhookEvent
{
    /// <summary>The event's data as the API sent it.</summary>
    public JsonElement Data { get; init; }
}

/// <summary>Verifies the events Airbox sends to your webhook address. It needs no API key.</summary>
public static class Webhooks
{
    /// <summary>How far the <c>webhook-timestamp</c> may sit from your clock, in either direction.</summary>
    public static readonly TimeSpan DefaultTolerance = TimeSpan.FromSeconds(300);

    /// <summary>Checks the signature and the age of an event and returns it typed.</summary>
    /// <param name="payload">The raw request body exactly as received, never re-encoded JSON.</param>
    /// <param name="headers">The request's headers. Names are matched without regard to case.</param>
    /// <param name="secret">The signing secret that starts with <c>whsec_</c>. Null reads <c>AIRBOX_WEBHOOK_SECRET</c>.</param>
    /// <param name="tolerance">How far the timestamp may sit from now. The default is 5 minutes.</param>
    /// <exception cref="WebhookVerificationException">The event is refused. Answer 400.</exception>
    /// <exception cref="InvalidOperationException">The secret is missing or malformed. It is your setup, so answer 500.</exception>
    public static WebhookEvent Verify(string payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret = null, TimeSpan? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return Verify(Encoding.UTF8.GetBytes(payload), headers, secret, tolerance);
    }

    /// <inheritdoc cref="Verify(string, IEnumerable{KeyValuePair{string, string}}, string?, TimeSpan?)"/>
    public static WebhookEvent Verify(byte[] payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret = null, TimeSpan? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(headers);

        var key = Key(secret);
        var id = Header(headers, "webhook-id");
        var timestamp = Header(headers, "webhook-timestamp");
        var signatures = Header(headers, "webhook-signature");

        if (id.Length == 0 || timestamp.Length == 0 || signatures.Length == 0)
        {
            throw new WebhookVerificationException("missing webhook headers.");
        }

        if (!timestamp.All(char.IsAsciiDigit) || !long.TryParse(timestamp, out var sent))
        {
            throw new WebhookVerificationException("malformed webhook-timestamp.");
        }

        if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - sent) > (tolerance ?? DefaultTolerance).TotalSeconds)
        {
            throw new WebhookVerificationException("webhook-timestamp is outside the tolerance.");
        }

        var prefix = Encoding.UTF8.GetBytes($"{id}.{timestamp}.");
        var signed = new byte[prefix.Length + payload.Length];
        prefix.CopyTo(signed, 0);
        payload.CopyTo(signed, prefix.Length);
        var expected = HMACSHA256.HashData(key, signed);

        var matched = false;
        foreach (var candidate in signatures.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var comma = candidate.IndexOf(',');
            if (comma < 0 || candidate[..comma] != "v1")
            {
                continue;
            }

            try
            {
                if (CryptographicOperations.FixedTimeEquals(expected, Convert.FromBase64String(candidate[(comma + 1)..])))
                {
                    matched = true;
                }
            }
            catch (FormatException)
            {
            }
        }

        if (!matched)
        {
            throw new WebhookVerificationException("no signature matches.");
        }

        return Parse(payload) with { Id = id };
    }

    private static byte[] Key(string? secret)
    {
        secret = string.IsNullOrEmpty(secret) ? Environment.GetEnvironmentVariable("AIRBOX_WEBHOOK_SECRET") : secret;

        if (string.IsNullOrEmpty(secret))
        {
            throw new InvalidOperationException("Pass the signing secret of your webhook or set AIRBOX_WEBHOOK_SECRET, it starts with whsec_.");
        }

        try
        {
            var key = Convert.FromBase64String(secret.StartsWith("whsec_", StringComparison.Ordinal) ? secret[6..] : secret);
            if (key.Length > 0)
            {
                return key;
            }
        }
        catch (FormatException)
        {
        }

        throw new InvalidOperationException("The webhook secret is not a valid signing secret. Copy it again from the Airbox area, it starts with whsec_.");
    }

    private static string Header(IEnumerable<KeyValuePair<string, string>> headers, string name)
    {
        var values = headers
            .Where(h => string.Equals(h.Key, name, StringComparison.OrdinalIgnoreCase))
            .Select(h => h.Value?.Trim() ?? "")
            .Where(v => v.Length > 0);

        return string.Join(' ', values);
    }

    private static WebhookEvent Parse(byte[] payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String)
            {
                throw new WebhookVerificationException("the body is not an Airbox event.");
            }

            var type = typeElement.GetString()!;
            WebhookMode? mode = root.TryGetProperty("mode", out var m) && m.ValueKind == JsonValueKind.String
                ? m.GetString() switch { "test" => WebhookMode.Test, "live" => WebhookMode.Live, _ => null }
                : null;
            var timestamp = root.TryGetProperty("timestamp", out var at) && at.ValueKind == JsonValueKind.String ? at.GetString() : null;
            var workspace = root.TryGetProperty("workspace", out var w) && w.ValueKind == JsonValueKind.Object ? w.Deserialize<WebhookWorkspace>(AirboxClient.Json) : null;
            var data = root.TryGetProperty("data", out var d) ? d.Clone() : default;

            T Read<T>() where T : new() => data.ValueKind == JsonValueKind.Object ? data.Deserialize<T>(AirboxClient.Json) ?? new T() : new T();

            return type switch
            {
                "message.received" => new MessageReceivedEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<InboundMessage>() },
                "message.reaction" => new MessageReactionEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<Reaction>() },
                "message.edited" => new MessageEditedEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<Edit>() },
                "message.status" => new MessageStatusEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<Message>() },
                "message.refused" => new MessageRefusedEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<Message>() },
                "channel.updated" => new ChannelUpdatedEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<Channel>() },
                "webhook.test" => new WebhookTestEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = Read<WebhookTestData>() },
                _ => new UnknownWebhookEvent { Type = type, Mode = mode, Timestamp = timestamp, Workspace = workspace, Data = data },
            };
        }
        catch (JsonException)
        {
            throw new WebhookVerificationException("the body is not an Airbox event.");
        }
    }
}

/// <summary>The client's <c>Webhooks</c> accessor, the same as <see cref="Webhooks"/>.</summary>
public sealed class WebhooksResource
{
    internal WebhooksResource()
    {
    }

    /// <inheritdoc cref="Webhooks.Verify(string, IEnumerable{KeyValuePair{string, string}}, string?, TimeSpan?)"/>
    public WebhookEvent Verify(string payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret = null, TimeSpan? tolerance = null) =>
        Airbox.Webhooks.Verify(payload, headers, secret, tolerance);

    /// <inheritdoc cref="Webhooks.Verify(string, IEnumerable{KeyValuePair{string, string}}, string?, TimeSpan?)"/>
    public WebhookEvent Verify(byte[] payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret = null, TimeSpan? tolerance = null) =>
        Airbox.Webhooks.Verify(payload, headers, secret, tolerance);
}

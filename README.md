# Airbox .NET SDK

Send WhatsApp and Instagram messages with [Airbox](https://airboxhq.dev) from .NET: one REST API for both.

The [docs](https://airboxhq.dev/docs) cover the API, [this SDK's page](https://airboxhq.dev/docs/sdks/dotnet) shows every call in it with its endpoint, and [llms-full.txt](https://airboxhq.dev/llms-full.txt) gives a coding agent the whole API in one file.

## Install

```bash
dotnet add package AirboxHQ
```

.NET 8 or newer. No dependencies.

## Make the client

```csharp
using Airbox;

var client = new AirboxClient(Environment.GetEnvironmentVariable("AIRBOX_API_KEY"));
```

A test key sends to the simulator, so you can try every call before connecting a number. Pass your own `HttpClient` as the third argument if you want one from `IHttpClientFactory`. Every call is async and takes an optional `CancellationToken`.

## Messages

```csharp
var data = await client.Messages.SendTextAsync(
    new SendTextParams { To = "+77011234567", Body = "Your order is ready" },
    new RequestOptions { IdempotencyKey = "order-1042" });

Console.WriteLine(data);
```

The channel is `auto` unless you set `Channel`. That is the channel the customer last wrote on. The same key within 24 hours never sends twice.

`SendImageAsync` and `SendVideoAsync` take a `Url` or a `MediaId` and an optional `Caption`. `SendAudioAsync` and `SendVoiceAsync` take a `Url` or a `MediaId`. `SendDocumentAsync` takes the same, a `Filename` and a `Caption`. `SendButtonsAsync`, `SendListAsync` and `SendLocationAsync` send reply buttons, a list to choose from and a point on the map. A tap comes back in `message.received` as `ButtonReply`, with the message it answers in `ReplyTo`, and a choice in a list as `ListReply`. Lists and locations go on WhatsApp only.

```csharp
await client.Messages.SendImageAsync(new SendImageParams
{
    To = "+77011234567",
    Url = "https://example.com/receipt.png",
    Caption = "Your receipt",
});
```

`SendAsync` still takes a full `SendMessageRequest` if you want to build the body yourself. Read a message back with its status:

```csharp
var message = await client.Messages.GetAsync(data.GetProperty("id").GetString()!);
Console.WriteLine(message.GetProperty("status"));
```

## Templates

```csharp
IReadOnlyList<Template> templates = await client.Templates.ListAsync();

await client.Templates.SendAsync("order_ready", new SendTemplateParams
{
    To = "+77011234567",
    Language = "ru",
    Parameters = new List<string> { "Asel", "1042" },
});
```

`Parameters` is a list of strings for numbered placeholders, or a `Dictionary<string, string>` for named ones. The channel is `whatsapp` unless you set `Channel`. `SendAsync` takes `RequestOptions` with an idempotency key too.

## Media

```csharp
await using var file = File.OpenRead("receipt.png");
Media media = await client.Media.UploadAsync(file, new UploadParams { FileName = "receipt.png", ContentType = "image/png" });

await client.Messages.SendImageAsync(new SendImageParams { To = "+77011234567", MediaId = media.Id });

byte[] bytes = await client.Media.DownloadAsync(media.Id!);
```

`UploadAsync` also takes a `byte[]`. The file name defaults to `file`, the type to `application/octet-stream` and the channel to `whatsapp`.

## Contacts

```csharp
Page<Contact> found = await client.Contacts.ListAsync(new ListContactsParams { Phone = "+77011234567" });
Contact contact = await client.Contacts.GetAsync(found.Data[0].Id!);

Page<ConversationMessage> page = await client.Contacts.ListMessagesAsync(contact.Id!, new ListMessagesParams { Limit = 50 });
foreach (var message in page.Data)
{
    Console.WriteLine($"{message.Direction}: {message.Text?.Body}");
}
```

Lists come a page at a time, newest first. While `HasMore` is true, pass the last item's id as `After` for the next page.

```csharp
Consent consent = await client.Contacts.GrantConsentAsync("+77011234567");
await client.Contacts.WithdrawConsentAsync("+77011234567");
```

## Channels

On a WhatsApp number, `Health.FreeReplies` holds the month's free replies: `Used`, `Limit`, `Month`, `RunsOutOn` and `AsOf`. It is null until Meta has sent the month's figures.

```csharp
foreach (var channel in await client.Channels.ListAsync())
{
    Console.WriteLine($"{channel.Name}: {channel.Status}");
}
```

## Workspace

```csharp
var workspace = await client.Workspace.GetAsync();
Console.WriteLine($"{workspace.Workspace!.Name} live: {workspace.Live}");

foreach (var step in workspace.ToGoLive)
{
    Console.WriteLine($"{step.Step} by {step.By}: {(step.Done ? "done" : "open")}");
}
```

`GetAsync` answers `Workspace` (`Id` and `Name`), `ClaimBy`, `Live` and `ToGoLive`, the steps left to go live.

## Connect link

One page where your client connects its WhatsApp number and Instagram account, and signs in at Meta, never at Airbox.

```csharp
var link = await client.ConnectLink.CreateAsync(
    new ConnectLinkParams
    {
        Language = "en",
        Phone = new ConnectLinkPhone { DisplayName = "Takhet", Category = "RETAIL", Description = "Home goods" },
    },
    new RequestOptions { IdempotencyKey = "client-1042" });

Console.WriteLine($"{link.Url} until {link.ExpiresAt}");

link = await client.ConnectLink.GetAsync();
Console.WriteLine(string.Join(", ", link.ConnectedChannels));

await client.ConnectLink.RevokeAsync();
```

`CreateAsync` takes the body of `POST /v1/connect_link` and replaces the open link. It needs a live key, a test key gets the `live_key_required` error. The link works for 7 days, once for each channel, and `channel.updated` tells you when a channel connects. `Phone` takes `DisplayName`, `Category` and `Description` together. The same `IdempotencyKey` with the same body within 24 hours returns the first link. `RevokeAsync` answers with nothing.

## Account key

An account key (`abx_acct_`) works on the account's workspaces instead of on one workspace. Use `AirboxAccountClient` for it. `AirboxClient` refuses an account key, and `AirboxAccountClient` refuses a workspace key.

```csharp
var account = new AirboxAccountClient(Environment.GetEnvironmentVariable("AIRBOX_ACCOUNT_KEY"));

var info = await account.GetAsync();
Console.WriteLine($"{info.Name}: {info.Workspaces} workspaces");
Console.WriteLine(info.Balance is null ? "wallet off" : $"{info.Balance.Amount} {info.Balance.Currency}");

var workspace = await account.Workspaces.CreateAsync("Takhet", new RequestOptions { IdempotencyKey = "client-1042" });
var liveKey = workspace.Keys?.Live?.Key;
var testKey = workspace.Keys?.Test?.Key;

foreach (var item in await account.Workspaces.ListAsync())
{
    Console.WriteLine($"{item.Id} {item.Name}");
}

var detail = await account.Workspaces.GetAsync(workspace.Id!);
Console.WriteLine(string.Join(", ", detail.Channels.Select(channel => channel.Status)));

var link = await account.ConnectLink.CreateAsync(workspace.Id!, new ConnectLinkParams { Language = "en" });
await account.ConnectLink.GetAsync(workspace.Id!);
await account.ConnectLink.RevokeAsync(workspace.Id!);
```

`Workspaces.CreateAsync` answers with `Keys`, a `Live` and a `Test` key, and only once. `Keys` is `null` in an idempotent replay of the same call, so save the keys from the first answer. `ListAsync` returns the workspaces, each with `Id`, `Name`, `Live` and `ToGoLive`, and `GetAsync` adds its `Channels`. The connect link calls take the workspace id first and are otherwise the ones above. Pass `baseUrl` or your own `HttpClient` the same way as for `AirboxClient`.

A call made with the wrong kind of key gets a 403 with the code `account_key_required` or `workspace_key_required`, readable as `error.Code`.

## Test

A test key can write to your workspace as a made-up customer. A live key gets `test_key_required`.

```csharp
InboundMessage inbound = await client.Test.InboundAsync(new InboundParams
{
    From = "+77011234567",
    Text = "When will my order be ready?",
    Name = "Asel",
});
```

`ReplyTo = new ReplyTo { Type = "story", Id = "st1" }` on a text makes it an answer to an Instagram story. `client.Test.ReactionAsync` writes a reaction and returns a `Reaction`, and `client.Test.EditAsync` writes an edit of a text and returns an `Edit`:

```csharp
Reaction reaction = await client.Test.ReactionAsync(new ReactionParams { From = "+77011234567", MessageId = inbound.Id, Emoji = "👍" });
Edit edit = await client.Test.EditAsync(new EditParams { From = "+77011234567", MessageId = inbound.Id, Text = "Hello, world!" });
```

## Webhooks

Airbox signs every event it sends to your webhook address. `Webhooks.Verify` checks the signature and the age, then returns the event typed. It needs no API key and no client, so a receiver can use it alone. Pass the raw body exactly as received, never re-encoded JSON.

```csharp
using Airbox;

app.MapPost("/airbox", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();
    var headers = request.Headers.Select(h => KeyValuePair.Create(h.Key, h.Value.ToString()));

    try
    {
        var received = Webhooks.Verify(body, headers, Environment.GetEnvironmentVariable("AIRBOX_WEBHOOK_SECRET"));

        if (received is MessageReceivedEvent message)
        {
            Console.WriteLine($"From {message.Data.From}");
        }

        return Results.Ok();
    }
    catch (WebhookVerificationException)
    {
        return Results.BadRequest();
    }
});
```

`body` is a `string` or a `byte[]`. `headers` is any `IEnumerable<KeyValuePair<string, string>>`, such as a `Dictionary<string, string>`. Names are matched without regard to case. The secret starts with `whsec_`, and `null` reads `AIRBOX_WEBHOOK_SECRET`. `client.Webhooks.Verify(...)` does the same. An event more than 5 minutes off your clock is refused, and the `tolerance` argument changes that.

A refused event throws `WebhookVerificationException`, so answer 400. A missing or malformed secret throws `InvalidOperationException`, which is your setup, so answer 500.

Each event is a record that derives from `WebhookEvent`, with its `Id`, `Type`, `Mode`, `Timestamp`, `Workspace` and typed `Data`. `Id` is the `webhook-id` header, the same on every retry, so skip an id you have handled. `Mode` is `WebhookMode.Test` for the simulator and the test event, `WebhookMode.Live` for real channels, so one address can hear both. It is `null` on events sent before 12 December 2026:

| Type | Record | Data |
| -- | -- | -- |
| `message.received` | `MessageReceivedEvent` | `InboundMessage` |
| `message.reaction` | `MessageReactionEvent` | `Reaction` |
| `message.edited` | `MessageEditedEvent` | `Edit` |
| `message.status` | `MessageStatusEvent` | `Message` |
| `message.refused` | `MessageRefusedEvent` | `Message` |
| `channel.updated` | `ChannelUpdatedEvent` | `Channel` |
| `webhook.test` | `WebhookTestEvent` | `WebhookTestData` |

A message on Instagram that answers a story has `ReplyTo` with the story's `Id` and `Url`, and one the customer edited has `EditedAt` and the new text. Both are `null` otherwise.

A type this version does not know is an `UnknownWebhookEvent` with its raw `Data` as a `JsonElement`, so a new event never breaks your receiver. Answer 2xx within 5 seconds. The [webhook docs](https://airboxhq.dev/docs/webhooks) list every field.

To try a receiver on your computer, the [Airbox CLI](https://github.com/airboxhq/cli) forwards your workspace's test events to it, signed as Airbox signs them. It takes a test key from `AIRBOX_API_KEY` and saves the listen secret as `AIRBOX_WEBHOOK_SECRET` in `.env`:

```bash
npx -y @airboxhq/cli webhooks listen --forward-to http://localhost:5000/airbox
```

A WhatsApp customer who shared no phone number arrives with `From` set to `null` and a `UserId`, such as `KZ.13491208655302741918`, and maybe a `Username`. Answer them with the `UserId` in `To`:

```csharp
await client.Messages.SendTextAsync(new SendTextParams { To = message.Data.From ?? message.Data.UserId, Body = "Thanks, we got it" });
```

Messages, contacts and conversation messages carry `UserId` and `Username` the same way, and a contact's `Phone` can be `null`.

## Errors

A refused request throws `Airbox.AirboxException` with the API's own `Code`, the HTTP `Status` and the `RequestId` to quote to support.

```csharp
try
{
    await client.Messages.SendTextAsync(new SendTextParams { To = "+77011234567", Body = "Hi" });
}
catch (AirboxException error)
{
    Console.WriteLine($"{error.Code} {error.Status} {error.RequestId}");
}
```

A message that can only go to a phone number, such as an authentication template for a customer with none, gets `phone_required`, and a `user_id` the workspace has never seen gets `recipient_unknown`.

## Docs

- [Quickstart](https://airboxhq.dev/docs/quickstart): a first message in minutes.
- [Test mode](https://airboxhq.dev/docs/test-mode): try everything with a test key, no customer needed.
- [This SDK's page](https://airboxhq.dev/docs/sdks/dotnet): every .NET call with its endpoint.
- [Sending](https://airboxhq.dev/docs/sending), [templates](https://airboxhq.dev/docs/templates) and [media](https://airboxhq.dev/docs/media).
- [Webhooks](https://airboxhq.dev/docs/webhooks): events, signatures and retries.
- [Connecting a client](https://airboxhq.dev/docs/connecting): connect links and the account key for your clients' workspaces.
- [Workspaces](https://airboxhq.dev/docs/workspaces) and [going live](https://airboxhq.dev/docs/going-live).
- [Errors and retries](https://airboxhq.dev/docs/errors-retries).
- [The whole API in one file](https://airboxhq.dev/llms-full.txt) for a coding agent.

## License

MIT

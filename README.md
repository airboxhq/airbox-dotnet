# Airbox .NET SDK

Send WhatsApp and Instagram messages with [Airbox](https://airboxhq.dev) from .NET: one REST API for both.

The [docs](https://airboxhq.dev/docs) cover every call, and [llms-full.txt](https://airboxhq.dev/llms-full.txt) gives a coding agent the whole API in one file.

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

`SendImageAsync` and `SendVideoAsync` take a `Url` or a `MediaId` and an optional `Caption`. `SendAudioAsync` and `SendVoiceAsync` take a `Url` or a `MediaId`.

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

```csharp
foreach (var channel in await client.Channels.ListAsync())
{
    Console.WriteLine($"{channel.Name}: {channel.Status}");
}
```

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

## License

MIT

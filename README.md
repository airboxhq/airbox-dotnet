# Airbox .NET SDK

WhatsApp and Instagram messages through one REST API, from .NET.

> Early release (0.1.0): sending and reading messages. Media, templates, consent and channels come next.

## Install

```bash
dotnet add package AirboxHQ
```

.NET 8 or newer. No dependencies.

## Send a message

```csharp
using Airbox;

var client = new AirboxClient(Environment.GetEnvironmentVariable("WHATSAPP_API_KEY"));

var data = await client.Messages.SendAsync(
    new SendMessageRequest
    {
        To = "+77011234567",
        Channel = "whatsapp",
        Type = "text",
        Text = new Text { Body = "Your order is ready" },
    },
    new RequestOptions { IdempotencyKey = "order-1042" });

Console.WriteLine(data);
```

A test key sends to the simulator, so you can try every call before connecting a number.

## Read a message back

```csharp
var message = await client.Messages.GetAsync(data.GetProperty("id").GetString()!);
Console.WriteLine(message.GetProperty("status"));
```

## Errors

A refused request throws `Airbox.AirboxException` with the API's own `Code` and the `RequestId` to quote to support.

## License

MIT

namespace Airbox;

/// <summary>The body of <c>POST /v1/messages</c>: who, on which channel, and one kind of content.</summary>
public sealed class SendMessageRequest
{
    /// <summary>The customer: a phone in E.164 for WhatsApp, the id from their message for Instagram.</summary>
    public string? To { get; set; }

    /// <summary><c>whatsapp</c> or <c>instagram</c>.</summary>
    public string? Channel { get; set; }

    /// <summary><c>text</c>, <c>template</c>, <c>image</c> or <c>voice</c>.</summary>
    public string? Type { get; set; }

    /// <summary>A text's content.</summary>
    public Text? Text { get; set; }

    /// <summary>An approved template and its parameters.</summary>
    public Template? Template { get; set; }

    /// <summary>An image by link or uploaded media id.</summary>
    public Image? Image { get; set; }

    /// <summary>A voice message by link or uploaded media id.</summary>
    public Voice? Voice { get; set; }
}

/// <summary>A text message's content.</summary>
public sealed class Text
{
    /// <summary>What the customer reads.</summary>
    public string? Body { get; set; }
}

/// <summary>An approved WhatsApp template.</summary>
public sealed class Template
{
    /// <summary>The template's name.</summary>
    public string? Name { get; set; }

    /// <summary>Its language, such as <c>ru</c>.</summary>
    public string? Language { get; set; }

    /// <summary>The values for its placeholders, in order.</summary>
    public List<string>? Parameters { get; set; }
}

/// <summary>An image to send.</summary>
public sealed class Image
{
    /// <summary>A public link to the image.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The text under the image.</summary>
    public string? Caption { get; set; }
}

/// <summary>A voice message to send.</summary>
public sealed class Voice
{
    /// <summary>A public link to an OGG file with the Opus codec.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }
}

/// <summary>Options for one request.</summary>
public sealed class RequestOptions
{
    /// <summary>The same key never sends twice.</summary>
    public string? IdempotencyKey { get; set; }
}

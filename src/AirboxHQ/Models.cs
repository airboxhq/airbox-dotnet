using System.Text.Json;
using System.Text.Json.Serialization;

namespace Airbox;

/// <summary>The body of <c>POST /v1/messages</c>: who, on which channel, and one kind of content.</summary>
public sealed class SendMessageRequest
{
    /// <summary>The customer: a phone in E.164 or a WhatsApp <c>user_id</c> for WhatsApp, the id from their message for Instagram.</summary>
    public string? To { get; set; }

    /// <summary><c>whatsapp</c>, <c>instagram</c> or <c>auto</c>.</summary>
    public string? Channel { get; set; }

    /// <summary><c>text</c>, <c>template</c>, <c>image</c>, <c>video</c>, <c>audio</c>, <c>voice</c>, <c>document</c>, <c>buttons</c>, <c>list</c> or <c>location</c>.</summary>
    public string? Type { get; set; }

    /// <summary>A text's content.</summary>
    public Text? Text { get; set; }

    /// <summary>An approved template and its parameters.</summary>
    public Template? Template { get; set; }

    /// <summary>An image by link or uploaded media id.</summary>
    public Image? Image { get; set; }

    /// <summary>A video by link or uploaded media id.</summary>
    public Image? Video { get; set; }

    /// <summary>An audio file by link or uploaded media id.</summary>
    public Voice? Audio { get; set; }

    /// <summary>A voice message by link or uploaded media id.</summary>
    public Voice? Voice { get; set; }

    /// <summary>A document by link or uploaded media id.</summary>
    public Document? Document { get; set; }

    /// <summary>A text with reply buttons.</summary>
    public Buttons? Buttons { get; set; }

    /// <summary>A list to choose from.</summary>
    public ListMessage? List { get; set; }

    /// <summary>A point on the map.</summary>
    public Location? Location { get; set; }
}

/// <summary>A document to send, with the name the customer sees.</summary>
public sealed class Document
{
    /// <summary>A public link to the file.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    [JsonPropertyName("media_id")]
    public string? MediaId { get; set; }

    /// <summary>The name the customer sees.</summary>
    public string? Filename { get; set; }

    /// <summary>The text under the document.</summary>
    public string? Caption { get; set; }
}

/// <summary>A reply button: the <c>Id</c> you get back on a tap, and the <c>Title</c> on the button, up to 20 characters.</summary>
public sealed class ButtonOption
{
    /// <summary>What a tap sends back.</summary>
    public string? Id { get; set; }

    /// <summary>What the button says.</summary>
    public string? Title { get; set; }
}

/// <summary>A text with 1 to 3 reply buttons.</summary>
public sealed class Buttons
{
    /// <summary>A line above the text, up to 60 characters.</summary>
    public string? Header { get; set; }

    /// <summary>The text.</summary>
    public string? Body { get; set; }

    /// <summary>A line under the text, up to 60 characters.</summary>
    public string? Footer { get; set; }

    /// <summary>The buttons, ids and titles all different.</summary>
    public List<ButtonOption>? Options { get; set; }
}

/// <summary>A row of a list: the <c>Id</c> you get back on a choice, a <c>Title</c> up to 24 characters and a <c>Description</c> up to 72.</summary>
public sealed class ListRow
{
    /// <summary>What a choice sends back.</summary>
    public string? Id { get; set; }

    /// <summary>What the row says.</summary>
    public string? Title { get; set; }

    /// <summary>A line under the title.</summary>
    public string? Description { get; set; }
}

/// <summary>A titled group of a list's rows.</summary>
public sealed class ListSection
{
    /// <summary>The section's title, up to 24 characters.</summary>
    public string? Title { get; set; }

    /// <summary>Its rows.</summary>
    public List<ListRow>? Rows { get; set; }
}

/// <summary>A list that opens from its button, up to 10 rows in all. WhatsApp only.</summary>
public sealed class ListMessage
{
    /// <summary>A line above the text, up to 60 characters.</summary>
    public string? Header { get; set; }

    /// <summary>The text.</summary>
    public string? Body { get; set; }

    /// <summary>A line under the text, up to 60 characters.</summary>
    public string? Footer { get; set; }

    /// <summary>The button that opens the list, up to 20 characters.</summary>
    public string? Button { get; set; }

    /// <summary>The sections.</summary>
    public List<ListSection>? Sections { get; set; }
}

/// <summary>A point on the map. WhatsApp only.</summary>
public sealed class Location
{
    /// <summary>From -90 to 90.</summary>
    public double Latitude { get; set; }

    /// <summary>From -180 to 180.</summary>
    public double Longitude { get; set; }

    /// <summary>The place's name, shown under the map.</summary>
    public string? Name { get; set; }

    /// <summary>The place's address, shown under the map.</summary>
    public string? Address { get; set; }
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

    /// <summary>Its category, such as <c>utility</c>. Filled when listing.</summary>
    public string? Category { get; set; }

    /// <summary>Its text with the placeholders. Filled when listing.</summary>
    public string? Body { get; set; }
}

/// <summary>An image to send.</summary>
public sealed class Image
{
    /// <summary>A public link to the image.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    [JsonPropertyName("media_id")]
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
    [JsonPropertyName("media_id")]
    public string? MediaId { get; set; }
}

/// <summary>Options for one request.</summary>
public sealed class RequestOptions
{
    /// <summary>The same key never sends twice.</summary>
    public string? IdempotencyKey { get; set; }
}

/// <summary>A text message to send. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendTextParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>What the customer reads.</summary>
    public string? Body { get; set; }

    /// <summary><c>whatsapp</c>, <c>instagram</c> or <c>auto</c> (the default).</summary>
    public string? Channel { get; set; }
}

/// <summary>An image to send, by <see cref="Url"/> or <see cref="MediaId"/>. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendImageParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A public link to the image.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The text under the image.</summary>
    public string? Caption { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A video to send, by <see cref="Url"/> or <see cref="MediaId"/>. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendVideoParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A public link to the video.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The text under the video.</summary>
    public string? Caption { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>An audio file to send, by <see cref="Url"/> or <see cref="MediaId"/>. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendAudioParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A public link to the file.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A voice message to send, by <see cref="Url"/> or <see cref="MediaId"/>. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendVoiceParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A public link to an OGG file with the Opus codec.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A template send. An empty <see cref="Channel"/> means <c>whatsapp</c>.</summary>
public sealed class SendTemplateParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>The template's language, such as <c>ru</c>.</summary>
    public string? Language { get; set; }

    /// <summary>
    /// The placeholder values: a list of strings for positional placeholders, or a dictionary of strings for named ones.
    /// Left out when null.
    /// </summary>
    public object? Parameters { get; set; }

    /// <summary>The channel, <c>whatsapp</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>Describes a file to upload.</summary>
public sealed class UploadParams
{
    /// <summary>The file's name, <c>file</c> by default.</summary>
    public string? FileName { get; set; }

    /// <summary>The file's type, <c>application/octet-stream</c> by default.</summary>
    public string? ContentType { get; set; }

    /// <summary>The channel, <c>whatsapp</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A document to send, by <see cref="Url"/> or <see cref="MediaId"/>. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendDocumentParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A public link to the file.</summary>
    public string? Url { get; set; }

    /// <summary>The id of an uploaded file.</summary>
    public string? MediaId { get; set; }

    /// <summary>The name the customer sees. An uploaded file keeps its own without it.</summary>
    public string? Filename { get; set; }

    /// <summary>The text under the document.</summary>
    public string? Caption { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A text with 1 to 3 reply buttons to send. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendButtonsParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A line above the text.</summary>
    public string? Header { get; set; }

    /// <summary>The text.</summary>
    public string? Body { get; set; }

    /// <summary>A line under the text.</summary>
    public string? Footer { get; set; }

    /// <summary>The buttons.</summary>
    public List<ButtonOption>? Options { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A list to send. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendListParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>A line above the text.</summary>
    public string? Header { get; set; }

    /// <summary>The text.</summary>
    public string? Body { get; set; }

    /// <summary>A line under the text.</summary>
    public string? Footer { get; set; }

    /// <summary>The button that opens the list.</summary>
    public string? Button { get; set; }

    /// <summary>The sections, up to 10 rows in all.</summary>
    public List<ListSection>? Sections { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A point on the map to send. An empty <see cref="Channel"/> means <c>auto</c>.</summary>
public sealed class SendLocationParams
{
    /// <summary>The customer.</summary>
    public string? To { get; set; }

    /// <summary>From -90 to 90.</summary>
    public double Latitude { get; set; }

    /// <summary>From -180 to 180.</summary>
    public double Longitude { get; set; }

    /// <summary>The place's name.</summary>
    public string? Name { get; set; }

    /// <summary>The place's address.</summary>
    public string? Address { get; set; }

    /// <summary>The channel, <c>auto</c> by default.</summary>
    public string? Channel { get; set; }
}

/// <summary>A made-up customer message for a test key.</summary>
public sealed class InboundParams
{
    /// <summary>The made-up customer's phone, or a WhatsApp <c>user_id</c> for a customer with no number.</summary>
    public string? From { get; set; }

    /// <summary>The message text.</summary>
    public string? Text { get; set; }

    /// <summary>The customer's name.</summary>
    public string? Name { get; set; }

    /// <summary>The message type, <c>text</c> by default.</summary>
    public string? Type { get; set; }

    /// <summary>A caption, for a media type.</summary>
    public string? Caption { get; set; }

    /// <summary>A shared place, with <c>Type</c> <c>location</c>.</summary>
    public Location? Location { get; set; }

    /// <summary>A tap on the last buttons the test key sent the number, with <c>Type</c> <c>button_reply</c>.</summary>
    public ButtonOption? ButtonReply { get; set; }

    /// <summary>A choice in the last list the test key sent the number, with <c>Type</c> <c>list_reply</c>.</summary>
    public ListRow? ListReply { get; set; }

    /// <summary>Makes a text an answer to an Instagram story.</summary>
    public ReplyTo? ReplyTo { get; set; }
}

/// <summary>A made-up customer's reaction to a message, for a test key.</summary>
public sealed class ReactionParams
{
    /// <summary>The made-up customer's phone, or a WhatsApp <c>user_id</c> for a customer with no number.</summary>
    public string? From { get; set; }

    /// <summary>The id of the message reacted to, one the customer wrote or one you sent.</summary>
    public string? MessageId { get; set; }

    /// <summary>The emoji, up to 32 characters. Leave it out when the reaction is taken back.</summary>
    public string? Emoji { get; set; }

    /// <summary><c>added</c>, or <c>removed</c> to take the reaction back. <c>added</c> when left out.</summary>
    public string? Action { get; set; }
}

/// <summary>A made-up customer's edit of a text they wrote, for a test key.</summary>
public sealed class EditParams
{
    /// <summary>The made-up customer's phone, or a WhatsApp <c>user_id</c> for a customer with no number.</summary>
    public string? From { get; set; }

    /// <summary>The id of the text message to edit.</summary>
    public string? MessageId { get; set; }

    /// <summary>The new text.</summary>
    public string? Text { get; set; }
}

/// <summary>An uploaded file, ready to send by its id.</summary>
public sealed class Media
{
    /// <summary>The id to send it by.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The channel it was uploaded for.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The file's MIME type.</summary>
    [JsonPropertyName("mime_type")]
    public string? MimeType { get; set; }

    /// <summary>The size in bytes.</summary>
    [JsonPropertyName("size")]
    public long? Size { get; set; }

    /// <summary>When the upload expires.</summary>
    [JsonPropertyName("expires_at")]
    public string? ExpiresAt { get; set; }
}

/// <summary>A contact's consent after granting or withdrawing it.</summary>
public sealed class Consent
{
    /// <summary>The phone, in E.164.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The channel the consent is for.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>True when consent is given.</summary>
    [JsonPropertyName("granted")]
    public bool? Granted { get; set; }

    /// <summary>When it was recorded.</summary>
    [JsonPropertyName("recorded_at")]
    public string? RecordedAt { get; set; }
}

/// <summary>Which contacts <c>Contacts.ListAsync</c> lists. Leave a value out to not filter or page by it.</summary>
public sealed class ListContactsParams
{
    /// <summary>Only the contact with this phone, in E.164, with or without the <c>+</c>.</summary>
    public string? Phone { get; set; }

    /// <summary>How many contacts a page has, 1 to 100. The API's default is 20.</summary>
    public int? Limit { get; set; }

    /// <summary>The id of the last contact on the page before, for the next page.</summary>
    public string? After { get; set; }
}

/// <summary>Which messages <c>Contacts.ListMessagesAsync</c> lists.</summary>
public sealed class ListMessagesParams
{
    /// <summary>How many messages a page has, 1 to 100. The API's default is 20.</summary>
    public int? Limit { get; set; }

    /// <summary>The id of the last message on the page before, for the next page.</summary>
    public string? After { get; set; }
}

/// <summary>A page of a list, newest first. While <c>HasMore</c> is true, the next page starts after the last item's id.</summary>
public sealed class Page<T>
{
    /// <summary>The items.</summary>
    [JsonPropertyName("data")]
    public List<T> Data { get; set; } = new();

    /// <summary>True when more items follow.</summary>
    [JsonPropertyName("has_more")]
    public bool HasMore { get; set; }
}

/// <summary>A customer: how to reach them and whether you may.</summary>
public sealed class Contact
{
    /// <summary>The contact's id, the <c>contact_id</c> of their messages.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The customer's name, or their address on the channel.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The phone, in E.164. Null for a customer known only on Instagram or by a WhatsApp <c>user_id</c>.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta, such as <c>KZ.13491208655302741918</c>. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>The id they wrote from on Instagram, the <c>to</c> of an answer there.</summary>
    [JsonPropertyName("instagram_id")]
    public string? InstagramId { get; set; }

    /// <summary>The channel they last wrote on, where <c>auto</c> sends. Null when they never wrote.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>Until when you may answer them with free text on that channel.</summary>
    [JsonPropertyName("free_text_until")]
    public string? FreeTextUntil { get; set; }

    /// <summary>True when they agreed to WhatsApp templates.</summary>
    [JsonPropertyName("consent")]
    public bool Consent { get; set; }

    /// <summary>True when they asked not to be written to.</summary>
    [JsonPropertyName("opted_out")]
    public bool OptedOut { get; set; }

    /// <summary>When the last message went either way.</summary>
    [JsonPropertyName("last_message_at")]
    public string? LastMessageAt { get; set; }

    /// <summary>When the contact was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }
}

/// <summary>
/// One message of a conversation: <c>inbound</c>, what the customer wrote, or <c>outbound</c>, what went to them.
/// Keys a message of the other direction has stay null, and a template or a file is in <c>Extra</c> by its key.
/// </summary>
public sealed class ConversationMessage
{
    /// <summary><c>inbound</c> or <c>outbound</c>.</summary>
    [JsonPropertyName("direction")]
    public string? Direction { get; set; }

    /// <summary>The message id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The channel, <c>simulator</c> for a test key.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The message type: <c>text</c>, <c>template</c>, <c>voice</c>, <c>audio</c>, <c>image</c>, <c>video</c>, <c>document</c>, <c>buttons</c>, <c>list</c> or <c>location</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The text, when the message has one.</summary>
    [JsonPropertyName("text")]
    public Text? Text { get; set; }

    /// <summary>Inbound: the customer's address. Null for a WhatsApp customer who shared no number, see <c>UserId</c>.</summary>
    [JsonPropertyName("from")]
    public string? From { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta, such as <c>KZ.13491208655302741918</c>. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>Inbound: the customer's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Inbound: when it was received.</summary>
    [JsonPropertyName("received_at")]
    public string? ReceivedAt { get; set; }

    /// <summary>Inbound: until when you may answer with free text.</summary>
    [JsonPropertyName("free_text_until")]
    public string? FreeTextUntil { get; set; }

    /// <summary>Inbound: the Instagram story the message answers. Null when it answers none.</summary>
    [JsonPropertyName("reply_to")]
    public ReplyTo? ReplyTo { get; set; }

    /// <summary>Inbound: when the customer last edited the message. Null when they never did.</summary>
    [JsonPropertyName("edited_at")]
    public string? EditedAt { get; set; }

    /// <summary>Outbound: the customer's address.</summary>
    [JsonPropertyName("to")]
    public string? To { get; set; }

    /// <summary>Outbound: <c>queued</c>, <c>sent</c>, <c>delivered</c>, <c>read</c>, <c>failed</c> or <c>refused</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>Outbound: who sent it.</summary>
    [JsonPropertyName("sent_by")]
    public string? SentBy { get; set; }

    /// <summary>Outbound: when it was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>Outbound: when it was handed to the channel.</summary>
    [JsonPropertyName("sent_at")]
    public string? SentAt { get; set; }

    /// <summary>Outbound: when it was delivered.</summary>
    [JsonPropertyName("delivered_at")]
    public string? DeliveredAt { get; set; }

    /// <summary>Outbound: when it was read.</summary>
    [JsonPropertyName("read_at")]
    public string? ReadAt { get; set; }

    /// <summary>The other keys as the API sent them, such as <c>template</c>, <c>error</c> or a file under its type.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

/// <summary>The customer message a test call wrote.</summary>
public sealed class InboundMessage
{
    /// <summary>The message id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The customer's phone. Null for a WhatsApp customer who shared no number, see <c>UserId</c>.</summary>
    [JsonPropertyName("from")]
    public string? From { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta, such as <c>KZ.13491208655302741918</c>. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>The customer's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The channel, <c>simulator</c> for a test key.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The message type.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The text, when the message has one.</summary>
    [JsonPropertyName("text")]
    public Text? Text { get; set; }

    /// <summary>The voice note, when the message is one.</summary>
    [JsonPropertyName("voice")]
    public InboundMedia? Voice { get; set; }

    /// <summary>The audio file, when the message is one.</summary>
    [JsonPropertyName("audio")]
    public InboundMedia? Audio { get; set; }

    /// <summary>The photo, when the message is one.</summary>
    [JsonPropertyName("image")]
    public InboundMedia? Image { get; set; }

    /// <summary>The video, when the message is one.</summary>
    [JsonPropertyName("video")]
    public InboundMedia? Video { get; set; }

    /// <summary>The document, when the message is one.</summary>
    [JsonPropertyName("document")]
    public InboundMedia? Document { get; set; }

    /// <summary>The place the customer shared, when the message is one.</summary>
    [JsonPropertyName("location")]
    public InboundLocation? Location { get; set; }

    /// <summary>A tap on your buttons or a template's, when the message is one.</summary>
    [JsonPropertyName("button_reply")]
    public ButtonReply? ButtonReply { get; set; }

    /// <summary>A choice in your list, when the message is one.</summary>
    [JsonPropertyName("list_reply")]
    public ListReply? ListReply { get; set; }

    /// <summary>When it was received.</summary>
    [JsonPropertyName("received_at")]
    public string? ReceivedAt { get; set; }

    /// <summary>Until when you may answer with free text.</summary>
    [JsonPropertyName("free_text_until")]
    public string? FreeTextUntil { get; set; }

    /// <summary>The Instagram story the message answers. Null when it answers none.</summary>
    [JsonPropertyName("reply_to")]
    public ReplyTo? ReplyTo { get; set; }

    /// <summary>When the customer last edited the message. Null when they never did, and <c>Text</c> then holds the new text.</summary>
    [JsonPropertyName("edited_at")]
    public string? EditedAt { get; set; }
}

/// <summary>What a message answers that is not a message of yours: an Instagram story, with <c>Type</c> <c>story</c>. Meta lets the link expire, so save what you need from the story when the message arrives.</summary>
public sealed class ReplyTo
{
    /// <summary>What the message answers: <c>story</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The story's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The story's link, which expires. Null when Meta sent none.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

/// <summary>A customer's reaction to a message, from a <c>message.reaction</c> event or a test call.</summary>
public sealed class Reaction
{
    /// <summary>The id of the message reacted to. Null when it is not a message Airbox has.</summary>
    [JsonPropertyName("message_id")]
    public string? MessageId { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The customer's address on the channel. Null for a WhatsApp customer who shared no number, see <c>UserId</c>.</summary>
    [JsonPropertyName("from")]
    public string? From { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>The channel: <c>whatsapp</c>, <c>instagram</c> or <c>simulator</c>.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The emoji. Empty when the reaction was taken back.</summary>
    [JsonPropertyName("emoji")]
    public string? Emoji { get; set; }

    /// <summary><c>added</c> or <c>removed</c>.</summary>
    [JsonPropertyName("action")]
    public string? Action { get; set; }

    /// <summary>When the customer reacted.</summary>
    [JsonPropertyName("reacted_at")]
    public string? ReactedAt { get; set; }
}

/// <summary>A customer's edit of a message, from a <c>message.edited</c> event or a test call.</summary>
public sealed class Edit
{
    /// <summary>The id of the message that was edited.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The customer's address on the channel. Null for a WhatsApp customer who shared no number, see <c>UserId</c>.</summary>
    [JsonPropertyName("from")]
    public string? From { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>The channel: <c>instagram</c> or <c>simulator</c>.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The new text.</summary>
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    /// <summary>How many times the customer has edited the message, this edit included.</summary>
    [JsonPropertyName("edit_count")]
    public int EditCount { get; set; }

    /// <summary>When the customer edited it.</summary>
    [JsonPropertyName("edited_at")]
    public string? EditedAt { get; set; }
}

/// <summary>A file a customer sent. Download it with <c>Media.DownloadAsync</c> and <c>MediaId</c> before <c>ExpiresAt</c>.</summary>
public sealed class InboundMedia
{
    /// <summary>The file's id.</summary>
    [JsonPropertyName("media_id")]
    public string? MediaId { get; set; }

    /// <summary>The file's MIME type.</summary>
    [JsonPropertyName("mime_type")]
    public string? MimeType { get; set; }

    /// <summary>The file's SHA-256 hash.</summary>
    [JsonPropertyName("sha256")]
    public string? Sha256 { get; set; }

    /// <summary>Until when the file can be downloaded.</summary>
    [JsonPropertyName("expires_at")]
    public string? ExpiresAt { get; set; }

    /// <summary>The caption, when there is one.</summary>
    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    /// <summary>A document's name as the customer sent it, null on Instagram.</summary>
    [JsonPropertyName("filename")]
    public string? Filename { get; set; }
}

/// <summary>A place a customer shared. Name, address and link are null when WhatsApp gives none.</summary>
public sealed class InboundLocation
{
    /// <summary>The latitude.</summary>
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    /// <summary>The longitude.</summary>
    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    /// <summary>The place's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The place's address.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; set; }

    /// <summary>A link to the place.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

/// <summary>A tap on a button. <c>ReplyTo</c> is the message it answers, null when that did not go through Airbox.</summary>
public sealed class ButtonReply
{
    /// <summary>The button's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The button's title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The id of the message it answers.</summary>
    [JsonPropertyName("reply_to")]
    public string? ReplyTo { get; set; }
}

/// <summary>A choice in a list. <c>ReplyTo</c> is the list it answers.</summary>
public sealed class ListReply
{
    /// <summary>The row's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The row's title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The row's description.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>The id of the list it answers.</summary>
    [JsonPropertyName("reply_to")]
    public string? ReplyTo { get; set; }
}

/// <summary>A message you sent, with its status.</summary>
public sealed class Message
{
    /// <summary>The message id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The customer's address on the channel: their phone, or the <c>user_id</c> of a WhatsApp customer with no number.</summary>
    [JsonPropertyName("to")]
    public string? To { get; set; }

    /// <summary>The customer's WhatsApp user ID from Meta, such as <c>KZ.13491208655302741918</c>. Null on other channels and when Meta sent none.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    /// <summary>The customer's username without the @. Null when they have none.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>The contact's id.</summary>
    [JsonPropertyName("contact_id")]
    public string? ContactId { get; set; }

    /// <summary>The channel, <c>simulator</c> for a test key.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The message type: <c>text</c>, <c>template</c>, <c>voice</c>, <c>audio</c>, <c>image</c>, <c>video</c>, <c>document</c>, <c>buttons</c>, <c>list</c> or <c>location</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The text, when the message has one.</summary>
    [JsonPropertyName("text")]
    public Text? Text { get; set; }

    /// <summary>The template, when the message is one.</summary>
    [JsonPropertyName("template")]
    public Template? Template { get; set; }

    /// <summary>The photo, when the message is one.</summary>
    [JsonPropertyName("image")]
    public Image? Image { get; set; }

    /// <summary>The video, when the message is one.</summary>
    [JsonPropertyName("video")]
    public Image? Video { get; set; }

    /// <summary>The audio file, when the message is one.</summary>
    [JsonPropertyName("audio")]
    public Voice? Audio { get; set; }

    /// <summary>The voice note, when the message is one.</summary>
    [JsonPropertyName("voice")]
    public Voice? Voice { get; set; }

    /// <summary>The document, when the message is one.</summary>
    [JsonPropertyName("document")]
    public Document? Document { get; set; }

    /// <summary>The buttons, when the message has them.</summary>
    [JsonPropertyName("buttons")]
    public Buttons? Buttons { get; set; }

    /// <summary>The list, when the message is one.</summary>
    [JsonPropertyName("list")]
    public ListMessage? List { get; set; }

    /// <summary>The location, when the message is one.</summary>
    [JsonPropertyName("location")]
    public Location? Location { get; set; }

    /// <summary><c>queued</c>, <c>sent</c>, <c>delivered</c>, <c>read</c>, <c>failed</c> or <c>refused</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>Why it failed or was refused, null otherwise.</summary>
    [JsonPropertyName("error")]
    public MessageError? Error { get; set; }

    /// <summary>Who sent it.</summary>
    [JsonPropertyName("sent_by")]
    public string? SentBy { get; set; }

    /// <summary>When it was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>When it was handed to the channel.</summary>
    [JsonPropertyName("sent_at")]
    public string? SentAt { get; set; }

    /// <summary>When it was delivered.</summary>
    [JsonPropertyName("delivered_at")]
    public string? DeliveredAt { get; set; }

    /// <summary>When it was read.</summary>
    [JsonPropertyName("read_at")]
    public string? ReadAt { get; set; }
}

/// <summary>Why a message failed or was refused.</summary>
public sealed class MessageError
{
    /// <summary>The API's own code, such as <c>no_consent</c>.</summary>
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>What to tell a person.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

/// <summary>One of your channels with its status, limits and rules.</summary>
public sealed class Channel
{
    /// <summary>The channel's name, such as <c>whatsapp</c>.</summary>
    [JsonPropertyName("channel")]
    public string? Name { get; set; }

    /// <summary>Its status, such as <c>connected</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>Why a <c>disconnected</c> channel was cut: <c>client_disconnected</c>, <c>phone_inactive</c>, <c>phone_changed</c>, <c>number_reregistered</c>, <c>account_deleted</c>, <c>disabled</c>, <c>access_revoked</c> or <c>other</c>. Null for any other status. More may come.</summary>
    [JsonPropertyName("disconnect_reason")]
    public string? DisconnectReason { get; set; }

    /// <summary>Where messages to it go.</summary>
    [JsonPropertyName("sends_to")]
    public string? SendsTo { get; set; }

    /// <summary>The account behind it.</summary>
    [JsonPropertyName("account")]
    public ChannelAccount? Account { get; set; }

    /// <summary>Its quality rating, when it has one.</summary>
    [JsonPropertyName("quality")]
    public string? Quality { get; set; }

    /// <summary>Its sending limits.</summary>
    [JsonPropertyName("limits")]
    public ChannelLimits? Limits { get; set; }

    /// <summary>Meta's verdict on a WhatsApp number, null on other channels.</summary>
    [JsonPropertyName("health")]
    public ChannelHealth? Health { get; set; }

    /// <summary>What it allows.</summary>
    [JsonPropertyName("rules")]
    public ChannelRules? Rules { get; set; }

    /// <summary>Open alerts, as the API gives them.</summary>
    [JsonPropertyName("alerts")]
    public List<JsonElement>? Alerts { get; set; }

    /// <summary>WhatsApp-only facts.</summary>
    [JsonPropertyName("whatsapp")]
    public ChannelWhatsApp? WhatsApp { get; set; }
}

/// <summary>The account behind a channel.</summary>
public sealed class ChannelAccount
{
    /// <summary>The number or handle.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; set; }

    /// <summary>The account's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>A link to the account.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

/// <summary>A channel's sending limits.</summary>
public sealed class ChannelLimits
{
    /// <summary>How many new customers you may write to in a day.</summary>
    [JsonPropertyName("new_customers_per_day")]
    public int? NewCustomersPerDay { get; set; }

    /// <summary>How many new customers were written to first through Airbox in the last 24 hours.</summary>
    [JsonPropertyName("new_customers_last_24h")]
    public int? NewCustomersLast24h { get; set; }

    /// <summary>How many messages you may send in a second.</summary>
    [JsonPropertyName("messages_per_second")]
    public int? MessagesPerSecond { get; set; }
}

/// <summary>Meta's verdict on a WhatsApp number: whether it can send, and why not.</summary>
public sealed class ChannelHealth
{
    /// <summary><c>available</c>, <c>limited</c> or <c>blocked</c>, null until Meta is first asked.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>Why it is limited or blocked, what blocks first. Empty when all is well.</summary>
    [JsonPropertyName("reasons")]
    public List<ChannelHealthReason>? Reasons { get; set; }

    /// <summary>The review of the number's name, such as <c>approved</c>.</summary>
    [JsonPropertyName("name_status")]
    public string? NameStatus { get; set; }

    /// <summary>When Meta was last asked.</summary>
    [JsonPropertyName("checked_at")]
    public string? CheckedAt { get; set; }

    /// <summary>The month's free replies, null until Meta has sent the month's figures.</summary>
    [JsonPropertyName("free_replies")]
    public ChannelFreeReplies? FreeReplies { get; set; }
}

/// <summary>A WhatsApp number's free replies for the month, as Meta counted them.</summary>
public sealed class ChannelFreeReplies
{
    /// <summary>The replies the number has sent this month, as Meta counted them at <c>AsOf</c>.</summary>
    [JsonPropertyName("used")]
    public int? Used { get; set; }

    /// <summary>The replies a month Meta lets through free for each number.</summary>
    [JsonPropertyName("limit")]
    public int? Limit { get; set; }

    /// <summary>The month counted, <c>YYYY-MM</c>.</summary>
    [JsonPropertyName("month")]
    public string? Month { get; set; }

    /// <summary>The day (<c>YYYY-MM-DD</c>) the free replies run out at the pace of the last 7 full days. Null when they last the month, are gone already or there is no pace to go by.</summary>
    [JsonPropertyName("runs_out_on")]
    public string? RunsOutOn { get; set; }

    /// <summary>When Meta's figures were last fetched. Replies since then are not counted.</summary>
    [JsonPropertyName("as_of")]
    public string? AsOf { get; set; }
}

/// <summary>One reason a number sends with limits or not at all.</summary>
public sealed class ChannelHealthReason
{
    /// <summary><c>number</c>, <c>account</c>, <c>business</c> or <c>app</c>.</summary>
    [JsonPropertyName("part")]
    public string? Part { get; set; }

    /// <summary><c>limited</c> or <c>blocked</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary><c>payment_failed</c>, <c>display_name_not_approved</c> or <c>business_not_verified</c> when Airbox knows it. More may come.</summary>
    [JsonPropertyName("cause")]
    public string? Cause { get; set; }
}

/// <summary>What a channel allows.</summary>
public sealed class ChannelRules
{
    /// <summary>How long free text is allowed after the customer's last message.</summary>
    [JsonPropertyName("free_text_window_hours")]
    public int? FreeTextWindowHours { get; set; }

    /// <summary>True when the channel sends templates.</summary>
    [JsonPropertyName("templates")]
    public bool? Templates { get; set; }

    /// <summary>The values of <c>type</c> the channel takes. Another gets <c>type_unsupported</c>.</summary>
    [JsonPropertyName("types")]
    public List<string>? Types { get; set; }

    /// <summary>The receipts it reports, such as <c>delivered</c> and <c>read</c>.</summary>
    [JsonPropertyName("receipts")]
    public List<string>? Receipts { get; set; }
}

/// <summary>The WhatsApp-only facts of a channel.</summary>
public sealed class ChannelWhatsApp
{
    /// <summary>True when the number is also used in the WhatsApp phone app.</summary>
    [JsonPropertyName("shared_with_phone_app")]
    public bool? SharedWithPhoneApp { get; set; }
}

/// <summary>The business details Meta's signup fills in for the client.</summary>
public sealed class ConnectLinkBusiness
{
    /// <summary>The Meta business portfolio's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The business's name, up to 75 characters.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The business's e-mail, up to 128 characters.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; set; }

    /// <summary>The business's website, up to 256 characters.</summary>
    [JsonPropertyName("website")]
    public string? Website { get; set; }

    /// <summary>A country code such as <c>KZ</c>, or <c>auto</c>.</summary>
    [JsonPropertyName("country")]
    public string? Country { get; set; }

    /// <summary>The business's phone, up to 32 characters.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; set; }
}

/// <summary>The new number's profile. Meta takes <see cref="DisplayName"/>, <see cref="Category"/> and <see cref="Description"/> together, so send all three or none.</summary>
public sealed class ConnectLinkPhone
{
    /// <summary>The number's name in WhatsApp, up to 75 characters.</summary>
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; set; }

    /// <summary>One of <c>APPAREL</c>, <c>AUTO</c>, <c>BEAUTY</c>, <c>EDU</c>, <c>ENTERTAIN</c>, <c>EVENT_PLAN</c>, <c>FINANCE</c>, <c>GOVT</c>, <c>GROCERY</c>, <c>HEALTH</c>, <c>HOTEL</c>, <c>NONPROFIT</c>, <c>OTHER</c>, <c>PROF_SERVICES</c>, <c>RESTAURANT</c>, <c>RETAIL</c> or <c>TRAVEL</c>.</summary>
    [JsonPropertyName("category")]
    public string? Category { get; set; }

    /// <summary>What the business does, up to 512 characters.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

/// <summary>The body of <c>POST /v1/connect_link</c>. Everything is optional.</summary>
public sealed class ConnectLinkParams
{
    /// <summary>The page's language, <c>ru</c> or <c>en</c>. The workspace owner's language when left out.</summary>
    [JsonPropertyName("language")]
    public string? Language { get; set; }

    /// <summary>The new number's profile.</summary>
    [JsonPropertyName("phone")]
    public ConnectLinkPhone? Phone { get; set; }

    /// <summary>The business details.</summary>
    [JsonPropertyName("business")]
    public ConnectLinkBusiness? Business { get; set; }
}

/// <summary>A connect link: the page to send your client to.</summary>
public sealed class ConnectLink
{
    /// <summary>The link to open.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>When the link stops working.</summary>
    [JsonPropertyName("expires_at")]
    public string? ExpiresAt { get; set; }

    /// <summary>The channels the client has connected through it so far: <c>whatsapp</c> and <c>instagram</c>.</summary>
    [JsonPropertyName("connected_channels")]
    public List<string> ConnectedChannels { get; set; } = new();

    /// <summary>When the link was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }
}

/// <summary>One step to go live.</summary>
public sealed class GoLiveStep
{
    /// <summary>One of <c>claim</c>, <c>webhook</c>, <c>live_key</c>, <c>channel</c>, <c>first_message</c> or <c>payment</c>.</summary>
    [JsonPropertyName("step")]
    public string? Step { get; set; }

    /// <summary>Who does it: <c>agent</c> or <c>person</c>.</summary>
    [JsonPropertyName("by")]
    public string? By { get; set; }

    /// <summary>True when it is done.</summary>
    [JsonPropertyName("done")]
    public bool Done { get; set; }

    /// <summary>The step's title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>What to do.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>The page of the docs about it.</summary>
    [JsonPropertyName("page")]
    public string? Page { get; set; }

    /// <summary>Where a person does it. Null when there is no such page.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>The API call that does it. Null when there is none.</summary>
    [JsonPropertyName("endpoint")]
    public string? Endpoint { get; set; }
}

/// <summary>A workspace's id and name.</summary>
public sealed class WorkspaceRef
{
    /// <summary>The id, which never changes.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The current name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

/// <summary>The workspace of the key, from <c>GET /v1/workspace</c>.</summary>
public sealed class CurrentWorkspace
{
    /// <summary>The workspace.</summary>
    [JsonPropertyName("workspace")]
    public WorkspaceRef? Workspace { get; set; }

    /// <summary>Who claims the workspace. Null when nobody has to.</summary>
    [JsonPropertyName("claim_by")]
    public string? ClaimBy { get; set; }

    /// <summary>True when the workspace is live.</summary>
    [JsonPropertyName("live")]
    public bool Live { get; set; }

    /// <summary>The steps to go live, done or not.</summary>
    [JsonPropertyName("to_go_live")]
    public List<GoLiveStep> ToGoLive { get; set; } = new();
}

/// <summary>The account behind an account key.</summary>
public sealed class Account
{
    /// <summary>The account's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The account's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>When the account was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>How many workspaces it has.</summary>
    [JsonPropertyName("workspaces")]
    public int Workspaces { get; set; }

    /// <summary>The account's webhook.</summary>
    [JsonPropertyName("webhook")]
    public AccountWebhook? Webhook { get; set; }

    /// <summary>The wallet balance. Null while the wallet is off.</summary>
    [JsonPropertyName("balance")]
    public AccountBalance? Balance { get; set; }
}

/// <summary>The wallet balance of an account.</summary>
public sealed class AccountBalance
{
    /// <summary>The amount in the currency's minor units.</summary>
    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    /// <summary>The ISO currency code, such as KZT.</summary>
    [JsonPropertyName("currency")]
    public string? Currency { get; set; }
}

/// <summary>The account's webhook.</summary>
public sealed class AccountWebhook
{
    /// <summary>Where events go. Null when none is set.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>The events it hears.</summary>
    [JsonPropertyName("events")]
    public List<string> Events { get; set; } = new();
}

/// <summary>A workspace of the account, with its go-live steps.</summary>
public class WorkspaceState
{
    /// <summary>The workspace's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The workspace's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>True when the workspace is live.</summary>
    [JsonPropertyName("live")]
    public bool Live { get; set; }

    /// <summary>The steps to go live, done or not.</summary>
    [JsonPropertyName("to_go_live")]
    public List<GoLiveStep> ToGoLive { get; set; } = new();
}

/// <summary>A workspace of the account with its channels.</summary>
public sealed class WorkspaceDetail : WorkspaceState
{
    /// <summary>The workspace's channels.</summary>
    [JsonPropertyName("channels")]
    public List<Channel> Channels { get; set; } = new();
}

/// <summary>A key made with a workspace. The secret is in <see cref="Key"/>, shown once.</summary>
public sealed class NewWorkspaceKey
{
    /// <summary>The key's id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>The key's name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary><c>live</c> or <c>test</c>.</summary>
    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    /// <summary>The secret, <c>abx_live_</c> or <c>abx_test_</c>. Save it, the API shows it once.</summary>
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    /// <summary>When the key was made.</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }
}

/// <summary>The two keys of a new workspace.</summary>
public sealed class NewWorkspaceKeys
{
    /// <summary>The live key.</summary>
    [JsonPropertyName("live")]
    public NewWorkspaceKey? Live { get; set; }

    /// <summary>The test key.</summary>
    [JsonPropertyName("test")]
    public NewWorkspaceKey? Test { get; set; }
}

/// <summary>A workspace just made. <see cref="Keys"/> is set once, in the first answer, and is null in an idempotent replay.</summary>
public sealed class CreatedWorkspace : WorkspaceState
{
    /// <summary>The workspace's live and test keys, shown once. Null in an idempotent replay of the call, so save them from the first answer.</summary>
    [JsonPropertyName("keys")]
    public NewWorkspaceKeys? Keys { get; set; }
}

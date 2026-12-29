namespace RodiumAi.Domain;

/// <summary>A chat message (system, user, assistant, tool).</summary>
public sealed record ChatMessage(ChatRole Role, string Content, IReadOnlyList<ChatContentPart>? Parts = null)
{
    public static ChatMessage System(string content) => new(ChatRole.System, RequireContent(content, null));
    public static ChatMessage User(string content) => new(ChatRole.User, RequireContent(content, null));
    public static ChatMessage Assistant(string content) => new(ChatRole.Assistant, RequireContent(content, null));
    public static ChatMessage Tool(string content) => new(ChatRole.Tool, RequireContent(content, null));

    public static ChatMessage User(IReadOnlyList<ChatContentPart> parts) =>
        new(ChatRole.User, string.Empty, parts ?? throw new ArgumentNullException(nameof(parts)));

    public static ChatMessage UserImage(string url, string? detail = null, string? text = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("L'URL de l'image ne peut pas etre vide.", nameof(url));
        var parts = new List<ChatContentPart>();
        if (!string.IsNullOrWhiteSpace(text)) parts.Add(new ChatTextPart(text!));
        parts.Add(new ChatImageUrlPart(url, detail));
        return new(ChatRole.User, string.Empty, parts);
    }

    private static string RequireContent(string content, IReadOnlyList<ChatContentPart>? parts)
    {
        if (parts is { Count: > 0 }) return content ?? string.Empty;
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Le contenu du message ne peut pas etre vide.", nameof(content));
        return content;
    }
}
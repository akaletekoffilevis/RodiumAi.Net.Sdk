namespace RodiumAi.Domain;

public sealed record ChatMessage(ChatRole Role, string Content)
{
    public static ChatMessage System(string content) => new(ChatRole.System, RequireContent(content));
    public static ChatMessage User(string content) => new(ChatRole.User, RequireContent(content));
    public static ChatMessage Assistant(string content) => new(ChatRole.Assistant, RequireContent(content));
    public static ChatMessage Tool(string content) => new(ChatRole.Tool, RequireContent(content));

    private static string RequireContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Le contenu du message ne peut pas etre vide.", nameof(content));
        return content;
    }
}
namespace RodiumAi.Domain;

public abstract record ChatContentPart;

public sealed record ChatTextPart : ChatContentPart
{
    public string Text { get; init; }

    public ChatTextPart(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Le texte ne peut pas etre vide.", nameof(text));
        Text = text;
    }
}

public sealed record ChatImageUrlPart : ChatContentPart
{
    public string Url { get; init; }
    public string? Detail { get; init; }

    public ChatImageUrlPart(string url, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("L'URL de l'image ne peut pas etre vide.", nameof(url));
        if (detail is not null && detail is not ("auto" or "low" or "high"))
            throw new ArgumentException("Detail doit etre auto, low ou high.", nameof(detail));
        Url = url;
        Detail = detail;
    }
}
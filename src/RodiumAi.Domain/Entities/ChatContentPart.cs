namespace RodiumAi.Domain;

public abstract record ChatContentPart;

public sealed record ChatTextPart(string Text) : ChatContentPart;

public sealed record ChatImageUrlPart(string Url, string? Detail = null) : ChatContentPart;
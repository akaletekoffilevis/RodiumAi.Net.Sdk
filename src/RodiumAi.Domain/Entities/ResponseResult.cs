namespace RodiumAi.Domain;

public sealed record ResponseResult(string Id, string Status, string Model, string Output, ChatUsage? Usage = null);
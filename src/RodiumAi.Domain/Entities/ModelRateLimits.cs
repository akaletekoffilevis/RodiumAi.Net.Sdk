namespace RodiumAi.Domain;

public sealed record ModelRateLimits(int? Rpm = null, int? Tpm = null, int? Rpd = null);
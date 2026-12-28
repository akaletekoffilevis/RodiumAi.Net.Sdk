namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IResponsesClient
{
    Task<ResponseResult> CreateAsync(string model, string input, string? instructions = null, int? maxOutputTokens = null, double? temperature = null, CancellationToken cancellationToken = default);
}
using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>OpenAI Responses resource.</summary>
public sealed class ResponsesResource(CreateResponseUseCase create)
{
    public Task<ResponseResult> CreateAsync(string model, string input, string? instructions = null, int? maxOutputTokens = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        create.ExecuteAsync(model, input, instructions, maxOutputTokens, temperature, cancellationToken);
}
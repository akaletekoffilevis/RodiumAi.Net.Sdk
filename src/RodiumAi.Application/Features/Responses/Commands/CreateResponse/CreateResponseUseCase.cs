namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class CreateResponseUseCase(IResponsesClient client)
{
    public Task<ResponseResult> ExecuteAsync(string model, string input, string? instructions = null, int? maxOutputTokens = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        client.CreateAsync(model, input, instructions, maxOutputTokens, temperature, cancellationToken);
}
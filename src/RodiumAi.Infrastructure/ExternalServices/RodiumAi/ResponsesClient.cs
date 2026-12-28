using System.Text.Json;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ResponsesClient(RodiumAiHttpClient http) : IResponsesClient
{
    public async Task<ResponseResult> CreateAsync(string model, string input, string? instructions = null, int? maxOutputTokens = null, double? temperature = null, CancellationToken cancellationToken = default)
    {
        var dto = new ResponseRequestDto(model, input, instructions, maxOutputTokens, temperature, false);
        var resp = await http.SendAsync<ResponseResultDto>(HttpMethod.Post, "responses", dto, cancellationToken).ConfigureAwait(false);
        var output = string.Concat((resp.Output ?? Array.Empty<ResponseOutputItemDto>())
            .SelectMany(o => o.Content ?? Array.Empty<AnthropicContentBlockDto>())
            .Select(c => c.Text ?? string.Empty));
        var usage = resp.Usage is null ? null : new ChatUsage(
            resp.Usage.InputTokens ?? 0,
            resp.Usage.OutputTokens ?? 0,
            resp.Usage.TotalTokens ?? 0);
        return new ResponseResult(resp.Id ?? string.Empty, resp.Status ?? "completed", resp.Model ?? model, output, usage);
    }
}
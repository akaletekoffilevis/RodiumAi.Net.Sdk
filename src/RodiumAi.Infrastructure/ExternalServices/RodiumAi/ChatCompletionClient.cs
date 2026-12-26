using System.Net;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ChatCompletionClient(RodiumAiHttpClient http) : IChatCompletionClient
{
    public async Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var dto = new ChatCompletionRequestDto(
            request.Model!,
            request.Messages.Select(m => new ChatMessageDto(m.Role.ToString().ToLowerInvariant(), m.Content)).ToList(),
            request.Temperature,
            request.MaxTokens);

        var response = await http.SendAsync<ChatCompletionResponseDto>(
            HttpMethod.Post, "chat/completions", dto, cancellationToken).ConfigureAwait(false);

        var choice = response.Choices?.FirstOrDefault();
        var content = choice?.Message?.Content;
        if (choice is null || string.IsNullOrWhiteSpace(content))
            throw new RodiumAiException(null, "Reponse vide de l'API RodiumAI.", "empty_response");

        var model = string.IsNullOrWhiteSpace(response.Model) ? request.Model! : response.Model!;
        var usage = response.Usage is null
            ? null
            : new ChatUsage(response.Usage.PromptTokens, response.Usage.CompletionTokens, response.Usage.TotalTokens);

        return new ChatCompletion(response.Id ?? string.Empty, model, content!, usage, choice.FinishReason);
    }
}
using System.Text.Json.Serialization;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

[JsonSerializable(typeof(ChatCompletionRequestDto))]
[JsonSerializable(typeof(ChatCompletionResponseDto))]
[JsonSerializable(typeof(ChatCompletionChunkDto))]
[JsonSerializable(typeof(ModelListResponseDto))]
[JsonSerializable(typeof(ModelDto))]
[JsonSerializable(typeof(WalletDto))]
[JsonSerializable(typeof(PricingResponseDto))]
[JsonSerializable(typeof(PricingEntryDto))]
[JsonSerializable(typeof(EmbeddingResponseDto))]
[JsonSerializable(typeof(ImageResponseDto))]
[JsonSerializable(typeof(VideoResponseDto))]
[JsonSerializable(typeof(AnthropicResponseDto))]
[JsonSerializable(typeof(AnthropicRequestDto))]
[JsonSerializable(typeof(ResponseResultDto))]
[JsonSerializable(typeof(ResponseRequestDto))]
[JsonSerializable(typeof(ErrorEnvelopeDto))]
[JsonSerializable(typeof(ErrorBodyDto))]
internal partial class RodiumAiJsonContext : JsonSerializerContext
{
}
using RodiumAi.Sdk;
using RodiumAi.Domain;
using System.Text.Json;

// Agent example: function calling with tools.
var client = new RodiumAiClient(o => o.ApiKey = Environment.GetEnvironmentVariable("RODIUMAI_API_KEY")!);

var tools = new[]
{
    new ChatTool("get_weather", "Get weather for a city",
        JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"city\":{\"type\":\"string\"}},\"required\":[\"city\"]}").RootElement),
};

var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    new[] { ChatMessage.User("What's the weather in Cotonou?") },
    Tools: tools,
    ToolChoice: "auto"));

Console.WriteLine($"Assistant: {r.Content}");
if (r.FinishReason == "tool_calls")
    Console.WriteLine("Tool call requested (handle tool_calls in choices).");
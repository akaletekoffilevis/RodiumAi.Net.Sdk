namespace RodiumAi.Sdk;

public sealed class UsageStats
{
    public long TotalCalls { get; private set; }
    public long TotalPromptTokens { get; private set; }
    public long TotalCompletionTokens { get; private set; }

    internal void Record(RodiumAi.Domain.ChatUsage? usage)
    {
        TotalCalls++;
        if (usage is not null)
        {
            TotalPromptTokens += usage.PromptTokens;
            TotalCompletionTokens += usage.CompletionTokens;
        }
    }
}
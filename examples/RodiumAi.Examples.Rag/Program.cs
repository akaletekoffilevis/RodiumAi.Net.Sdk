using RodiumAi.Sdk;
using RodiumAi.Domain;

// RAG example: embed documents, then answer a question using the most relevant ones.
var client = new RodiumAiClient(o => o.ApiKey = Environment.GetEnvironmentVariable("RODIUMAI_API_KEY")!);

var docs = new[]
{
    "RodiumAI is a unified AI gateway billing in RODI credits.",
    "RODI credits are topped up with Mobile Money.",
    "The .NET SDK supports chat, streaming, embeddings, images, video and audio.",
};

// 1. Embed documents
var emb = await client.Embeddings.CreateAsync("openai/text-embedding-3-small", docs);
Console.WriteLine($"Embedded {emb.Embeddings.Count} documents.");

// 2. Embed the query
var qEmb = await client.Embeddings.CreateAsync("openai/text-embedding-3-small", new[] { "How do I pay?" });
var qVec = qEmb.Embeddings[0].Values;

// 3. Find most similar document (cosine similarity)
static double Cosine(IReadOnlyList<double> a, IReadOnlyList<double> b)
{
    double dot = 0, na = 0, nb = 0;
    for (int i = 0; i < a.Count; i++) { dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; }
    return dot / (Math.Sqrt(na) * Math.Sqrt(nb));
}

var best = emb.Embeddings.OrderByDescending(e => Cosine(e.Values, qVec)).First();
var context = docs[best.Index];
Console.WriteLine($"Most relevant: {context}");

// 4. Answer with context
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    new[] { ChatMessage.User($"Context: {context}\n\nQuestion: How do I pay?") }));
Console.WriteLine($"Answer: {r.Content}");
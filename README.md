# RodiumAi.Sdk

**SDK .NET non officiel pour l'API RodiumAI** — acces unifie a plusieurs modeles d'IA (GPT, Claude, Gemini, DeepSeek…) avec facturation en credits RODI et recharge par Mobile Money.

> API REST compatible OpenAI : memes endpoints et payloads que ceux documentes sur [rodiumai.io/docs](https://www.rodiumai.io/docs).

## Liens

| Ressource | URL |
|---|---|
| **NuGet** | [nuget.org/packages/RodiumAi.Sdk](https://www.nuget.org/packages/RodiumAi.Sdk) |
| **Code source** | [github.com/akaletekoffilevis/RodiumAi.Net.Sdk](https://github.com/akaletekoffilevis/RodiumAi.Net.Sdk) |
| **Documentation API** | [rodiumai.io/docs](https://www.rodiumai.io/docs) |
| **Tableau de bord et cles API** | [rodiumai.io/dashboard](https://www.rodiumai.io/dashboard) |

## Table des matieres

- [Prerequis](#prerequis)
- [Installation](#installation)
- [Configuration](#configuration)
- [Demarrage rapide](#demarrage-rapide)
- [Chat completions](#chat-completions)
- [Catalogue des modeles](#catalogue-des-modeles)
- [Gestion des erreurs](#gestion-des-erreurs)
- [Reference SDK](#reference-sdk)
- [Migration depuis OpenAI](#migration-depuis-openai)
- [Developpement local](#developpement-local)
- [Tests](#tests)
- [Architecture](#architecture)
- [Feuille de route](#feuille-de-route)
- [Contribution](#contribution)
- [Licence](#licence)

## Prerequis

- .NET SDK **10.x** (fixe par `global.json`).
- Compte RodiumAI + cle API (`rd_sk_…`) : [tableau de bord](https://www.rodiumai.io/dashboard).

## Installation

```bash
dotnet add package RodiumAi.Sdk
```

## Configuration

Variables d'environnement (recommande) :

```bash
export RODIUMAI_API_KEY=rd_sk_votre_cle
export RODIUMAI_BASE_URL=https://api.rodiumai.io/v1   # optionnel
export RODIUMAI_DEFAULT_MODEL=openai/gpt-4o            # optionnel
```

Options du constructeur :

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o =>
{
    o.ApiKey = "rd_sk_...";                 // ou RODIUMAI_API_KEY
    o.BaseUrl = "https://api.rodiumai.io/v1";
    o.DefaultModel = "openai/gpt-4o";
    o.Timeout = TimeSpan.FromSeconds(60);
});
```

| Option | Variable d'environnement | Defaut | Description |
|---|---|---|---|
| `ApiKey` | `RODIUMAI_API_KEY` | — | Cle secrete du tableau de bord (obligatoire) |
| `BaseUrl` | `RODIUMAI_BASE_URL` | `https://api.rodiumai.io/v1` | URL de base de la passerelle |
| `DefaultModel` | `RODIUMAI_DEFAULT_MODEL` | `openai/gpt-4o` | Modele utilise par defaut |
| `Timeout` | — | 60 s | Delai d'attente HTTP |

Ne jamais commiter de cle API ni de fichier `.env`.

## Demarrage rapide

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");

var reponse = await client.Chat.CompleteAsync("Explique les credits RODI en une phrase.");
Console.WriteLine(reponse.Content);
```

## Chat completions

`POST /v1/chat/completions` — chat compatible OpenAI. Tous les champs OpenAI supplementaires sont transmis tels quels (`tools`, `response_format`, `stop`, …).

### Parametres

| Parametre | Requis | Type | Defaut | Description |
|---|---|---|---|---|
| `model` | oui | string | `openai/gpt-4o` | Identifiant du catalogue ou alias intelligent |
| `messages` | oui | tableau | — | `{role, content}` — texte ou blocs multimodaux |
| `max_tokens` | non | entier | max du modele | Nombre max de tokens generes |
| `temperature` | non | nombre | — | 0 a 2 |
| `top_p` | non | nombre | — | 0 a 1 |
| `stop` | non | string \| tableau | — | Sequences d'arret |

### Utilisation de base

```csharp
var r = await client.Chat.CompleteAsync("Qu'est-ce que RodiumAI ?");

var r2 = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    [ChatMessage.User("Explique les Service Providers Laravel.")],
    Temperature: 0.5,
    MaxTokens: 500));
```

### Conversation multi-tours

```csharp
var messages = new List<ChatMessage>
{
    ChatMessage.User("Je m'appelle Amina."),
    ChatMessage.Assistant("Enchante, Amina !"),
    ChatMessage.User("Quel est mon nom ?"),
};
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(null, messages));
```

### JSON structure

```csharp
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    null, [ChatMessage.User("Liste 3 capitales en JSON.")],
    response_format: new { type = "json_object" }));
```

### Routage intelligent

```csharp
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "rodiumai/smart", [ChatMessage.User("Resume les credits RODI.")]));
```

## Catalogue des modeles

```csharp
var models = await client.Models.ListAsync();
foreach (var m in models)
    Console.WriteLine($"{m.Id} ({m.Provider})");
```

Chaque `ModelInfo` contient `Id`, `Provider` (depuis `rodiumai_provider.name`, repli `"unknown"`) et `DisplayName`.

## Gestion des erreurs

| HTTP | Exception | `ErrorCode` |
|---|---|---|
| 401 / 403 | `RodiumAiAuthenticationException` | `invalid_api_key` / `permission_denied` |
| 402 | `RodiumAiException` (solde insuffisant) | `insufficient_balance` |
| 404 | `RodiumAiException` | `model_not_found` |
| 429 | `RodiumAiRateLimitException` | `rate_limit_exceeded` (utiliser `RetryAfter`) |
| 5xx | `RodiumAiException` | `internal_error` / `service_unavailable` |

```csharp
using RodiumAi.Domain;

try
{
    await client.Chat.CompleteAsync("Test");
}
catch (RodiumAiRateLimitException ex)
{
    if (ex.RetryAfter is { } delay)
        await Task.Delay(delay);
}
catch (RodiumAiException ex)
{
    Console.WriteLine($"{ex.StatusCode} {ex.ErrorCode} {ex.RequestId}");
}
```

La cle API n'apparait jamais dans les messages, `ToString()` ni la serialisation. Les echecs reseau et timeouts sont enveloppes dans `RodiumAiException` ; une annulation explicite via `CancellationToken` est propagee telle quelle.

## Reference SDK

| Methode | Route passerelle |
|---|---|
| `Chat.CompleteAsync(prompt, model?)` | `POST /v1/chat/completions` |
| `Chat.CompleteAsync(request)` | `POST /v1/chat/completions` |
| `Models.ListAsync()` | `GET /v1/models` |

Options : `ApiKey`, `BaseUrl`, `DefaultModel`, `Timeout` (voir [Configuration](#configuration)).
Injection de dependances : `services.AddRodiumAi(o => o.ApiKey = "...")`.

## Migration depuis OpenAI

```csharp
// Avant (OpenAI)
// var client = new OpenAIClient(new ApiKeyCredential("sk-..."));

// Apres (RodiumAI)
using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o", [ChatMessage.User("Bonjour !")]));
```

## Developpement local

Pointer le SDK vers une passerelle locale :

```bash
export RODIUMAI_BASE_URL=http://localhost:8001/v1
export RODIUMAI_API_KEY=rd_sk_dev_...
```

## Tests

```bash
dotnet test
```

Suite xUnit avec `HttpMessageHandler` factice : aucun appel reseau reel. 27 tests couvrant la validation, le mapping des DTO, la traduction des erreurs et la composition DI.

## Architecture

Architecture Clean a quatre couches, dependances vers l'interieur uniquement.

```
RodiumAi.Sdk  (facade publique, package NuGet)
     |
     v
RodiumAi.Infrastructure  (HttpClient, DTO JSON, implementations)
     |
     v
RodiumAi.Application  (cas d'usage, ports, options)
     |
     v
RodiumAi.Domain  (entites, exceptions, aucune dependance)
```

| Couche | Role | Dependant de |
|---|---|---|
| **Domain** | Regles metier, types purs (`ChatRole`, `ChatMessage`, `ChatCompletion`, `ModelInfo`), exceptions | rien |
| **Application** | Ports (`IChatCompletionClient`, `IModelCatalog`), cas d'usage avec validation, options | Domain |
| **Infrastructure** | Implemente les ports avec `HttpClient`, serialisation, traduction des codes HTTP | Application |
| **SDK** | Point d'entree public, composition DI, ressources `Chat` et `Models` | Application, Infrastructure |

### Flux d'un appel

1. L'utilisateur appelle `client.Chat.CompleteAsync("Bonjour")`.
2. `ChatResource` construit une `ChatCompletionRequest`.
3. `CompleteChatUseCase` valide les parametres.
4. `ChatCompletionClient` transforme la requete en DTO JSON et l'envoie via `RodiumAiHttpClient`.
5. La reponse est deserialisee puis convertie en `ChatCompletion` (Domain).
6. En cas d'erreur HTTP, `RodiumAiHttpClient` la traduit en exception metier.

## Feuille de route

Version 0.1.0 couvre le chat et le catalogue. Evolutions prevues :

- 0.2.0 : streaming SSE, retry avec backoff.
- ulterieur : embeddings, images, video, audio, messages Anthropic, responses, wallet et pricing, metriques d'usage.

L'architecture (ports par capacite, `IHttpClientFactory`, ressources, records extensibles) est deja concue pour accueillir ces evolutions par adjunction, sans casser l'API publique.

## Contribution

Issues (modeles bug / feature request, labels `bug`, `enhancement`, `good first issue`, `help wanted`), petites PR avec `Closes #n`, tests ajoutes et `CHANGELOG.md` mis a jour, CI verte obligatoire avant fusion. Voir [CONTRIBUTING.md](CONTRIBUTING.md) et [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

Versionnage SemVer (`0.1.0`), changelog au format Keep a Changelog.

## Licence

MIT — voir [LICENSE](LICENSE).
# RodiumAi.Sdk

**SDK .NET non officiel pour l'API RodiumAI**, qui donne accès à plusieurs modèles d'IA (GPT, Claude, Gemini, DeepSeek…) via une seule interface, avec facturation en crédits RODI.

## Objectif

Offrir aux développeurs .NET un client simple, typé et testable pour appeler l'API RodiumAI, sans gérer manuellement les requêtes HTTP, la sérialisation ou la gestion des erreurs.

Version initiale : **0.1.0** · Licence : **MIT** · Plateforme : **.NET 10**

## Fonctionnalités (v0.1.0)

| Id | Fonctionnalité | Description |
|---|---|---|
| F1 | Chat completion simple | `client.Chat.CompleteAsync(prompt, model?)` envoie un message utilisateur. |
| F2 | Chat completion complète | `client.Chat.CompleteAsync(request)` accepte plusieurs messages, une température et `MaxTokens`. |
| F3 | Liste des modèles | `client.Models.ListAsync()` retourne les modèles disponibles avec leur fournisseur. |
| F4 | Configuration | Clé API par option ou variable d'environnement `RODIUMAI_API_KEY`, URL de base, délai d'attente. |
| F5 | Erreurs typées | Exceptions distinctes pour l'authentification (401/403), la limite de débit (429) et les autres erreurs API. |
| F6 | Injection de dépendances | `AddRodiumAi(...)` compatible ASP.NET Core. |
| F7 | Utilisation autonome | `RodiumAiClient` utilisable sans conteneur DI. |

Évolutions futures : streaming SSE (0.2.0), retry avec backoff, images/audio/embeddings, paiement et recharge de crédits RODI.

## Architecture

Le projet suit une architecture Clean en quatre couches, avec des dépendances qui vont vers l'intérieur uniquement.

```
RodiumAi.Sdk  (façade publique, package NuGet)
     │
     ▼
RodiumAi.Infrastructure  (HttpClient, DTO JSON, implémentations)
     │
     ▼
RodiumAi.Application  (cas d'usage, ports, options)
     │
     ▼
RodiumAi.Domain  (entités, exceptions, aucune dépendance)
```

| Couche | Rôle | Dépend de |
|---|---|---|
| **Domain** | Règles métier, types purs (`ChatRole`, `ChatMessage`, `ChatCompletion`, `ModelInfo`), exceptions | rien |
| **Application** | Ports (`IChatCompletionClient`, `IModelCatalog`), cas d'usage avec validation, options | Domain |
| **Infrastructure** | Implémente les ports avec `HttpClient`, gère la sérialisation et traduit les codes HTTP en exceptions | Application |
| **SDK** | Point d'entrée public, composition DI, ressources `Chat` et `Models` | Application, Infrastructure |

### Flux d'un appel

1. L'utilisateur appelle `client.Chat.CompleteAsync("Bonjour")`.
2. `ChatResource` construit une `ChatCompletionRequest` (avec le modèle par défaut si aucun n'est fourni).
3. `CompleteChatUseCase` valide les paramètres (messages non vides, température entre 0 et 2).
4. `ChatCompletionClient` (Infrastructure) transforme la requête en DTO JSON et l'envoie via `RodiumAiHttpClient` (`POST /v1/chat/completions`).
5. La réponse est désérialisée puis convertie en `ChatCompletion` (Domain) à partir de `choices[0].message.content` et de `usage`.
6. En cas d'erreur HTTP, `RodiumAiHttpClient` la traduit en exception métier.

## Structure du dépôt

```
RodiumAi/
├── .github/
│   ├── workflows/            # ci.yml, publish.yml
│   ├── ISSUE_TEMPLATE/       # bug_report.md, feature_request.md
│   └── pull_request_template.md
├── src/
│   ├── RodiumAi.Domain/
│   ├── RodiumAi.Application/
│   ├── RodiumAi.Infrastructure/
│   └── RodiumAi.Sdk/         # package publié sur NuGet
├── tests/
│   └── RodiumAi.UnitTests/
├── .gitignore
├── CHANGELOG.md
├── CODE_OF_CONDUCT.md
├── CONTRIBUTING.md
├── Directory.Build.props
├── global.json               # SDK .NET 10.x, rollForward: latestFeature
├── LICENSE
├── README.md
└── RodiumAi.sln
```

## Choix techniques

- **.NET 10**, fixé par `global.json` pour garantir la même version partout.
- **Nullable activé** et avertissements traités comme erreurs (`TreatWarningsAsErrors`).
- **Async et `CancellationToken`** sur toutes les méthodes publiques.
- **`HttpClient` injecté** : testable sans réseau, compatible avec `IHttpClientFactory`.
- **Records** pour les modèles de domaine et les DTO, sérialisation `System.Text.Json`.
- **Tests xUnit** avec un `HttpMessageHandler` factice : aucun appel réel à l'API.
- La clé API n'apparaît jamais dans les logs, `ToString()` ni les messages d'erreur.

## Configuration

| Option | Type | Valeur par défaut | Obligatoire |
|---|---|---|---|
| `ApiKey` | `string?` | variable `RODIUMAI_API_KEY` | oui (option ou variable) |
| `BaseUrl` | `string` | `https://api.rodiumai.io/v1` | non |
| `DefaultModel` | `string` | `openai/gpt-4o` | non |
| `Timeout` | `TimeSpan` | 60 secondes | non |

## Installation (une fois publié)

```bash
dotnet add package RodiumAi.Sdk
```

## Exemples

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");

var reponse = await client.Chat.CompleteAsync("Explique Clean Architecture en une phrase.");
Console.WriteLine(reponse.Content);
```

Requête complète :

```csharp
var r2 = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    [ChatMessage.User("Explique le DI")],
    Temperature: 0.7,
    MaxTokens: 300));
```

Liste des modèles :

```csharp
var models = await client.Models.ListAsync();
```

ASP.NET Core :

```csharp
builder.Services.AddRodiumAi(o => o.ApiKey = builder.Configuration["RodiumAi:ApiKey"]);
```

## Gestion des erreurs

| Cas | Exception levée |
|---|---|
| Clé API absente à la construction / à l'enregistrement DI | `InvalidOperationException` |
| Requête invalide (message vide, température hors de `[0, 2]`) | `ArgumentException` / `ArgumentOutOfRangeException` |
| HTTP 401 ou 403 | `RodiumAiAuthenticationException` |
| HTTP 429 | `RodiumAiRateLimitException` (avec `RetryAfter` si l'en-tête `Retry-After` est fourni) |
| Autre code HTTP en erreur | `RodiumAiException` (avec `StatusCode`) |
| Réponse vide ou JSON invalide | `RodiumAiException` |

## Contrat API (vérifié sur [rodiumai.io/docs](https://rodiumai.io/docs))

- Authentification : `Authorization: Bearer rd_sk_…` (les formats `rd_sk_…` et `rdk-…` sont acceptés) ; clé aussi lisible via `RODIUMAI_API_KEY`.
- `POST /v1/chat/completions` : réponse OpenAI-compatible, `choices[0].message.content`, `usage.{prompt_tokens, completion_tokens, total_tokens}` ; `temperature` entre 0 et 2.
- `GET /v1/models` : enveloppe `{"object": "list", "data": [...]}` ; fournisseur dans `rodiumai_provider.name` (repli `"unknown"` si absent).
- Erreurs : enveloppe `{"error": {"type", "code", "message", "param"}}` ; `Retry-After` en secondes sur les 429. Le client tolère les corps atypiques (`500 internal_error` avec `request_id`, `503 maintenance_active`).

## Tests

`dotnet test` exécute la suite xUnit sans appel réseau : validation des cas d'usage, mapping des DTO, traduction des erreurs 401/403/429/500, catalogue des modèles et composition DI.

## Limites actuelles

- Pas encore de streaming SSE (prévu en 0.2.0).
- Pas de politique de nouvelle tentative (retry).
- Périmètre limité au chat et au catalogue ; pas d'images, audio ni embeddings.

## Contribuer

Issues (modèles bug / feature request, labels `bug`, `enhancement`, `good first issue`, `help wanted`), petites PR avec `Closes #n`, tests ajoutés et `CHANGELOG.md` mis à jour, CI verte obligatoire avant fusion. Voir [CONTRIBUTING.md](CONTRIBUTING.md) et [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

Versionnage SemVer (`0.1.0`), changelog au format « Keep a Changelog ».

## Licence

MIT — voir [LICENSE](LICENSE).

## Points à confirmer avant publication

- Disponibilité du nom de package `RodiumAi.Sdk` sur nuget.org.
- Dépôt d'accueil : `RodiumAi/RodiumAi.Net.Sdk` sous l'organisation officielle [RodiumAi](https://github.com/RodiumAi).

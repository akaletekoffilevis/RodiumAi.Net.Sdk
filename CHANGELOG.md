# Changelog

Toutes les modifications notables de ce projet sont documentees dans ce fichier.
Le format est base sur [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/)
et ce projet suit le [Semantic Versioning](https://semver.org/lang/fr/).

## [0.1.0] - 2026-12-26

### Added

- Chat completion simple et complete (`Chat.CompleteAsync`), avec messages multiples, temperature et `MaxTokens`.
- Liste des modeles disponibles (`Models.ListAsync`) avec fournisseur.
- Configuration par option ou variables d'environnement (`RODIUMAI_API_KEY`, `RODIUMAI_BASE_URL`, `RODIUMAI_DEFAULT_MODEL`), URL de base et timeout.
- Erreurs typees : `RodiumAiAuthenticationException` (401/403), `RodiumAiRateLimitException` (429, avec `RetryAfter`), `RodiumAiException` (autres codes, `StatusCode`, `ErrorCode`, `RequestId`).
- Integration a l'injection de dependances (`AddRodiumAi`) compatible ASP.NET Core.
- Utilisation autonome via `RodiumAiClient`.
- Architecture Clean a quatre couches (Domain, Application, Infrastructure, SDK) et package NuGet `RodiumAi.Sdk`.
- Suite de tests xUnit avec `HttpMessageHandler` factice (aucun appel reseau reel).
# ♞ Chess Tracker

Application web full stack qui **importe les parties d'un joueur depuis l'API publique de Lichess**, les stocke dans **SQL Server** et permet de les explorer : liste filtrée et paginée, ouvertures favorites, résultats par couleur et par cadence, évolution du classement.

**Stack :** ASP.NET Core 10 (Web API, C#) · Entity Framework Core 10 · SQL Server · React 19 + TypeScript (Vite) · xUnit

## Pourquoi ce projet

J'ai développé et publié sur Steam **Mafia Chess**, un jeu d'échecs en Python (UPBGE) qui utilise déjà l'API Lichess et le moteur Stockfish. Ce projet reprend le même domaine pour pratiquer une stack web professionnelle **.NET / React / SQL Server** : API REST en couches, base relationnelle avec migrations, requêtes SQL, tests unitaires et front typé.

## Fonctionnalités

- **Import Lichess** d'un joueur par son pseudo (création du joueur au premier import).
- **Import incrémental** : chaque import récupère d'abord les nouvelles parties, puis complète l'historique vers le passé, sans trou ni doublon.
- **Liste des parties** filtrable (résultat, couleur, cadence, ouverture, période) et paginée. Les filtres sont dans l'URL : on peut recharger ou partager la page.
- **Statistiques** : taux de victoire et score, résultats par couleur et par cadence, 10 ouvertures les plus jouées, courbe de classement jour par jour.
- Parties contre Stockfish reconnues (« Stockfish niveau 5 »), parties annulées ignorées.
- Messages d'erreur clairs : pseudo invalide, joueur inexistant, Lichess indisponible ou limitant les requêtes.

## Architecture

```
┌──────────────────────┐   HTTP/JSON   ┌──────────────────────────────────────────────┐
│  client/ (React)     │ ────────────► │  ChessTracker.Api        Controllers, erreurs │
│  Vite + TypeScript   │   /api/...    │        │                 OpenAPI, DI          │
│  TanStack Query      │               │        ▼                                      │
└──────────────────────┘               │  ChessTracker.Core       Services métier,     │
                                       │        ▲                 DTO, interfaces      │
                                       │        │ implémente                           │
                                       │  ChessTracker.Infrastructure                  │
                                       │     ├─ EF Core + repositories ──► SQL Server  │
                                       │     └─ Client HTTP Lichess ─────► lichess.org │
                                       └──────────────────────────────────────────────┘
```

| Projet | Rôle |
|---|---|
| `src/ChessTracker.Api` | Point d'entrée ASP.NET Core : contrôleur REST, traduction des erreurs métier en `ProblemDetails`, configuration (DI, OpenAPI, migrations au démarrage en développement). |
| `src/ChessTracker.Core` | Cœur métier **sans dépendance à EF Core ni à HTTP** : entités, services (import, consultation, statistiques), DTO et interfaces (`IGameRepository`, `ILichessClient`, `IUnitOfWork`). |
| `src/ChessTracker.Infrastructure` | Implémentations techniques : `DbContext` EF Core, configurations, migrations, repositories (LINQ + SQL écrit à la main), client HTTP Lichess. |
| `tests/ChessTracker.Tests` | Tests unitaires xUnit (services, client Lichess, filtres). |
| `client` | Front React + TypeScript. |

**Règle de dépendance :** `Api → Core ← Infrastructure`. Le Core ne connaît que des interfaces. On peut donc tester les services avec des implémentations en mémoire, et changer de base de données ou de source de parties sans toucher à la logique métier.

### Modèle de données

```
Players (Id, Username UNIQUE, DisplayName, CreatedAt, LastImportedAt)
   │ 1
   │                       ON DELETE CASCADE
   │ n
Games (Id, PlayerId FK, LichessId, PlayedAt, Rated, Variant, Speed, PlayerColor, Result,
       Status, PlayerRating, PlayerRatingDiff, OpponentName, OpponentRating,
       OpeningEco, OpeningName, OpeningFamily, MoveCount, ClockInitialSeconds, ClockIncrementSeconds)
```

Chaque partie est stockée **du point de vue du joueur suivi** (sa couleur, son résultat, son classement). Les statistiques se calculent ainsi simplement, sans retraduire blanc/noir à chaque requête.

Index (définis dans [`GameConfiguration.cs`](src/ChessTracker.Infrastructure/Persistence/Configurations/GameConfiguration.cs)) :

| Index | Pourquoi |
|---|---|
| `UNIQUE (PlayerId, LichessId)` | Empêche les doublons. L'unicité ne porte pas sur `LichessId` seul : une même partie peut appartenir à deux joueurs suivis (les deux adversaires). |
| `(PlayerId, PlayedAt DESC)` | Liste paginée triée par date, et `MIN`/`MAX(PlayedAt)` utilisés par l'import incrémental. |
| `(PlayerId, Speed, PlayedAt) INCLUDE (PlayerColor, Result, Rated, PlayerRating, PlayerRatingDiff)` | **Index couvrant** pour les statistiques par cadence : SQL Server répond sans lire la table. |

### Requêtes SQL écrites à la main

La plupart des requêtes passent par LINQ (EF Core génère le SQL). Deux requêtes d'agrégation sont écrites en SQL, plus lisibles ainsi ([`GameRepository.cs`](src/ChessTracker.Infrastructure/Persistence/Repositories/GameRepository.cs)) :

- **Ouvertures les plus jouées** : `GROUP BY` avec agrégation conditionnelle `SUM(CASE WHEN Result = 'Win' ...)` et `TOP (@n)`.
- **Historique du classement** : CTE + fonction de fenêtrage `ROW_NUMBER() OVER (PARTITION BY CAST(PlayedAt AS date) ORDER BY PlayedAt DESC)` pour garder le classement après la dernière partie de chaque jour.

Les valeurs sont interpolées via `Database.SqlQuery<T>($"...")`, qu'EF Core transforme en **paramètres SQL** (`@p0`, `@p1`...) : pas de concaténation, donc pas d'injection SQL.

## API REST

Documentation interactive en développement : **http://localhost:5107/scalar** (OpenAPI : `/openapi/v1.json`). Exemples prêts à l'emploi dans [`ChessTracker.Api.http`](src/ChessTracker.Api/ChessTracker.Api.http).

| Méthode | Route | Description |
|---|---|---|
| `GET` | `/api/players` | Joueurs suivis (nombre de parties, dernière partie, dernier import) |
| `GET` | `/api/players/{username}` | Résumé d'un joueur |
| `POST` | `/api/players/{username}/import?max=100` | Importe jusqu'à `max` parties (1 à 500) depuis Lichess |
| `GET` | `/api/players/{username}/games` | Parties filtrées et paginées : `result`, `color`, `speed`, `opening`, `from`, `to`, `page`, `pageSize` |
| `GET` | `/api/players/{username}/stats?speed=blitz` | Statistiques, toutes cadences ou une seule |
| `DELETE` | `/api/players/{username}` | Supprime le joueur et ses parties |

Les erreurs suivent le format standard `ProblemDetails` (RFC 9457) : `400` (paramètre invalide), `404` (joueur inconnu sur Lichess ou non suivi), `503` (Lichess indisponible ou limite de requêtes atteinte).

## Lancer le projet en local

### Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 24 LTS](https://nodejs.org/) (22.22 minimum)
- SQL Server : **LocalDB** (installé avec Visual Studio, ou via l'installeur SQL Server Express), SQL Server Express/Developer, ou un conteneur Docker

### 1. Base de données et API

```powershell
dotnet tool restore                      # installe dotnet-ef (outil local, version figée)
dotnet run --project src/ChessTracker.Api --launch-profile http
```

L'API écoute sur http://localhost:5107. En développement, les **migrations sont appliquées au démarrage** : la base `ChessTracker` est créée automatiquement.

Pour appliquer les migrations à la main :

```powershell
dotnet ef database update --project src/ChessTracker.Infrastructure --startup-project src/ChessTracker.Api
```

La chaîne de connexion par défaut vise LocalDB (`appsettings.json`). Pour une autre instance, la surcharger sans modifier le code, par exemple avec les secrets utilisateur :

```powershell
dotnet user-secrets set "ConnectionStrings:ChessTracker" "Server=.\SQLEXPRESS;Database=ChessTracker;Trusted_Connection=True;TrustServerCertificate=True" --project src/ChessTracker.Api
```

### 2. Front React

```powershell
cd client
npm install
npm run dev
```

Ouvrir http://localhost:5173 puis importer un pseudo Lichess. Le serveur Vite relaie les appels `/api` vers l'API (même origine côté navigateur, pas de configuration CORS en développement).

### 3. Tests

```powershell
dotnet test
```

## Tests

69 tests xUnit, sans base de données ni accès réseau :

- **Import incrémental** ([`GameImportServiceTests`](tests/ChessTracker.Tests/Core/GameImportServiceTests.cs)) : premier import, nouvelles parties puis historique avec le budget restant, doublons ignorés, joueur inexistant, bornes du paramètre `max`. Un faux client Lichess simule les filtres `since` / `until` / `sort` de la vraie API.
- **Statistiques et consultation** : agrégations par couleur, cadence et ouverture, pagination, conversion en DTO.
- **Client Lichess** : lecture du flux NDJSON, erreurs 404 / 429, construction de l'URL. Le réseau est remplacé par un `HttpMessageHandler` bouchon.
- **Conversion des parties Lichess** : point de vue blanc/noir, nulles, adversaire Stockfish, parties annulées.
- **Filtres de recherche** : les expressions LINQ sont testées sur une liste en mémoire.

Une CI GitHub Actions ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) compile et teste l'API, puis vérifie (lint) et compile le front à chaque push.

## Choix techniques

- **Architecture en couches + repositories + unité de travail.** Les services métier dépendent d'interfaces. Le `DbContext` EF Core sert d'unité de travail : un seul `SaveChanges` par opération, donc une seule transaction.
- **Import incrémental sans trou.** Les nouvelles parties sont demandées dans l'ordre chronologique (`since` + `sort=dateAsc`). Si elles dépassent le budget, l'import suivant reprend exactement au même endroit. Le budget restant sert à remonter l'historique (`until`). Les identifiants déjà en base sont filtrés par sécurité.
- **Lecture en flux (NDJSON).** Lichess renvoie une partie par ligne. Le client les lit au fil de l'eau (`IAsyncEnumerable`) au lieu de charger toute la réponse en mémoire. Le `HttpClient` est typé et géré par `IHttpClientFactory`.
- **LINQ par défaut, SQL quand c'est plus clair.** Filtres, pagination et compteurs restent en LINQ, typés et testables. Les agrégations complexes sont en SQL paramétré.
- **Enums stockés en texte** (`'White'`, `'Win'`) : lisibles dans SQL Server, et robustes si l'ordre de l'enum change.
- **Dates en UTC.** Un convertisseur EF Core rétablit `DateTimeKind.Utc` à la lecture : l'API renvoie des dates ISO 8601 suffixées par `Z`, et le front les affiche dans le fuseau du navigateur.
- **Erreurs métier → `ProblemDetails`** via un `IExceptionHandler`. Les contrôleurs restent fins, et le front affiche directement le message `detail`.
- **Front** : TanStack Query gère le cache, le chargement, les erreurs et le rafraîchissement après un import. L'état des filtres est stocké dans l'URL. La page Statistiques (et Recharts) est chargée à la demande, ce qui divise le bundle initial par deux. L'interface gère les thèmes clair et sombre et s'affiche sur mobile.

## Pistes d'amélioration

- Tests d'intégration de l'API et des requêtes SQL sur une vraie base (`WebApplicationFactory` + Testcontainers SQL Server).
- Import en tâche de fond (`BackgroundService` ou file de messages) pour les gros historiques, avec suivi de progression.
- Authentification (ASP.NET Core Identity / JWT) pour que chaque utilisateur gère sa propre liste de joueurs.
- `docker compose` (API + SQL Server + front) et déploiement (Azure App Service + Azure SQL).
- Tests du front (Vitest + Testing Library).

## Méthode de travail

Projet réalisé avec l'aide d'un assistant IA (Claude Code) utilisé comme binôme de programmation. Les choix d'architecture, le code et les tests ont été relus et discutés, pour pouvoir expliquer chaque décision.

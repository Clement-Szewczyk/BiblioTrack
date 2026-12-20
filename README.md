# BiblioTrack

Application web de suivi de lectures basée sur .NET 10, Blazor, ASP.NET Core, EF Core et .NET Aspire.

📄 **Présentation du projet** : [docs/BiblioTrack-pitch.pdf](docs/BiblioTrack_presentation_14122026.pdf)

## Fonctionnalités

- **Recherche publique** dans Google Books (`GET /api/books/search?query=...`) et page d'accueil avec les derniers livres du catalogue partagé.
- **Bibliothèque personnelle** (utilisateur connecté) : ajout d'un livre depuis la recherche, suivi du statut, de la progression, de la note et de l'avis.
- **Import CSV** (utilisateur connecté) : ajout en masse à partir des ISBN, avec le résultat détaillé par ligne.
- **Collections** (utilisateur connecté) : création d'étagères personnalisées, ajout et retrait de livres de sa bibliothèque, suppression.
- **Administration** (rôle `Admin`) : liste des comptes, activation et désactivation. Un compte désactivé reçoit `403` sur l'API. Un compte apparaît dans la liste dès sa première utilisation de la bibliothèque ou des collections.
- **Authentification** : Keycloak préconfiguré (rôles `User` et `Admin`, client OIDC public avec PKCE, audience d'API).
- **Données** : modèle EF Core SQL Server à cinq entités (`User`, `Book`, `UserBook`, `Collection`, `CollectionBook`) avec migrations.

### Schéma de la base de données

```mermaid
erDiagram
    USERS ||--o{ USER_BOOKS : "possède dans sa bibliothèque"
    BOOKS ||--o{ USER_BOOKS : "est référencé par"
    USERS ||--o{ COLLECTIONS : "crée"
    COLLECTIONS ||--o{ COLLECTION_BOOKS : "contient"
    USER_BOOKS ||--o{ COLLECTION_BOOKS : "est rangé dans"

    USERS {
        Guid Id PK
        string Username
        string Email "optionnel"
        string Role
        bool IsActive
        DateTimeOffset CreatedAt
    }

    BOOKS {
        int Id PK
        string BnfArkId "optionnel, unique"
        string GoogleBooksId "optionnel, unique"
        string Isbn "optionnel"
        string Title
        string Author
        string Publisher "optionnel"
        int PublicationYear "optionnel"
        string CoverUrl "optionnel"
        DateTimeOffset ImportedAt
    }

    USER_BOOKS {
        int Id PK
        Guid UserId FK
        int BookId FK
        string Status
        int CurrentPage
        int TotalPages
        int Rating "optionnel"
        string Review "optionnel"
        DateTimeOffset UpdatedAt
    }

    COLLECTIONS {
        int Id PK
        Guid UserId FK
        string Name
        string Description "optionnelle"
        DateTimeOffset CreatedAt
    }

    COLLECTION_BOOKS {
        int CollectionId PK, FK
        int UserBookId PK, FK
        DateTimeOffset AddedAt
    }
```

`Books` est le catalogue partagé. `UserBooks` relie un utilisateur à un livre et stocke ses informations de lecture personnelles (statut, progression, note et avis). Les collections contiennent ces entrées personnelles via `CollectionBooks`. La clé primaire de `CollectionBooks` est composée de `CollectionId` et `UserBookId`.

### Pages et accès

| Page | Accès |
|---|---|
| `/`, `/search` | Public |
| `/library`, `/library/import`, `/books/{id}`, `/collections` | Utilisateur authentifié |
| `/admin/users` | Rôle `Admin` |

### Endpoints REST

| Endpoint | Accès |
|---|---|
| `GET /api/books/search`, `GET /api/books/{googleBooksId}`, `GET /api/books/recent` | Public |
| `GET`, `POST /api/library/books`, `POST /api/library/books/import`, `PUT /api/library/books/{id}` | Authentifié |
| `GET`, `POST /api/collections`, `DELETE /api/collections/{id}`, `POST /api/collections/{id}/books`, `DELETE /api/collections/{id}/books/{userBookId}` | Authentifié |
| `GET /api/admin/users`, `PUT /api/admin/users/{id}/active` | Rôle `Admin` |

### Importer des livres par CSV

Depuis **Ma bibliothèque**, ouvrez **Importer des livres par CSV** (`/library/import`), puis sélectionnez un fichier CSV contenant les colonnes `code ISBN` et `titre`. Seul l'ISBN sert à rechercher les livres dans Google Books. Le fichier peut contenir jusqu'à 500 livres et faire au maximum 5 Mo. Un [fichier CSV d'exemple](BiblioTrack.Web/wwwroot/books-import-sample.csv) est disponible dans l'application.

Le résultat indique les livres ajoutés, déjà présents, introuvables ou les lignes invalides. Si la recherche Google Books échoue pour une ligne, l'import continue et cette ligne est signalée comme réessayable. En cas d'interruption globale, certains livres peuvent avoir été ajoutés avant l'erreur : vérifiez la bibliothèque avant de relancer l'import.

## Intégration continue

Le workflow GitHub Actions [`.github/workflows/ci.yml`](.github/workflows/ci.yml) restaure, compile et teste la solution à chaque push sur `main` et à chaque pull request. Pour exécuter les mêmes étapes en local :

```bash
dotnet build BiblioTrack.sln --configuration Release
dotnet test BiblioTrack.sln --configuration Release
```

## Prérequis

- SDK .NET 10
- Docker Desktop ou un moteur Docker compatible avec Aspire
- Accès réseau aux images Docker et à l’API Google Books

## Lancement avec Docker Compose

Créer le fichier `.env` à partir du modèle, puis remplacer les mots de passe de développement :

```bash
cp .env.example .env
```

Démarrer les services :

```bash
docker compose up --build
```

L’application est accessible sur <http://localhost:6002>, Keycloak sur <http://localhost:6003> et l’API sur <http://localhost:6001>. Ces ports ne sont publiés que sur l’interface locale (`127.0.0.1`), et leurs numéros ainsi que l’URL publique de Keycloak sont configurables dans `.env` (`WEB_PORT`, `KEYCLOAK_PORT`, `KEYCLOAK_URL` et `API_PORT`). Le compte administrateur Keycloak est `admin` ; son mot de passe est celui de `KEYCLOAK_ADMIN_PASSWORD` dans `.env`. Les données SQL sont conservées dans le volume `sql_data`. En environnement de développement, l’API applique les migrations au démarrage.

### Se connecter à BiblioTrack

Dans l’application, cliquez sur **Se connecter** (ou ouvrez directement <http://localhost:6002/login>). Vous serez redirigé vers Keycloak, puis renvoyé vers BiblioTrack après connexion.

Pour créer un compte, choisissez **S’inscrire** sur la page de connexion Keycloak. Les nouveaux comptes reçoivent automatiquement le rôle `User`. Le compte `admin` configuré ci-dessus sert à administrer Keycloak : ce n’est pas un compte utilisateur BiblioTrack.

Pour accorder les droits d’administration à un utilisateur BiblioTrack, connectez-vous à la console Keycloak sur <http://localhost:6003/admin/> avec le compte `admin`, ouvrez le realm `bibliotrack`, puis choisissez **Users** > l’utilisateur > **Role mapping** > **Assign role** et attribuez le rôle de realm `Admin`. Déconnectez ensuite cet utilisateur de BiblioTrack et reconnectez-le pour renouveler les rôles de sa session.

Si la connexion échoue avec `AuthenticationFailureException: Correlation failed` au retour de Keycloak, le navigateur n’a probablement pas renvoyé le cookie temporaire créé au début de la connexion. Avec Docker Compose, ouvrez toujours l’application à l’adresse <http://localhost:6002> et gardez cette même adresse pendant toute la connexion ; ne passez pas de `localhost` à `127.0.0.1` ni à un autre port. Avec Aspire, utilisez l’adresse de l’application affichée dans le dashboard. Essayez ensuite une fenêtre privée, ou supprimez les cookies du site local puis recommencez depuis **Se connecter**. Ne redémarrez pas l’application pendant la redirection vers Keycloak.

Pour arrêter les services sans supprimer les données :

```bash
docker compose down
```

Le fichier `.env` est ignoré par Git. Ces identifiants sont destinés au développement local ; utilisez un gestionnaire de secrets pour un déploiement.

## Lancement local

Définir des secrets locaux pour SQL Server et l’administrateur Keycloak (les valeurs ne sont pas versionnées) :

```bash
dotnet user-secrets set "Parameters:sql-password" "VOTRE_MOT_DE_PASSE_SQL" --project BiblioTrack.AppHost
dotnet user-secrets set "Parameters:keycloak-admin-password" "VOTRE_MOT_DE_PASSE_KEYCLOAK" --project BiblioTrack.AppHost
```

Puis démarrer l’orchestrateur :

```bash
dotnet run --project BiblioTrack.AppHost
```

Aspire démarre SQL Server, Keycloak, l’API et l’application Blazor. Keycloak importe automatiquement `keycloak/bibliotrack-realm.json` et est accessible sur `http://localhost:8081`. L’utilisateur `admin` utilise le mot de passe configuré ci-dessus. L’inscription est activée dans le realm ; le rôle `Admin` peut être attribué dans la console d’administration Keycloak.

En développement, l’API applique les migrations EF Core au démarrage. Pour en créer une nouvelle :

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add NomDeMigration --project BiblioTrack.ApiService --startup-project BiblioTrack.ApiService
```

## Vérification

```bash
dotnet tool restore
dotnet build BiblioTrack.sln
dotnet test BiblioTrack.sln
```

Pour vérifier si les packages NuGet utilisés par la solution présentent des vulnérabilités connues, y compris dans les dépendances transitives :

```bash
dotnet list BiblioTrack.sln package --vulnerable --include-transitive
```

La recherche Google Books et l’ajout authentifié à une bibliothèque peuvent aussi être appelés depuis `BiblioTrack.ApiService/BiblioTrack.ApiService.http`. Une clé API peut être fournie via la variable d’environnement facultative `GOOGLE_BOOKS_API_KEY`. L’OpenAPI est exposé en développement sur `/openapi/v1.json`.

## Structure

```text
BiblioTrack.AppHost/        Orchestration Aspire (API, Blazor, SQL Server, Keycloak)
BiblioTrack.ServiceDefaults/Configuration partagée Aspire et OpenTelemetry
BiblioTrack.ApiService/     API, services de recherche Google Books, EF Core, migrations et endpoints
BiblioTrack.Contracts/      DTOs partagés entre API et Blazor
BiblioTrack.Web/            Application Blazor et styles isolés par page
BiblioTrack.Tests/          Tests unitaires
keycloak/                   Import du realm de développement
```
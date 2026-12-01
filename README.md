# BiblioTrack

Application web de suivi de lectures basée sur .NET 10, Blazor, ASP.NET Core, EF Core et .NET Aspire.

## Socle actuel

- Solution Aspire : `BiblioTrack.AppHost`, `BiblioTrack.ServiceDefaults`, `BiblioTrack.ApiService`, `BiblioTrack.Web` et `BiblioTrack.Contracts`.
- Page d’accueil avec les derniers livres du catalogue partagé.
- Recherche publique dans le catalogue Google Books (`GET /api/books/search?query=...`).
- Pages de bibliothèque, collections, détail de livre et administration protégées par authentification et rôle.
- Keycloak préconfiguré avec rôles `User` et `Admin`, client OIDC public avec PKCE et audience d’API.
- Modèle EF Core SQL Server avec les cinq entités requises et migration initiale.
- Tests unitaires du parsing des notices SRU.

Les pages privées sont pour le moment des écrans de démarrage : les opérations de suivi, les collections et l’administration des comptes restent à implémenter. L’ajout de résultats Google Books à la bibliothèque n’est pas encore activé dans l’interface.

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

L’application est accessible sur <http://localhost:8083>, Keycloak sur <http://localhost:8081> et l’API sur <http://localhost:8082>. Le compte administrateur Keycloak est `admin` ; son mot de passe est celui de `KEYCLOAK_ADMIN_PASSWORD` dans `.env`. Les données SQL sont conservées dans le volume `sql_data`. En environnement de développement, l’API applique les migrations au démarrage.

### Se connecter à BiblioTrack

Dans l’application, cliquez sur **Se connecter** (ou ouvrez directement <http://localhost:8083/login>). Vous serez redirigé vers Keycloak, puis renvoyé vers BiblioTrack après connexion.

Pour créer un compte, choisissez **S’inscrire** sur la page de connexion Keycloak. Les nouveaux comptes reçoivent automatiquement le rôle `User`. Le compte `admin` configuré ci-dessus sert à administrer Keycloak : ce n’est pas un compte utilisateur BiblioTrack.

Pour accorder les droits d’administration à un utilisateur BiblioTrack, connectez-vous à la console Keycloak sur <http://localhost:8081/admin/> avec le compte `admin`, ouvrez le realm `bibliotrack`, puis choisissez **Users** > l’utilisateur > **Role mapping** > **Assign role** et attribuez le rôle de realm `Admin`. Cet utilisateur pourra alors accéder à la page d’administration de BiblioTrack.

Si la connexion échoue avec `AuthenticationFailureException: Correlation failed` au retour de Keycloak, le navigateur n’a probablement pas renvoyé le cookie temporaire créé au début de la connexion. Avec Docker Compose, ouvrez toujours l’application à l’adresse <http://localhost:8083> et gardez cette même adresse pendant toute la connexion ; ne passez pas de `localhost` à `127.0.0.1` ni à un autre port. Avec Aspire, utilisez l’adresse de l’application affichée dans le dashboard. Essayez ensuite une fenêtre privée, ou supprimez les cookies du site local puis recommencez depuis **Se connecter**. Ne redémarrez pas l’application pendant la redirection vers Keycloak.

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

La recherche Google Books peut aussi être appelée depuis `BiblioTrack.ApiService/BiblioTrack.ApiService.http`. Une clé API peut être fournie via la variable d’environnement facultative `GOOGLE_BOOKS_API_KEY`. L’OpenAPI est exposé en développement sur `/openapi/v1.json`.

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

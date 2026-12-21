# StagePilot

Application web de suivi de candidatures de stage, en C# avec ASP.NET Core (.NET 10).
Elle garde l'historique de chaque candidature et signale celles qu'il faut relancer.

![Candidatures classées par statut](docs/candidatures.png)

## Fonctionnalités

- Tableau Kanban avec glisser-déposer ; seuls les changements de statut autorisés sont acceptés
- Relance proposée après 10 jours sans réponse (délai configurable)
- Entretiens planifiés, notes et historique daté de chaque candidature
- Tableau de bord : taux de réponse, délai moyen, envois par mois, résultats par source
- Annulation du dernier changement de statut
- Recherche et export CSV compatible avec Excel
- Comptes utilisateurs : chacun ne voit que ses candidatures

![Tableau de bord](docs/tableau-de-bord.png)

## Lancer le projet

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/StagePilot.Web
```

Ouvrez http://localhost:5080. En développement, un compte de démonstration est créé avec des entreprises fictives :

- e-mail : `demo@stagepilot.example`
- mot de passe : `stagepilot-demo`

Avec Docker (sans compte de démonstration) :

```bash
docker build -t stagepilot .
docker run -p 8080:8080 -v stagepilot-data:/data stagepilot
```

## Tests

```bash
dotnet test
```

Les tests couvrent le changement de statut, les relances, les statistiques, l'export, les comptes,
le cloisonnement entre utilisateurs et le stockage. GitHub Actions les lance à chaque push.

## Architecture

```
src/
  StagePilot.Core            Règles métier, sans dépendance au web ni au stockage
  StagePilot.Infrastructure  Stockage JSON et hachage des mots de passe
  StagePilot.Web             Pages Razor, API REST, authentification
tests/
  StagePilot.Tests           Tests xUnit
```

`Core` définit les interfaces (`IApplicationRepository`, `IUserRepository`, `IPasswordHasher`) et
`Infrastructure` les implémente. Le stockage peut donc changer sans toucher aux règles métier.

### Parcours d'une candidature

```mermaid
stateDiagram-v2
    [*] --> Brouillon
    Brouillon --> Envoyée
    Envoyée --> Relancée
    Relancée --> Relancée
    Envoyée --> Entretien
    Relancée --> Entretien
    Envoyée --> Offre
    Relancée --> Offre
    Entretien --> Offre
    Offre --> Acceptée
```

Une candidature peut être abandonnée à tout moment, et refusée dès qu'elle est envoyée.

### API

L'API utilise la session du site. Les écritures demandent aussi un jeton anti-CSRF (en-tête `X-CSRF-TOKEN`).

| Méthode | Route | Rôle |
| --- | --- | --- |
| GET | `/api/applications?search=` | Liste et recherche |
| GET | `/api/applications/{id}` | Détail |
| PATCH | `/api/applications/{id}/status` | Changement de statut |
| GET | `/api/stats` | Statistiques |

## Sécurité

- Mots de passe hachés avec PBKDF2, essais limités à 10 par minute et par adresse IP
- Protection CSRF sur tous les formulaires et sur les écritures de l'API
- Politique CSP sans script ni style en ligne
- Liens d'offres limités à `http` et `https`, formules neutralisées dans l'export CSV

## Configuration

Dans `appsettings.json` ou en variables d'environnement :

| Clé | Valeur par défaut |
| --- | --- |
| `Storage__Directory` | `App_Data` |
| `StagePilot__FollowUpAfterDays` | `10` |
| `StagePilot__TimeZone` | `Africa/Casablanca` |
| `StagePilot__DemoAccount` | `false` (`true` en développement) |

## Limites et suite

Les données sont dans des fichiers JSON, relus à chaque requête : c'est adapté à un petit nombre
d'utilisateurs sur un seul serveur. Prochaines étapes : une implémentation Entity Framework Core des
dépôts de données, puis des rappels de relance par e-mail.

## Licence

[MIT](LICENSE). Les polices Bricolage Grotesque et Public Sans sont sous licence SIL Open Font License.

Projet réalisé par Diae BENAMAR.

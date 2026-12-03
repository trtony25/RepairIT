# RepairIT

## Membres du groupe

| Membre | Rôle dans le binôme |
|---|---|
| **Elias** | Étudiant A |
| **Tony** | Étudiant B |

Application de gestion d'un prestataire de **vente et de réparation d'ordinateurs**, développée en C# / .NET 10
sous forme de micro-services (ASP.NET Core Web API) avec un front **Blazor WebAssembly**.

Le projet est livré version par version. Ce document décrit la **version 2 : Clients et Réparations**
(la version 1, catalogue informatique, reste incluse).

---

## Contenu de la version 2

| Attendu du sujet (V2) | Réalisation |
|---|---|
| Gestion des clients (ajouter, modifier, exporter) | `RepairIT.RepairService` : `api/clients` (liste, détail, ajout, modification) et `api/clients/export` (CSV) |
| Gestion des réparations (enregistrer, clôturer) | `api/reparations` : enregistrement au dépôt, changement de statut, annulation, clôture avec montant final |
| Types de réparation et statuts du sujet | Table `TypesReparation` initialisée avec les 9 types du sujet ; statuts `EnAttente`, `Diagnostic`, `EnCours`, `Termine`, `Livre`, `Annule` |
| EF Core avec PostgreSQL (port 5432) | Fournisseur Npgsql pour les 3 services avec base de données |
| Supprimer toutes les références à SQLite | Paquets, chaînes de connexion, migrations et `.gitignore` nettoyés ; migrations régénérées pour PostgreSQL |
| Modifier l'initialisation de la base | Migrations appliquées au démarrage (création automatique de la base), puis données de départ par table |
| Modifier / ajouter les tests unitaires | 88 tests xUnit + Moq (35 en V1) |
| Injection de dépendances, Logging, Configuration | Services par interfaces en `Scoped`, `ILogger<T>` partout, chaînes de connexion et options dans `appsettings.json` |
| Script de lancement | `start.cmd` lance tous les projets (PostgreSQL doit être démarré) |

L'**archivage** des réparations a été retiré du périmètre, comme l'autorise la consigne du 19/11.

Hors périmètre V2 (versions suivantes) : ventes (V3), consommation des APIs par le front, Gateway et écrans
d'administration (V4), Keycloak, sécurisation des rôles et Docker (V5). Le front Blazor est inchangé depuis la V1.

---

## Architecture

```
RepairIT/
├── RepairIT.slnx
├── RepairIT.Client                   Front Blazor WebAssembly (port 5000)
├── RepairIT.CatalogService           Web API catalogue des ordinateurs (port 5001)           ✅ V1, PostgreSQL en V2
├── RepairIT.UserService              Web API utilisateurs (port 5002)                        ✅ V1, PostgreSQL en V2
├── RepairIT.RepairService            Web API clients et réparations (port 5003)              ✅ V2
├── RepairIT.SalesService             Web API ventes et statistiques (port 5004)              squelette → V3
├── RepairIT.AuthentificationService  Web API authentification (port 5005)                    squelette → V5
├── RepairIT.Shared                   Modèles, DTO et utilitaire d'export CSV (classlib)
├── RepairIT.Tests                    Tests unitaires xUnit + Moq
├── coverlet.runsettings              Paramètres de couverture de code
├── start.cmd                         Lancement de tous les projets (Windows)
└── .github/workflows/ci.yml          Intégration continue
```

Chaque Web API suit la même organisation :

```
Controllers/   points d'entrée REST (aucune logique métier)
Services/      interface + implémentation de la logique métier
Data/          DbContext EF Core et initialisation de la base
Migrations/    migrations EF Core générées (PostgreSQL)
```

### Choix techniques

- **PostgreSQL, une base par micro-service** : un seul serveur PostgreSQL (port 5432) héberge
  `repairit_catalogue`, `repairit_utilisateurs` et `repairit_reparations`. Aucun service n'accède à la base d'un
  autre. Les bases sont créées par EF Core (`Migrate()`) au premier démarrage : aucun script SQL à lancer.
- **Clients dans le RepairService** : une réparation référence toujours un client. Les garder dans la même base
  permet une vraie clé étrangère et des requêtes avec `Include` (client et type chargés avec la réparation).
- **Références entre micro-services par identifiant** : `OrdinateurId` (CatalogService) et `UtilisateurId`
  (UserService) sont stockés sans clé étrangère, car ces données vivent dans d'autres bases. Leur vérification par
  appel HTTP viendra avec `HttpClientFactory` et la Gateway (V4).
- **Cycle de vie des réparations** porté par `ReparationService` :
  `EnAttente → Diagnostic → EnCours → Termine → (clôture) Livre`, annulation possible tant que la réparation est
  ouverte. Une réparation livrée ou annulée est clôturée (`DateCloture` renseignée) et ne change plus. La livraison
  passe obligatoirement par la clôture, qui fixe le montant facturé.
- **Résultats métier sans exceptions** : les refus prévus (client inexistant, réparation déjà clôturée...) sont
  renvoyés par un `ResultatOperation<T>` que les contrôleurs traduisent en `400`, `404` ou `409`.
- **Types de réparation** : table de référence (libellé unique) plutôt qu'une énumération, pour que
  l'administrateur puisse la gérer dans une version ultérieure. Elle est initialisée avec les 9 types du sujet.
- **Suppressions restreintes** : `DeleteBehavior.Restrict` empêche de supprimer un client ou un type qui a des
  réparations.
- **Export CSV** (`RepairIT.Shared/Export/ExportCsv`) : séparateur `;`, nombres et dates au format français,
  UTF-8 avec BOM, pour une ouverture directe dans Excel.
- **Dates en UTC** : PostgreSQL (`timestamp with time zone`) n'accepte que des dates UTC ; les services utilisent
  `DateTime.UtcNow`.
- **Configuration** : chaînes de connexion dans `appsettings.json`, remplaçables sans recompiler par variables
  d'environnement (`ConnectionStrings__ReparationsDb`...).
- **Interfaces + injection de dépendances**, **logging structuré** (`{Id}`), **validation** par annotations et
  `[ApiController]`, **énumérations en texte** dans le JSON et en base : inchangés depuis la V1.

---

## Modèle de données

```mermaid
erDiagram
    CLIENTS ||--o{ REPARATIONS : "dépose"
    TYPES_REPARATION ||--o{ REPARATIONS : "catégorise"

    CLIENTS {
        int Id PK
        string Nom "obligatoire, 100 car. max"
        string Prenom "obligatoire, 100 car. max"
        string Telephone "obligatoire, 20 car. max"
        string Email "facultatif"
        string AdressePostale "obligatoire, 250 car. max"
        datetime DateCreation "UTC, fixée par le service"
    }

    TYPES_REPARATION {
        int Id PK
        string Libelle UK "unique"
    }

    REPARATIONS {
        int Id PK
        datetime DateDepot "UTC"
        datetime DateCloture "null tant qu'ouverte"
        string Statut "EnAttente | Diagnostic | EnCours | Termine | Livre | Annule"
        decimal Montant "fixé à la clôture, numeric(10,2)"
        string Description "panne, 1000 car. max"
        int ClientId FK
        int TypeReparationId FK
        int OrdinateurId "id du CatalogService"
        int UtilisateurId "id du UserService"
    }

    ORDINATEURS {
        int Id PK
        string Marque
        string Modele
        string Processeur
        int RamGo
        int StockageGo
        string Type "Portable | Fixe | ToutEnUn | Serveur"
        decimal Prix "numeric(10,2)"
        int QuantiteStock
    }

    UTILISATEURS {
        int Id PK
        string UserKeycloak "valeur par défaut jusqu'à la V5"
        string Nom
        string Prenom
        string Email UK "unique"
        string Role "Gestionnaire | Administrateur"
        bool Actif
    }
```

| Base PostgreSQL | Service | Tables |
|---|---|---|
| `repairit_catalogue` | CatalogService | `Ordinateurs` |
| `repairit_utilisateurs` | UserService | `Utilisateurs` (aucun mot de passe : Keycloak en V5) |
| `repairit_reparations` | RepairService | `Clients`, `TypesReparation`, `Reparations` |

### Données initiales

Au premier démarrage, chaque service applique ses migrations puis insère, si la table est vide :

- **Catalogue** : 5 ordinateurs (Dell, HP, Lenovo, Apple, Asus).
- **Utilisateurs** : 1 administrateur et 4 gestionnaires.
- **Réparations** : 3 clients et les 9 types de réparation du sujet (Diagnostic, Réinstallation Windows, Nettoyage
  complet, Changement écran, Changement SSD, Changement RAM, Changement batterie, Suppression virus, Récupération de
  données).

Pour repartir d'une base vierge : `DROP DATABASE` sur la base concernée. Elle sera recréée au lancement suivant.

---

## API

### Clients — `http://localhost:5003/swagger`

| Méthode | Route | Réponses |
|---|---|---|
| GET | `/api/clients` | 200, liste triée par nom puis prénom |
| GET | `/api/clients/{id}` | 200, 404 |
| POST | `/api/clients` | 201, 400 si invalide |
| PUT | `/api/clients/{id}` | 204, 400, 404 |
| GET | `/api/clients/export` | 200, fichier `clients.csv` |

```json
{ "nom": "Durand", "prenom": "Sophie", "telephone": "0612345678", "email": "sophie.durand@mail.fr", "adressePostale": "12 rue des Lilas, 75011 Paris" }
```

### Réparations — `http://localhost:5003/swagger`

| Méthode | Route | Réponses |
|---|---|---|
| GET | `/api/reparations` | 200, de la plus récente à la plus ancienne, avec client et type |
| GET | `/api/reparations/{id}` | 200, 404 |
| POST | `/api/reparations` | 201 ; 400 si client ou type inexistant |
| PUT | `/api/reparations/{id}/statut` | 200 ; 400 si `Livre` demandé ; 404 ; 409 si déjà clôturée |
| POST | `/api/reparations/{id}/cloture` | 200 ; 404 ; 409 si la réparation n'est pas `Termine` |

```json
POST /api/reparations
{ "clientId": 1, "ordinateurId": 2, "utilisateurId": 2, "typeReparationId": 5, "description": "Le SSD n'est plus détecté" }

PUT /api/reparations/4/statut
{ "statut": "Termine" }

POST /api/reparations/4/cloture
{ "montantFinal": 99.90 }
```

### Catalogue (`:5001`) et utilisateurs (`:5002`)

Inchangés depuis la V1 : CRUD complet sur `api/ordinateurs`, création et consultation sur `api/utilisateurs`
(409 si l'e-mail existe déjà).

### Tous les services

`GET /api/info` renvoie le nom et la version du service (`2.0`), lus dans la configuration.

---

## Lancer le projet

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download) et **PostgreSQL démarré sur le port 5432**
(utilisateur `postgres`, mot de passe `postgres` par défaut).

**Windows, tout en une fois :** exécuter `start.cmd`. Le script compile la solution une fois, puis ouvre chaque
projet dans sa propre console.

**Manuellement :**

```bash
dotnet run --project RepairIT.RepairService            # la base est créée au démarrage
```

Pour un autre compte PostgreSQL, adapter `Username` / `Password` dans les `appsettings.json`, ou les remplacer par
variable d'environnement, par exemple
`ConnectionStrings__ReparationsDb="Host=localhost;Port=5432;Database=repairit_reparations;Username=moi;Password=..."`.

Swagger est actif quel que soit l'environnement (y compris lancé sans le profil `http`) et la racine de chaque
API (`http://localhost:5001/`...) redirige vers son Swagger.

| Projet | URL |
|---|---|
| Front Blazor | http://localhost:5000 |
| Catalogue | http://localhost:5001/swagger |
| Utilisateurs | http://localhost:5002/swagger |
| Clients et réparations | http://localhost:5003/swagger |
| Ventes (squelette) | http://localhost:5004/swagger |
| Authentification (squelette) | http://localhost:5005/swagger |

### Migrations EF Core

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NomDeLaMigration --project RepairIT.RepairService
```

Migrations existantes : `InitialPostgres` (catalogue, utilisateurs), `AjoutClients` puis `AjoutReparations`
(réparations). Elles sont appliquées automatiquement au démarrage.

---

## Tests et couverture

```bash
dotnet test RepairIT.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

- **Outils** : xUnit, Moq, fournisseur EF Core InMemory (une base isolée par test). Les tests n'ont donc **pas
  besoin de PostgreSQL**, ni en local ni dans GitHub Actions.
- **Ce qui est testé (88 tests)** :
  - services métier : catalogue, utilisateurs, clients (normalisation, export), réparations (tout le
    cycle de vie et ses refus) ;
  - contrôleurs : traduction en codes HTTP, avec services simulés par Moq ;
  - initialisation des bases et utilitaire d'export CSV.
- Le front n'est pas testé, conformément à la stratégie de tests du sujet.
- **Exclusions de couverture** (`coverlet.runsettings`) : migrations (code généré) et `Program.cs`.

## Intégration continue

Le workflow `.github/workflows/ci.yml` s'exécute à chaque commit poussé et à chaque Pull Request (CI uniquement,
pas de déploiement) : restauration, compilation, tests, calcul et publication de la couverture (résumé de
l'exécution + rapport HTML en artefact), échec si la couverture des lignes est inférieure à **50 %**.

## Travail en binôme et branches

- `production` : dernière version livrée, branche évaluée.
- `main` : intégration des fonctionnalités terminées.
- Une branche `feature/...` par fonctionnalité et par personne, fusionnée dans `main` (`git merge --no-ff`, pour
  garder la trace de chaque branche dans l'historique), puis `main` est fusionnée dans `production` à la livraison.

Répartition de la V2 :

| Branche | Étudiant | Contenu |
|---|---|---|
| `feature/postgresql` | A | Passage du catalogue et des utilisateurs à PostgreSQL, suppression de SQLite |
| `feature/clients` | B | Modèle Client, base du RepairService, API clients et export CSV, tests |
| `feature/reparations` | A | Réparations, statuts, clôture, tests |
| `feature/docs-v2` | B | `start.cmd`, README |
| `fix/swagger` | A | Correction V1 : Swagger accessible dans tous les environnements |
| `docs/membres` | B | Correction V1 : noms des membres du groupe dans le README |

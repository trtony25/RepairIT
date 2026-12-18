# RepairIT

## Membres du groupe

| Membre | Rôle dans le binôme |
|---|---|
| **Elias** | Étudiant A |
| **Tony** | Étudiant B |

Application de gestion d'un prestataire de **vente et de réparation d'ordinateurs**, développée en C# / .NET 10
sous forme de micro-services (ASP.NET Core Web API) avec un front **Blazor WebAssembly**.

Le projet est livré version par version. Ce document décrit la **version 3 : Gestion commerciale**
(les versions 1, catalogue informatique, et 2, clients et réparations, restent incluses).

---

## Contenu de la version 3

| Attendu du sujet (V3) | Réalisation |
|---|---|
| Enregistrer une vente | `RepairIT.SalesService` : `POST api/ventes`, montant total (quantité × prix unitaire) et date calculés par le service |
| Historique des ventes | `GET api/ventes`, de la plus récente à la plus ancienne, filtrable par période (`?du=2026-12-01&au=2026-12-31`), et export CSV `api/ventes/export` |
| Afficher / exporter le chiffre d'affaires | `GET api/tableau-de-bord/chiffre-affaires` (mois par mois) et `.../chiffre-affaires/export` (CSV avec ligne de total) |
| Afficher / exporter les tops produits vendus | `GET api/tableau-de-bord/top-produits?nombre=5` et `.../top-produits/export` (CSV) |
| Afficher les statistiques de ventes | `GET api/tableau-de-bord/statistiques` : nombre de ventes, quantité vendue, chiffre d'affaires, panier moyen, nombre de clients |
| Gestion du tableau de bord | `GET api/tableau-de-bord` : statistiques, chiffre d'affaires mensuel, top 5 des produits et 5 dernières ventes en un seul appel |
| Utiliser LINQ, Async/Await | Regroupements (`GroupBy`), sommes, tris et filtres en LINQ traduits en SQL par EF Core ; toutes les méthodes de service et de contrôleur sont `async` |
| Modifier / ajouter les tests unitaires | 132 tests xUnit + Moq (88 en V2) |
| Injection de dépendances, Logging, Configuration | `IVenteService` et `IStatistiqueVenteService` en `Scoped`, `ILogger<T>` partout, chaîne de connexion `VentesDb` dans `appsettings.json` |
| Service ventes opérationnel | Base PostgreSQL `repairit_ventes` créée au démarrage, avec 7 ventes de démonstration |
| Script de lancement | `start.cmd` lance tous les projets (PostgreSQL doit être démarré) |

Rappel des versions précédentes : catalogue des ordinateurs et utilisateurs (V1), clients et réparations sur
PostgreSQL (V2). L'**archivage** des réparations a été retiré du périmètre, comme l'autorise la consigne du 19/11.

Hors périmètre V3 (versions suivantes) : écrans Blazor qui consomment les APIs (ventes, tableau de bord), Gateway et
vérification des identifiants entre micro-services (V4), Keycloak, sécurisation des rôles et Docker (V5). Le front
propose déjà, depuis l'accueil et les pages Ventes et Tableau de bord, un lien vers le Swagger des APIs livrées.

---

## Architecture

```
RepairIT/
├── RepairIT.slnx
├── RepairIT.Client                   Front Blazor WebAssembly (port 5000)
├── RepairIT.CatalogService           Web API catalogue des ordinateurs (port 5001)           ✅ V1, PostgreSQL en V2
├── RepairIT.UserService              Web API utilisateurs (port 5002)                        ✅ V1, PostgreSQL en V2
├── RepairIT.RepairService            Web API clients et réparations (port 5003)              ✅ V2
├── RepairIT.SalesService             Web API ventes et tableau de bord (port 5004)           ✅ V3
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
  `repairit_catalogue`, `repairit_utilisateurs`, `repairit_reparations` et `repairit_ventes`. Aucun service n'accède
  à la base d'un autre. Les bases sont créées par EF Core (`Migrate()`) au premier démarrage : aucun script SQL à
  lancer.
- **Clients dans le RepairService** : une réparation référence toujours un client. Les garder dans la même base
  permet une vraie clé étrangère et des requêtes avec `Include` (client et type chargés avec la réparation).
- **Références entre micro-services par identifiant** : `OrdinateurId` (CatalogService) et `UtilisateurId`
  (UserService) sont stockés sans clé étrangère, car ces données vivent dans d'autres bases. Leur vérification par
  appel HTTP viendra avec `HttpClientFactory` et la Gateway (V4).
- **Cycle de vie des réparations** porté par `ReparationService` :
  `EnAttente → Diagnostic → EnCours → Termine → (clôture) Livre`, annulation possible tant que la réparation est
  ouverte. Une réparation livrée ou annulée est clôturée (`DateCloture` renseignée) et ne change plus. La livraison
  passe obligatoirement par la clôture, qui fixe le montant facturé.
- **Ventes indépendantes des autres services** : une vente conserve l'identifiant du client (RepairService), de
  l'ordinateur (CatalogService) et du vendeur (UserService), comme les réparations. Elle garde aussi la
  **désignation** et le **prix unitaire** de l'ordinateur au moment de la vente : l'historique et le top des produits
  restent justes même si le catalogue change ensuite, et le tableau de bord ne dépend d'aucun autre service. La
  vérification des identifiants et la mise à jour du stock à la vente viendront avec `HttpClientFactory` (V4).
- **Montant calculé par le service** : `Montant = Quantite × PrixUnitaire`, jamais fourni par l'appelant. Une vente
  n'est ni modifiée ni supprimée, car elle fait partie du chiffre d'affaires.
- **Statistiques calculées par la base** (`StatistiqueVenteService`) : les requêtes LINQ (`Where`, `GroupBy`, `Sum`,
  `Count`, `OrderByDescending`, `Take`) sont traduites en SQL par EF Core, si bien que seules les lignes agrégées
  sont rapatriées. Le top des produits est classé par quantité vendue, puis par chiffre d'affaires en cas d'égalité.
- **Période facultative** (`PeriodeVentes`) : toutes les routes de l'historique et du tableau de bord acceptent
  `?du=` et `?au=` (dates `AAAA-MM-JJ`, bornes incluses, en UTC). Une période dont le début est après la fin est
  refusée (`400`).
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
    VENTES {
        int Id PK
        datetime DateVente "UTC, fixée par le service"
        decimal Montant "quantité × prix unitaire, numeric(10,2)"
        int Quantite "1 à 1000"
        decimal PrixUnitaire "prix appliqué, numeric(10,2)"
        string Designation "ordinateur au moment de la vente, 150 car. max"
        int ClientId "id du RepairService"
        int UtilisateurId "id du UserService"
        int OrdinateurId "id du CatalogService"
    }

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
| `repairit_ventes` | SalesService | `Ventes` (index sur `DateVente` et `OrdinateurId`) |

### Données initiales

Au premier démarrage, chaque service applique ses migrations puis insère, si la table est vide :

- **Catalogue** : 5 ordinateurs (Dell, HP, Lenovo, Apple, Asus).
- **Utilisateurs** : 1 administrateur et 4 gestionnaires.
- **Réparations** : 3 clients et les 9 types de réparation du sujet (Diagnostic, Réinstallation Windows, Nettoyage
  complet, Changement écran, Changement SSD, Changement RAM, Changement batterie, Suppression virus, Récupération de
  données).
- **Ventes** : 7 ventes réparties sur les trois derniers mois, qui reprennent les ordinateurs, clients et
  gestionnaires des autres bases, pour que l'historique et le tableau de bord soient remplis dès le premier lancement.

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

### Ventes — `http://localhost:5004/swagger`

| Méthode | Route | Réponses |
|---|---|---|
| GET | `/api/ventes?du=&au=` | 200, historique de la plus récente à la plus ancienne ; 400 si période incohérente |
| GET | `/api/ventes/{id}` | 200, 404 |
| POST | `/api/ventes` | 201 avec montant et date calculés ; 400 si invalide |
| GET | `/api/ventes/export?du=&au=` | 200, fichier `ventes.csv` |

```json
POST /api/ventes
{ "clientId": 2, "utilisateurId": 3, "ordinateurId": 4, "designation": "Apple MacBook Air 13 M3", "quantite": 2, "prixUnitaire": 1499.00 }
```

### Tableau de bord — `http://localhost:5004/swagger`

Toutes les routes acceptent la période facultative `?du=AAAA-MM-JJ&au=AAAA-MM-JJ` (400 si le début est après la fin).

| Méthode | Route | Contenu |
|---|---|---|
| GET | `/api/tableau-de-bord` | Statistiques, chiffre d'affaires mensuel, top 5 des produits et 5 dernières ventes |
| GET | `/api/tableau-de-bord/statistiques` | Nombre de ventes, quantité vendue, chiffre d'affaires, panier moyen, nombre de clients |
| GET | `/api/tableau-de-bord/chiffre-affaires` | Chiffre d'affaires et nombre de ventes, mois par mois |
| GET | `/api/tableau-de-bord/chiffre-affaires/export` | Fichier `chiffre-affaires.csv`, avec une ligne de total |
| GET | `/api/tableau-de-bord/top-produits?nombre=5` | Ordinateurs les plus vendus (`nombre` de 1 à 50, sinon 400) |
| GET | `/api/tableau-de-bord/top-produits/export?nombre=5` | Fichier `top-produits.csv` |

```json
GET /api/tableau-de-bord/statistiques
{ "nombreVentes": 7, "quantiteVendue": 12, "chiffreAffaires": 12078.00, "panierMoyen": 1725.43, "nombreClients": 3 }
```

### Catalogue (`:5001`) et utilisateurs (`:5002`)

Inchangés depuis la V1 : CRUD complet sur `api/ordinateurs`, création et consultation sur `api/utilisateurs`
(409 si l'e-mail existe déjà).

### Tous les services

`GET /api/info` renvoie le nom et la version du service (`3.0`), lus dans la configuration.

---

## Lancer le projet

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download) et **PostgreSQL démarré sur le port 5432**
(utilisateur `postgres`, mot de passe `postgres` par défaut).

**Windows, tout en une fois :** exécuter `start.cmd`. Le script compile la solution une fois, puis ouvre chaque
projet dans sa propre console.

**Manuellement :**

```bash
dotnet run --project RepairIT.SalesService             # la base est créée au démarrage
```

Pour un autre compte PostgreSQL, adapter `Username` / `Password` dans les `appsettings.json`, ou les remplacer par
variable d'environnement, par exemple
`ConnectionStrings__VentesDb="Host=localhost;Port=5432;Database=repairit_ventes;Username=moi;Password=..."`.

Swagger est actif quel que soit l'environnement (y compris lancé sans le profil `http`) et la racine de chaque
API (`http://localhost:5001/`...) redirige vers son Swagger.

| Projet | URL |
|---|---|
| Front Blazor | http://localhost:5000 |
| Catalogue | http://localhost:5001/swagger |
| Utilisateurs | http://localhost:5002/swagger |
| Clients et réparations | http://localhost:5003/swagger |
| Ventes et tableau de bord | http://localhost:5004/swagger |
| Authentification (squelette) | http://localhost:5005/swagger |

### Migrations EF Core

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NomDeLaMigration --project RepairIT.SalesService
```

Migrations existantes : `InitialPostgres` (catalogue, utilisateurs), `AjoutClients` puis `AjoutReparations`
(réparations), `InitialVentes` (ventes). Elles sont appliquées automatiquement au démarrage.

---

## Tests et couverture

```bash
dotnet test RepairIT.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

- **Outils** : xUnit, Moq, fournisseur EF Core InMemory (une base isolée par test). Les tests n'ont donc **pas
  besoin de PostgreSQL**, ni en local ni dans GitHub Actions.
- **Ce qui est testé (132 tests)** :
  - services métier : catalogue, utilisateurs, clients (normalisation, export), réparations (tout le
    cycle de vie et ses refus), ventes (montant calculé, historique, filtre par période, export) et statistiques
    (indicateurs, chiffre d'affaires mensuel, top produits, tableau de bord, exports) ;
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
- Une branche `feature/...` par fonctionnalité, fusionnée dans `main` par un commit de merge (pour garder la trace
  de chaque branche dans l'historique), puis `main` est fusionnée dans `production` à la livraison.
- Depuis la V3, chaque fusion passe par une **Pull Request** sur GitHub : une par branche de fonctionnalité vers
  `main`, puis une Pull Request `main` → `production` pour livrer la version. La CI s'exécute sur chacune.

Répartition de la V3 (réalisée par Tony) :

| Branche | Contenu |
|---|---|
| `feature/ventes` | Modèle `Vente`, base `repairit_ventes`, enregistrement, historique et export des ventes, tests |
| `feature/tableau-de-bord` | Statistiques, chiffre d'affaires, top produits, API du tableau de bord et exports, tests |
| `feature/docs-v3` | Version 3.0 des services, `start.cmd`, liens du front vers l'API des ventes, README |

Répartition de la V2 :

| Branche | Étudiant | Contenu |
|---|---|---|
| `feature/postgresql` | A | Passage du catalogue et des utilisateurs à PostgreSQL, suppression de SQLite |
| `feature/clients` | B | Modèle Client, base du RepairService, API clients et export CSV, tests |
| `feature/reparations` | A | Réparations, statuts, clôture, tests |
| `feature/docs-v2` | B | `start.cmd`, README |
| `fix/swagger` | A | Correction V1 : Swagger accessible dans tous les environnements |
| `docs/membres` | B | Correction V1 : noms des membres du groupe dans le README |

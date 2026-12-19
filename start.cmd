@echo off
REM ==========================================================================
REM  RepairIT - Lancement de tous les projets en une seule fois (Windows)
REM  Chaque service s'ouvre dans sa propre fenetre de console.
REM ==========================================================================
cd /d "%~dp0"

REM Depuis la V2, les micro-services utilisent PostgreSQL. Un serveur PostgreSQL doit
REM deja ecouter sur localhost:5432 (utilisateur postgres / mot de passe postgres,
REM voir les appsettings.json). Les bases sont creees au demarrage des services
REM (V3 : la base repairit_ventes du SalesService s'ajoute aux trois autres).
echo Prerequis : PostgreSQL demarre sur localhost:5432.

REM Une seule compilation de toute la solution avant le lancement :
REM evite que les services compilent RepairIT.Shared en meme temps.
echo Compilation de la solution RepairIT...
dotnet build RepairIT.slnx
if errorlevel 1 (
    echo La compilation a echoue, lancement annule.
    pause
    exit /b 1
)

start "RepairIT.CatalogService (5001)"         dotnet run --no-build --project RepairIT.CatalogService --launch-profile http
start "RepairIT.UserService (5002)"            dotnet run --no-build --project RepairIT.UserService --launch-profile http
start "RepairIT.RepairService (5003)"          dotnet run --no-build --project RepairIT.RepairService --launch-profile http
start "RepairIT.SalesService (5004)"           dotnet run --no-build --project RepairIT.SalesService --launch-profile http
start "RepairIT.AuthentificationService (5005)" dotnet run --no-build --project RepairIT.AuthentificationService --launch-profile http
start "RepairIT.Client (5000)"                 dotnet run --no-build --project RepairIT.Client --launch-profile http

echo.
echo Front Blazor        : http://localhost:5000
echo Catalogue (Swagger) : http://localhost:5001/swagger
echo Utilisateurs        : http://localhost:5002/swagger
echo Clients/Reparations : http://localhost:5003/swagger
echo Ventes et stats     : http://localhost:5004/swagger
echo Authentification    : http://localhost:5005/swagger
echo PostgreSQL          : localhost:5432 (bases repairit_catalogue, repairit_utilisateurs, repairit_reparations, repairit_ventes)

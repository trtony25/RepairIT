using Microsoft.Extensions.Options;
using RepairIT.Shared.Configuration;

// Squelette du micro-service AuthentificationService (délégation d'authentification à Keycloak).
// Créé en V1 pour poser l'architecture cible ; ses fonctionnalités arrivent en V5.
var builder = WebApplication.CreateBuilder(args);

// Configuration : la section "Application" est exposée via IOptions<ApplicationOptions>
builder.Services.Configure<ApplicationOptions>(builder.Configuration.GetSection(ApplicationOptions.Section));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Swagger : http://localhost:5005/swagger
// Activé quel que soit l'environnement (Development, Production...) : l'API reste testable
// même si le service est lancé sans le profil "http" (exécutable, autre profil Visual Studio...).
app.UseSwagger();
app.UseSwaggerUI();

// La racine du service redirige vers Swagger (route masquée dans la documentation)
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapControllers();

// GET api/info : permet de vérifier que le service tourne et quelle version est déployée
app.MapGet("/api/info", (IOptions<ApplicationOptions> options) => options.Value);

app.Run();

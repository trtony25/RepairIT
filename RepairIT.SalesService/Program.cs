using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RepairIT.SalesService.Data;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Configuration;

// Micro-service SalesService : enregistrement des ventes, historique et statistiques (V3).
var builder = WebApplication.CreateBuilder(args);

// Configuration : la section "Application" est exposée via IOptions<ApplicationOptions>
builder.Services.Configure<ApplicationOptions>(builder.Configuration.GetSection(ApplicationOptions.Section));

// EF Core + PostgreSQL (port 5432) : la chaîne de connexion vient de appsettings.json.
// Elle peut être remplacée par la variable d'environnement ConnectionStrings__VentesDb.
builder.Services.AddDbContext<VenteContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("VentesDb")));

// Injection de dépendances : Scoped, comme le DbContext dont les services dépendent
builder.Services.AddScoped<IVenteService, VenteService>();
builder.Services.AddScoped<IStatistiqueVenteService, StatistiqueVenteService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Initialisation de la base (migrations + ventes de démonstration) avant de servir les requêtes
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<VenteContext>();
    VenteDbInitializer.Initialiser(context, app.Logger);
}

// Swagger : http://localhost:5004/swagger
// Activé quel que soit l'environnement (Development, Production...) : l'API reste testable
// même si le service est lancé sans le profil "http" (exécutable, autre profil Visual Studio...).
app.UseSwagger();
app.UseSwaggerUI();

// La racine du service redirige vers Swagger (route masquée dans la documentation)
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapControllers();

// GET api/info : nom et version du service, lus dans la configuration
app.MapGet("/api/info", (IOptions<ApplicationOptions> options) => options.Value);

app.Run();

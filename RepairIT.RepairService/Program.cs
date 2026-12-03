using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RepairIT.RepairService.Data;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Configuration;

// Micro-service RepairService : gestion des clients et des réparations (V2).
var builder = WebApplication.CreateBuilder(args);

// Configuration : la section "Application" est exposée via IOptions<ApplicationOptions>
builder.Services.Configure<ApplicationOptions>(builder.Configuration.GetSection(ApplicationOptions.Section));

// EF Core + PostgreSQL (port 5432) : la chaîne de connexion vient de appsettings.json.
// Elle peut être remplacée par la variable d'environnement ConnectionStrings__ReparationsDb.
builder.Services.AddDbContext<ReparationContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ReparationsDb")));

// Injection de dépendances : Scoped, comme le DbContext dont les services dépendent
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IReparationService, ReparationService>();

// Les énumérations circulent en texte dans le JSON
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Initialisation de la base (migrations + données de départ) avant de servir les requêtes
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ReparationContext>();
    ReparationDbInitializer.Initialiser(context, app.Logger);
}

// Swagger : http://localhost:5003/swagger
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

using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RepairIT.CatalogService.Data;
using RepairIT.CatalogService.Services;
using RepairIT.Shared.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Configuration : la section "Application" est exposée via IOptions<ApplicationOptions>
builder.Services.Configure<ApplicationOptions>(builder.Configuration.GetSection(ApplicationOptions.Section));

// EF Core + PostgreSQL (port 5432) : la chaîne de connexion vient de appsettings.json (pas codée en dur).
// Elle peut être remplacée sans recompiler par la variable d'environnement ConnectionStrings__CatalogueDb.
builder.Services.AddDbContext<CatalogueContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("CatalogueDb")));

// Injection de dépendances : Scoped, comme le DbContext dont le service dépend
builder.Services.AddScoped<IOrdinateurService, OrdinateurService>();

// Les énumérations (TypeOrdinateur) circulent en texte dans le JSON : "Portable" plutôt que 0
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Initialisation de la base (migrations + données de départ) avant de servir les requêtes
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CatalogueContext>();
    CatalogueDbInitializer.Initialiser(context, app.Logger);
}

// Swagger : http://localhost:5001/swagger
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

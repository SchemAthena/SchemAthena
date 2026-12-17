using System.Text;
using Schemathena;
using Schemathena.App.Commands;
using Schemathena.Core;

const string Usage = @"SchemAthena — dictionnaire de données et diagrammes.

  schemathena [serve]                         lance le site (http://localhost:5080, --urls pour changer)
  schemathena import <dossier|zip> [--replace]   charge un modèle (format « model/ ») dans la base
  schemathena export <dossier|fichier.zip>       écrit la base au format « model/ »
  schemathena version [--comment <texte>] [--version <numéro>] [--dry-run] [--force]
  schemathena sync <utilisateur> <hote:port/service> <SCHEMA1[,SCHEMA2…]> [--dry-run] [--prune]
      Lit le catalogue Oracle (lecture seule) ; mot de passe demandé, ou variable ORACLE_PASSWORD.
  schemathena sync-csv <dossier des CSV> <SCHEMA1[,SCHEMA2…]> [--dry-run] [--prune]
  schemathena normalize-schemas                  applique « schema-names » aux tables déjà dans la base

Base utilisée (toutes commandes) :
  --data <dossier>        dossier de la base embarquée (défaut : « data » à côté de l'application)
  --db <connexion>        chaîne de connexion
  --provider <nom>        moteur de base (défaut : sqlite)";

// options communes : traduites en réglages « Schemathena:* »
var settings = new Dictionary<string, string?>();
var rest = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    var key = args[i] switch { "--data" => "DataDirectory", "--db" => "ConnectionString", "--provider" => "Provider", _ => null };
    if (key == null) { rest.Add(args[i]); continue; }
    if (++i >= args.Length) return Help($"Valeur manquante après {args[i - 1]}.");
    settings[SchemathenaOptions.Section + ":" + key] = key == "DataDirectory" ? Path.GetFullPath(args[i]) : args[i];
}

var command = rest.Count == 0 || rest[0].StartsWith("--") ? "serve" : rest[0];
if (command == rest.FirstOrDefault()) rest.RemoveAt(0);
if (command is "help" or "-h" || rest.Contains("--help")) return Help();

if (command == "serve")
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = rest.ToArray(), ContentRootPath = AppContext.BaseDirectory });
    builder.Configuration.AddInMemoryCollection(settings);
    builder.WebHost.UseStaticWebAssets();
    builder.AddSchemathena();
    var app = builder.Build();
    if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.MapSchemathena(app.Configuration["Schemathena:Path"] ?? "");
    app.Services.GetRequiredService<ModelStore>();   // base ouverte dès le démarrage : une erreur apparaît tout de suite
    app.Run();
    return 0;
}

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .AddInMemoryCollection(settings)
    .Build();
var options = config.GetSection(SchemathenaOptions.Section).Get<SchemathenaOptions>() ?? new SchemathenaOptions();
var flags = rest.Where(a => a.StartsWith("--")).ToHashSet();
bool dry = flags.Contains("--dry-run"), prune = flags.Contains("--prune");

ModelStore Open()
{
    SchemathenaOptions.RejectOldSection(config);
    var documents = options.OpenStore(AppContext.BaseDirectory);
    return new ModelStore(documents);
}

try
{
    var pos = rest.Where(a => !a.StartsWith("--")).ToArray();
    return command switch
    {
        "import" when pos.Length == 1 => Transfer.Import(Open(), pos[0], flags.Contains("--replace")),
        "export" when pos.Length == 1 => Transfer.Export(Open(), pos[0]),
        "version" => VersionCommand.Run(Open(), rest),
        "sync" when pos.Length == 3 => SyncCommand.Oracle(Open(), pos[0], Environment.GetEnvironmentVariable("ORACLE_PASSWORD") ?? ReadPassword($"Mot de passe de {pos[0]} : "), pos[1], pos[2], dry, prune),
        "sync-csv" when pos.Length == 2 => SyncCommand.Csv(Open(), pos[0], pos[1], dry, prune),
        "normalize-schemas" when pos.Length == 0 => SchemaMigration.Run(Open()),
        _ => Help("Commande ou arguments non reconnus : " + command),
    };
}
catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or InvalidDataException or System.Text.Json.JsonException or System.Data.Common.DbException)
{
    Console.Error.WriteLine("Erreur : " + e.Message);
    return 1;
}

static int Help(string? error = null)
{
    if (error != null) Console.Error.WriteLine(error + "\n");
    Console.WriteLine(Usage);
    return error == null ? 0 : 1;
}

static string ReadPassword(string prompt)
{
    Console.Write(prompt);
    var sb = new StringBuilder();
    while (true)
    {
        var k = Console.ReadKey(intercept: true);
        if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return sb.ToString(); }
        if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) sb.Length--; }
        else if (k.KeyChar != '\0') sb.Append(k.KeyChar);
    }
}

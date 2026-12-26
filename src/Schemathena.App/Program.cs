using System.Text;
using Schemathena;
using Schemathena.App;
using Schemathena.App.Commands;
using Schemathena.Core;

// langue des messages : réglage Schemathena:Language (appsettings.json, variable d'environnement) ou option --lang
var language = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables().Build()["Schemathena:Language"];
Texts.DefaultLanguage = Texts.Normalize(language) ?? "fr";
Texts.Use(language);

// options communes : traduites en réglages « Schemathena:* »
var settings = new Dictionary<string, string?>();
var rest = new List<string>();
var connectorId = "oracle";
for (var i = 0; i < args.Length; i++)
{
    var key = args[i] switch { "--data" => "DataDirectory", "--db" => "ConnectionString", "--provider" => "Provider", "--lang" => "Language", _ => null };
    if (args[i] == "--connector")
    {
        if (++i >= args.Length) return Help(Texts.Tr("cli.missingValue", args[i - 1]));
        connectorId = args[i];
        continue;
    }
    if (key == null) { rest.Add(args[i]); continue; }
    if (++i >= args.Length) return Help(Texts.Tr("cli.missingValue", args[i - 1]));
    settings[SchemathenaOptions.Section + ":" + key] = key == "DataDirectory" ? Path.GetFullPath(args[i]) : args[i];
    if (key == "Language") { Texts.DefaultLanguage = Texts.Normalize(args[i]) ?? Texts.DefaultLanguage; Texts.Use(args[i]); }
}

var command = rest.Count == 0 || rest[0].StartsWith("--") ? "serve" : rest[0];
if (command == rest.FirstOrDefault()) rest.RemoveAt(0);
if (command is "help" or "-h" || rest.Contains("--help")) return Help();

if (command == "serve")
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = rest.ToArray(), ContentRootPath = AppContext.BaseDirectory });
    builder.Configuration.AddInMemoryCollection(settings);
    builder.WebHost.UseStaticWebAssets();
    var data = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Schemathena:DataDirectory"] ?? "data");
    if (LocalCertificate.Find(builder.Configuration, Path.Combine(data, "https")) is { } certificate)
        builder.WebHost.ConfigureKestrel(k => k.ConfigureHttpsDefaults(h => h.ServerCertificate = certificate));
    builder.WebHost.ConfigureKestrel(k => k.ConfigureEndpointDefaults(HttpOnHttpsPort.Redirect));
    builder.AddSchemathena();
    foreach (var connector in Schemathena.App.Connectors.All) builder.Services.AddSingleton(connector);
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
        "sync" when pos.Length == 3 => SyncCommand.Database(Open(), connectorId, pos[0], () => ReadPassword(Texts.Tr("cli.password", pos[0])), pos[1], pos[2], dry, prune),
        "sync-csv" when pos.Length == 2 => SyncCommand.Csv(Open(), pos[0], pos[1], dry, prune),
        "normalize-schemas" when pos.Length == 0 => SchemaMigration.Run(Open()),
        _ => Help(Texts.Tr("cli.unknownCommand", command)),
    };
}
catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or InvalidDataException or TimeoutException or System.Text.Json.JsonException or System.Data.Common.DbException)
{
    Console.Error.WriteLine(Texts.Tr("cli.error", e.Message));
    return 1;
}

static int Help(string? error = null)
{
    if (error != null) Console.Error.WriteLine(error + "\n");
    Console.WriteLine(Texts.Tr("cli.usage"));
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

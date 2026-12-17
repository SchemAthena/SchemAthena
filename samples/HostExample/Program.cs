// Intégrer StructuraDB dans une application ASP.NET Core existante : deux lignes.
using StructuraDB;

var builder = WebApplication.CreateBuilder(args);
builder.AddStructuraDB(o =>
{
    // o.CanEdit = ctx => ctx.User.IsInRole("dba");   // vos propres règles de droit
});

var app = builder.Build();
app.MapGet("/", () => Results.Content("<h1>Mon application</h1><a href=\"/structura/\">Dictionnaire de données</a>", "text/html; charset=utf-8"));
app.MapStructuraDB("/structura");
app.Run();

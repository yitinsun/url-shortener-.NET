using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using UrlShortener.Api;
using UrlShortener.Api.Data;
using UrlShortener.Api.Repositories;
using UrlShortener.Api.Scheduling;
using UrlShortener.Api.Services;
using UrlShortener.Api.Web;

var builder = WebApplication.CreateBuilder(args);
var settings = AppSettings.Load(builder.Configuration);
builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(TimeProvider.System);

if (!settings.IsTest)
{
    var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
    builder.Services.AddDbContext<UrlShortenerDbContext>(options =>
        options.UseMySql(settings.ConnectionString(), serverVersion));
}

builder.Services.AddScoped<IUrlMappingRepository, UrlMappingRepository>();
builder.Services.AddScoped<UrlShortenerService>();
builder.Services.AddHostedService<ExpiredMappingCleanupService>();
ApiDocs.Add(builder, settings);

var app = builder.Build();

if (settings.IsProd)
{
    await DatabaseBootstrap.VerifyProdAsync(settings);
}
else if (!settings.IsTest)
{
    await DatabaseBootstrap.ApplyDevSchemaAsync(settings);
}

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (DbException)
    {
        await ApiErrors.Json(503, "The database is unavailable").ExecuteAsync(context);
    }
    catch (SanitizationException exception)
    {
        await ApiErrors.Json(400, exception.Message).ExecuteAsync(context);
    }
});

app.UseMiddleware<LegalPathMiddleware>();
app.UseMiddleware<SanitizeMiddleware>();
ApiDocs.Use(app, settings);
ShortenEndpoints.Map(app);
app.Run();

public partial class Program;

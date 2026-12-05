using System.Text;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace UrlShortener.Api.Web;

public static class ApiDocs
{
    public const string Title = "URL Shortener API";
    public const string Version = "0.1.0";

    public static void Add(WebApplicationBuilder builder, AppSettings settings)
    {
        if (!settings.DocsEnabled)
        {
            return;
        }

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = Title,
                Version = Version,
                Description = "Create a short code from a long HTTP(S) URL and redirect that code.",
            });
            options.DocumentFilter<ApiDocumentFilter>();
        });
    }

    public static void Use(WebApplication app, AppSettings settings)
    {
        if (!settings.DocsEnabled)
        {
            return;
        }

        app.Use(async (context, next) =>
        {
            if (HttpMethods.IsGet(context.Request.Method) && context.Request.Path == "/docs")
            {
                context.Request.Path = "/docs/index.html";
            }

            await next(context);
        });
        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = "docs";
            options.DocumentTitle = $"{Title} {Version}";
            options.HeadContent = "<base href=\"/docs/\">";
            options.SwaggerEndpoint("/openapi.json", $"{Title} {Version}");
        });
        app.MapGet("/openapi.json", (ISwaggerProvider provider) =>
        {
            var document = provider.GetSwagger("v1");
            var buffer = new StringBuilder();
            using (var writer = new StringWriter(buffer))
            {
                document.SerializeAsV3(new OpenApiJsonWriter(writer));
            }

            return Results.Content(buffer.ToString(), "application/json");
        }).ExcludeFromDescription();
    }
}

internal sealed class ApiDocumentFilter(AppSettings settings) : IDocumentFilter
{
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        foreach (var key in document.Paths.Keys.Where(key => key != "/api/v1/shorten").ToArray())
        {
            document.Paths.Remove(key);
        }

        document.Servers ??= [];
        document.Servers.Clear();
        document.Servers.Add(new OpenApiServer { Url = settings.BaseUrl });
        document.Components?.SecuritySchemes?.Clear();

        if (!document.Paths.TryGetValue("/api/v1/shorten", out var item) || item.Operations is null)
        {
            return;
        }

        if (!item.Operations.TryGetValue(HttpMethod.Post, out var operation) || operation is null)
        {
            return;
        }

        operation.Responses?.Remove("200");
        operation.Security?.Clear();
    }
}

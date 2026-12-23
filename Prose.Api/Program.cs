using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Prose.Api.Common.Diagnostics;
using Prose.Api.Common.Options;
using Prose.Api.Common.Routing;
using Prose.Api.Common.Services;
using Prose.Api.Common.Validation;
using Prose.Api.Data;
using Prose.Api.Data.Caching;
using Prose.Api.Data.Diagnostics;
using Prose.Api.Features.Authentication;
using Scalar.AspNetCore;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter());
});

builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
    options.LowercaseQueryStrings = true;
});

builder.Services
    .AddApiVersioning(options =>
    {
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'V";
        options.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi(options =>
    {
        options.Document.CreateSchemaReferenceId = info =>
        {
            var id = OpenApiOptions.CreateDefaultSchemaReferenceId(info);

            if (info.Type.DeclaringType is { Name: string name })
            {
                return $"{name}{id}";
            }
            return id;
        };
        options.Document.AddSchemaTransformer((schema, context, ct) =>
        {
            var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type)
                ?? context.JsonTypeInfo.Type;

            if (!type.IsEnum) return Task.CompletedTask;

            schema.Type = JsonSchemaType.String;

            schema.Enum =
            [
                .. Enum.GetNames(type).Select(name => JsonValue.Create(name))
            ];
            return Task.CompletedTask;
        });
        options.Document.AddOperationTransformer((operation, context, ct) =>
        {
            if (operation.Parameters is null) return Task.CompletedTask;

            foreach (var parameter in operation.Parameters)
            {
                if (parameter is OpenApiParameter { Name: string name } param)
                {
                    param.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
                }
            }
            return Task.CompletedTask;
        });
    });

var assembly = typeof(Program).Assembly;

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddOptionsFromAssembly(assembly);

builder.Services.AddServicesFromAssembly(assembly);

builder.Services.AddEndpointsFromAssembly(assembly);

builder.Services.AddEndpointConfigurationsFromAssembly(assembly);

builder.Services.AddValidatorsFromAssembly(
    assembly,
    includeInternalTypes: true);

builder.Services.AddMediator(options =>
{
    options.Assemblies = [typeof(Program)];
    options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.GenerateTypesAsInternal = true;
});

AuthenticationDependencyInjectionExtensions
    .AddAuthentication(builder.Services)
    .AddAuthorization();

FusionCacheDependencyInjectionExtensions
    .AddFusionCache(builder.Services)
    .AddProseDbContext(builder.Configuration);

builder.Services
    .AddHealthChecks()
    .AddSelfHealthCheck()
    .AddProseDbHealthCheck(builder.Configuration);

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi()
       .WithDocumentPerVersion();

    app.MapScalarApiReference(options =>
    {
        var descriptions = app.DescribeApiVersions();

        var latest = descriptions[^1];

        foreach (var description in descriptions)
        {
            options.AddDocument(
                description.GroupName,
                description.GroupName,
                isDefault: description == latest);
        }
    });

    app.MapGet("/", () => Results.Redirect("/scalar"))
       .ExcludeFromDescription();
}

app.UseAuthentication()
   .UseAuthorization();

app.MapHealthChecks();

app.MapEndpointConfigurations(
    app.NewVersionedApi()
       .MapGroup("v{version:apiVersion}"));

app.Run();

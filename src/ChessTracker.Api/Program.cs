using System.Text.Json;
using System.Text.Json.Serialization;
using ChessTracker.Api.Errors;
using ChessTracker.Core;
using ChessTracker.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // Enums sérialisés en texte : "white", "win"... plutôt que 0, 1.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddCore();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                // Document OpenAPI : /openapi/v1.json
    app.MapScalarApiReference();     // Documentation interactive : /scalar

    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        await app.Services.MigrateDatabaseAsync();
    }
}
else
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();

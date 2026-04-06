/*using TeamsAutoJoin.Application.Interfaces;
using TeamsAutoJoin.Infrastructure.Services;
using TeamsAutoJoin.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------
// Services
// -----------------------------

// Controllers (necesario para API endpoints como /api/messages)
builder.Services.AddControllers();

// HttpClient para Microsoft Graph Auth
builder.Services.AddHttpClient<IGraphAuthService, GraphAuthService>();

// Servicio para obtener usuarios del tenant
builder.Services.AddHttpClient<IGraphUserService, GraphUserService>();

// Servicio para obtener reuniones
builder.Services.AddHttpClient<IGraphMeetingService, GraphMeetingService>();

// Servicio que revisa reuniones automáticamente
builder.Services.AddHostedService<AutoJoinMeetingsService>();

//builder.Services.AddHttpClient<IGraphCallService, GraphCallService>();
builder.Services.AddSingleton<GraphCallService>();

builder.Services.AddSingleton<AudioRecordingService>();
builder.Services.AddSingleton<BrowserMeetingService>();


// OpenAPI (Swagger)
builder.Services.AddOpenApi();

var app = builder.Build();


// -----------------------------
// Middleware
// -----------------------------

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();


// 👇 habilita todos los controllers
app.MapControllers();


// -----------------------------
// Endpoint de prueba
// -----------------------------

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm",
    "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();

    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();


// -----------------------------
// Record ejemplo
// -----------------------------

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

*/
using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Bot.Connector.Authentication;

// Namespaces de tus propias clases
using TeamsAutoJoin.Infrastructure.Bots;
using TeamsAutoJoin.Application.Interfaces;
using TeamsAutoJoin.Infrastructure.Services;
using TeamsAutoJoin.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Servicios base
builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Bot Framework
builder.Services.AddSingleton<BotFrameworkAuthentication,
    ConfigurationBotFrameworkAuthentication>();
builder.Services.AddSingleton<IBotFrameworkHttpAdapter, AdapterWithErrorHandler>();
builder.Services.AddTransient<IBot, TeamsBot>();

// Servicios de Graph (los que tenías antes)
builder.Services.AddHttpClient<IGraphAuthService, GraphAuthService>();
builder.Services.AddHttpClient<IGraphUserService, GraphUserService>();
builder.Services.AddHttpClient<IGraphMeetingService, GraphMeetingService>();
builder.Services.AddHostedService<AutoJoinMeetingsService>();
builder.Services.AddSingleton<GraphCallService>();
builder.Services.AddSingleton<BrowserMeetingService>();
builder.Services.AddHttpClient<GraphCallService>();
builder.Services.AddHttpClient<DelegatedAuthService>();
builder.Services.AddSingleton<AudioRecordingService>();

var app = builder.Build();
app.UseAuthorization();
app.MapControllers();

app.Run();

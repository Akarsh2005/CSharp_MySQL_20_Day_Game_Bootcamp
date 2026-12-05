using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestHub.Api;
using QuestHub.Api.Services;
using QuestHub.Data;
using QuestHub.Persistence;
using QuestHub.Services;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from user secrets (development) or environment variables
builder.Services.AddDbContext<QuestHubDbContext>((provider, options) =>
{
    string connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("QuestHub")
        ?? throw QuestHubSettings.Missing("QuestHub");
    options.UseMySQL(connection);
});

builder.Services.AddScoped<IGameStore, EfGameStore>();
builder.Services.AddSingleton<ISaveCheckpoint, NoCheckpoint>();
builder.Services.AddScoped<IRandomSource>(_ => new RandomSource());
builder.Services.AddScoped<GameGateway>();
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ExplorationAppService>();
builder.Services.AddScoped<QuestAppService>();
builder.Services.AddScoped<ReportingService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enums travel as words, and unknown fields such as "coins" are rejected
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.AllowInputFormatterExceptionMessages = false;   // do not reveal internal type names
    });
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapControllers();
app.Run();

namespace QuestHub.Api
{
    // One place that turns exceptions into HTTP status codes
    public class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken token)
        {
            var (status, title) = exception switch
            {
                GameNotFoundException => (404, exception.Message),
                GameRuleException or DuplicatePlayerException or SaveConflictException => (409, exception.Message),
                _ => (500, "An unexpected error happened.")      // no stack trace or database details
            };
            if (status == 500) logger.LogError(exception, "Unhandled error for {Method} {Path}", context.Request.Method, context.Request.Path);

            context.Response.StatusCode = status;
            return await problems.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = status, Title = title }
            });
        }
    }
}

// Lets the integration tests start this application
public partial class Program;

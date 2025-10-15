using MicroServices.DataAccess.Classes;
using MicroServices.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Task.Classes;
using Task.Interfaces;
using Task.Repository;
using Polly;
using Serilog;
using System.Net.Security;
using System.Net.Sockets;

var builder = WebApplication.CreateBuilder(args);

// Register IConnection with the connection string from appsettings.json or env vars
builder.Services.AddScoped<IConnection>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();

    var connectionString = config.GetConnectionString("DefaultConnection");

    if (string.IsNullOrEmpty(connectionString))
    {
        // Build connection string from env vars if DefaultConnection missing
        connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = config["DATABASE_HOST"] ?? "localhost",
            Port = int.Parse(config["DATABASE_PORT"] ?? "5432"),
            Username = config["DATABASE_USER"],
            Password = config["DATABASE_PASSWORD"],
            Database = config["DATABASE_NAME"],
            SslMode = SslMode.Disable
        }.ToString();
    }

    return new Connection(connectionString);
});


builder.Services.AddLogging(configure => configure.AddSerilog());

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

// Add services to the container
builder.Services.AddMemoryCache();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Inject your domain services etc.
builder.Services.AddScoped<ITaskDataProcessor, TaskDataProccessor>();
builder.Services.AddScoped<ITaskDomain, TaskRepository>();
builder.Services.AddAutoMapper(typeof(ConfigureMapping));

var taskServiceUrl = builder.Configuration.GetValue<string>("Services:TaskService");
var isDevelopment = builder.Environment.IsDevelopment();

var app = builder.Build();

// No migration logic here, just normal startup

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Use(async (context, next) =>
{
    // Log request details
    Log.Information("Handling request: {Method} {Path}", context.Request.Method, context.Request.Path);
    await next.Invoke();
    // Log response details
    Log.Information("Finished handling request. Response status code: {StatusCode}", context.Response.StatusCode);
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
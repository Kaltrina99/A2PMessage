using MessagingQueueApp.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog logging
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .ReadFrom.Configuration(ctx.Configuration));

// Register services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register the repository and the single queue consumer.
builder.Services.AddSingleton<MessageRepository>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var connectionString = cfg.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Configure the database connection with ConnectionStrings__DefaultConnection.");
    return new MessageRepository(connectionString);
});
builder.Services.AddSingleton<IQueueProvider, InMemoryQueue>();
builder.Services.AddHostedService<MessageProcessor>();
builder.Services.AddSingleton<Producer>();
var app = builder.Build();

await app.Services.GetRequiredService<MessageRepository>().InitializeAsync();

// Use Swagger for API docs
app.UseSwagger();
app.UseSwaggerUI();

// Serve the landing page and static dashboard/consumer pages.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Run();
public partial class Program { }

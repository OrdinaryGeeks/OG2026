using Microsoft.OpenApi.Models;
using Serilog;
using OrdinaryGeeks.Arcade.Hubs;
using OrdinaryGeeks.TLife.Hubs;
using OrdinaryGeeks.Arcade.Startup;
using OrdinaryGeeks.Atelier.Startup;
using OrdinaryGeeks.CanvasVoices.Startup;
using OrdinaryGeeks.PriceProof.Startup;
using OrdinaryGeeks.Shared.Startup;
using OrdinaryGeeks.TLife.Startup;
using OrdinaryGeeks.Wardrobe.Startup;
using OrdinaryGeeks.ImportantDocs.Startup;
using OrdinaryGeeks.VersusConnect.Startup;
using OrdinaryGeeks.Budget.Startup;
using OrdinaryGeeks.GrillCook.Startup;
using OrdinaryGeeks.GroupNoteTake.Startup;
using OrdinaryGeeks.Casino.Startup;
using OrdinaryGeeks.ShuffleUp.Startup;
using OrdinaryGeeks.ShuffleUp.Hubs;
using OrdinaryGeeks.Goals.Startup;
using OrdinaryGeeks.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "OrdinaryGeeks API", Version = "v1" });
    // Six sections each carry their own RegisterRequest/LoginRequest/etc.
    // Default schemaId uses Type.Name, which collides across sections. Use
    // the full type name so a DTO's section is preserved in the OpenAPI doc.
    c.CustomSchemaIds(t => t.FullName?.Replace("+", "."));
    var jwtScheme = new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        Description = "Type: Bearer {your JWT}",
    };
    c.AddSecurityDefinition("Bearer", jwtScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Id = "Bearer", Type = ReferenceType.SecurityScheme } }] = Array.Empty<string>(),
    });
});

builder.Services.AddSharedAuth(builder.Configuration);
builder.Services.AddArcadeModule(builder.Configuration);
builder.Services.AddTLifeModule(builder.Configuration);
builder.Services.AddPriceProofModule(builder.Configuration);
builder.Services.AddAtelierModule(builder.Configuration);
builder.Services.AddCanvasVoicesModule(builder.Configuration);
builder.Services.AddWardrobeModule(builder.Configuration);
builder.Services.AddImportantDocsModule(builder.Configuration);
builder.Services.AddVersusConnectModule(builder.Configuration);
builder.Services.AddBudgetModule(builder.Configuration);
builder.Services.AddGrillCookModule(builder.Configuration);
builder.Services.AddGroupNoteTakeModule(builder.Configuration);
builder.Services.AddCasinoModule(builder.Configuration);
builder.Services.AddShuffleUpModule(builder.Configuration);
builder.Services.AddGoalsModule(builder.Configuration);

builder.Services.AddScoped<SectionProfileService>();

// CORS origins are read from configuration so production deployments can
// add their own origin without a code change. Falls back to the Vite dev
// server when nothing is configured — convenient for `dotnet run` locally
// without forcing every dev to copy a settings snippet.
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (corsOrigins is null || corsOrigins.Length == 0)
{
    corsOrigins = new[] { "http://localhost:5173" };
}
builder.Services.AddCors(o =>
    o.AddDefaultPolicy(p => p
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();

// Serve the built React SPA from wwwroot. The Vite build (see the
// OrdinaryGeeksFrontend npm-build target in this csproj) drops its
// output here during `dotnet publish`, so the API and SPA ship as
// one IIS site.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/arcade/chat");
app.MapHub<GroupChatHub>("/hubs/tlife/group-chat");
app.MapHub<BlackjackHub>("/hubs/shuffleup/blackjack");
app.MapHub<SpadesHub>("/hubs/shuffleup/spades");
app.MapHub<HeartsHub>("/hubs/shuffleup/hearts");
app.MapHub<GinRummyHub>("/hubs/shuffleup/ginrummy");
app.MapHub<PokerHub>("/hubs/shuffleup/poker");

// Any unmatched non-API request hands back index.html so React Router
// can resolve the path on the client. API/hub routes are matched above
// and won't fall through.
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }

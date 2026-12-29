using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.OpenApi;
using PreschoolApp.Configuration;
using PreschoolApp.Data;
using PreschoolApp.Hubs;
using PreschoolApp.Services;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;
using PreschoolApp.Tools.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Secrets live in appsettings.Local.json, which is not in the repository.
// Environment variables and arguments still take precedence over it.
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

//Tools
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

//Configuration
AuthenticationConfiguration authenticationConfiguration = new();
builder.Configuration.GetSection(nameof(AuthenticationConfiguration)).Bind(authenticationConfiguration);
if (Encoding.UTF8.GetByteCount(authenticationConfiguration.JwtKey ?? "") < 32)
{
    throw new InvalidOperationException(
        "AuthenticationConfiguration:JwtKey is missing or shorter than 32 characters. " +
        "Copy appsettings.Local.example.json to appsettings.Local.json and fill it in.");
}
builder.Services.AddSingleton(authenticationConfiguration);

//Services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<ITeacherService, TeacherService>();
builder.Services.AddScoped<IParentService, ParentService>();
builder.Services.AddScoped<IAbsenceService, AbsenceService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IChildCardService, ChildCardService>();


builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, UserIdProvider>();

builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = "Bearer";
    option.DefaultScheme = "Bearer";
    option.DefaultChallengeScheme = "Bearer";
}).AddJwtBearer(cfg =>
{
    cfg.RequireHttpsMetadata = false;
    cfg.SaveToken = true;
    cfg.MapInboundClaims = false;
    cfg.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = authenticationConfiguration.JwtIssuer,
        ValidAudience = authenticationConfiguration.JwtIssuer,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authenticationConfiguration.JwtKey)),
        // The name of the claim that [Authorize(Roles = ...)] reads.
        RoleClaimType = "Role"
    };
    cfg.Events = new JwtBearerEvents
    {
        // A browser cannot add headers to a WebSocket, so there the token comes in the address.
        OnMessageReceived = context =>
        {
            if (context.HttpContext.Request.Path.StartsWithSegments(MessagesHub.Path))
            {
                context.Token = context.Request.Query["access_token"].FirstOrDefault();
            }

            return Task.CompletedTask;
        }
    };
});

// Every endpoint requires a token unless it is marked with [AllowAnonymous].
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddDbContext<PreschoolDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var allowedOrigin = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("myAppCors", policy =>
    {
        policy.WithOrigins(allowedOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Routing must run before authorization, which needs to know the matched endpoint.
app.UseRouting();
app.UseCors("myAppCors");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<MessagesHub>(MessagesHub.Path, options => options.CloseOnAuthenticationExpiration = true);

app.Run();

// Makes Program visible to the integration tests.
public partial class Program;

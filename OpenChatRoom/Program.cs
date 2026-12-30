using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// To ensure the connection to the MySQL DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    )
// TODO: Add Lazy Loading
);

builder.Services.AddCors(options =>
{
  options.AddPolicy(
      "AllowWasmApp",
      policy =>
      {
        policy
              .SetIsOriginAllowed(_ => true) // To allow any origin
              .AllowAnyHeader()
              .AllowAnyMethod();
        // .AllowCredentials(); -> Not needed as no cookie setup
      }
  );
});

// Add the UserAccessor as a scoped service
builder.Services.AddScoped<UserAccessor>();

SymmetricSecurityKey jwtKey = KeyManager.GetOrGenKey(builder.Configuration.GetSection("Jwt").GetValue<string>("KeyFile")!);
builder.Services.AddSingleton(jwtKey);

builder
    .Services.AddAuthentication()
    .AddJwtBearer(
        JwtBearerDefaults.AuthenticationScheme,
        jwtOptions =>
        {
          // jwtOptions.MetadataAddress = builder.Configuration["Api:MetadataAddress"];
          // Optional if the MetadataAddress is specified
          jwtOptions.RequireHttpsMetadata = false;
          jwtOptions.Authority = builder
              .Configuration.GetSection("Jwt")
              .GetValue<string>("Authority");
          jwtOptions.Audience = builder
              .Configuration.GetSection("Jwt")
              .GetValue<string>("Audience");
          jwtOptions.TokenValidationParameters = new TokenValidationParameters
          {
            ValidateIssuer = true,
            ValidIssuer = builder
              .Configuration.GetSection("Jwt")
              .GetValue<string>("Issuer"),
            ValidateAudience = true,
            ValidAudience = builder
              .Configuration.GetSection("Jwt")
              .GetValue<string>("Audience"),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = jwtKey
          };

          jwtOptions.MapInboundClaims = false;
        }
    );

builder.Services.AddSingleton<IJWTBuilder, JWTBuilder>();
builder.Services.AddScoped<IAuthorizationHandler, JwtValidityHandler>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthorizationType.Authenticated, policy =>
          {
            policy.RequireAuthenticatedUser();
            policy.Requirements.Add(new JwtValidityRequirement(false));
          })
    .AddPolicy(AuthorizationType.RefreshTokens, policy =>
    {
      policy.RequireAuthenticatedUser();
      policy.Requirements.Add(new JwtValidityRequirement(true));
    });

// Add the LoginStorage Service as a singleton
builder.Services.AddSingleton<ISrpInfoStorage, SrpInfoStorage>();
builder.Services.AddHostedService<SrpInfoStorageCleaner>();

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, CustomAuthorizationResultHandler>();

// Add Data Protection to the app
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration.GetSection("Encryptor").GetValue<string>("Directory")!))
    .SetApplicationName("OpenChatRoom");

// Add Encryptor classes for different purposes
builder.Services.AddSingleton<MessageEncryptor>();

// Add the Hub Connection registry as a singleton
builder.Services.AddSingleton<IHubConnectionRegistry, HubConnectionRegistry>();

// Rate limiter: The global is a bucket limiter of a max capacity of 20 tokens with a replenish rate of 5 tokens/s => PER PERSON
builder.Services.AddRateLimiter(options =>
{
  // Global default for every endpoint
  options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
      RateLimitPartition.GetTokenBucketLimiter(
          http.User.Identity?.IsAuthenticated == true
              ? $"user:{http.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value}"
              : $"ip:{http.Connection.RemoteIpAddress}",
          _ => new TokenBucketRateLimiterOptions
          {
            TokenLimit = 20,          // burst capacity
            QueueLimit = 0,
            ReplenishmentPeriod = TimeSpan.FromSeconds(1),
            TokensPerPeriod = 5       // steady-state: 5 req/s
          }));

  // SRP specific limiter: only a maximum of 5 attempts per minute PER PERSON
  options.AddPolicy("srp", http =>
  RateLimitPartition.GetFixedWindowLimiter(
      http.User.Identity?.IsAuthenticated == true
          ? $"user:{http.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value}"
          : $"ip:{http.Connection.RemoteIpAddress}",
      _ => new FixedWindowRateLimiterOptions
      {
        PermitLimit = 5,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true
      }));

  options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

builder.Services.AddSignalR();

WebApplication app = builder.Build();

// Force usage of HTTPS
app.UseHsts();
app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("AllowWasmApp");

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHub<AppHub>("hub/app");

app.MapControllers();
app.Run();

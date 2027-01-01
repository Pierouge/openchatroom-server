using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using OpenChatRoom.Tests.Helpers;

namespace OpenChatRoom.Tests.Services;

public class JWTBuilderTests
{
  private static JWTBuilder CreateBuilder()
  {
    return new JWTBuilder(
        new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)),
        TestConfig.Create());
  }

  private static JwtSecurityToken Decode(string token) =>
      new JwtSecurityTokenHandler().ReadJwtToken(token);

  [Fact]
  public void GenerateToken_NotAuthenticated_ReturnsOnlyAccessToken()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JWTBuilder.Result result = builder.GenerateToken(db, "user-1");

    Assert.NotNull(result.Token);
    Assert.Null(result.RefreshToken);
    Assert.Empty(db.UserTokens.ToList());
  }

  [Fact]
  public void GenerateToken_AccessToken_HasExpectedClaims()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JWTBuilder.Result result = builder.GenerateToken(db, "user-1");
    JwtSecurityToken token = Decode(result.Token);

    Assert.Equal("user-1", token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
    Assert.Equal("false", token.Claims.Single(c => c.Type == "isRefreshToken").Value);
    Assert.Equal(TestConfig.Authority, token.Issuer);
    Assert.Equal(TestConfig.Audience, token.Audiences.Single());
    Assert.NotNull(token.Claims.SingleOrDefault(c => c.Type == "jti"));
    Assert.NotNull(token.Claims.SingleOrDefault(c => c.Type == "iat"));
    // No auth claim for a non-authenticated token
    Assert.Null(token.Claims.SingleOrDefault(c => c.Type == "auth"));
  }

  [Fact]
  public void GenerateToken_Authenticated_ReturnsBothTokensAndPersistsUserToken()
  {
    using AppDbContext db = TestDb.Create();
    User user = new("alice", "Alice", "salt", "verifier");
    db.Users.Add(user);
    db.SaveChanges();

    JWTBuilder builder = CreateBuilder();
    JWTBuilder.Result result = builder.GenerateToken(db, user.Id, isAuthenticated: true);

    Assert.NotNull(result.RefreshToken);

    JwtSecurityToken accessToken = Decode(result.Token);
    JwtSecurityToken refreshToken = Decode(result.RefreshToken!);

    Assert.Equal("true", accessToken.Claims.Single(c => c.Type == "auth").Value);
    Assert.Equal("false", accessToken.Claims.Single(c => c.Type == "isRefreshToken").Value);
    Assert.Equal("true", refreshToken.Claims.Single(c => c.Type == "isRefreshToken").Value);

    string accessJti = accessToken.Claims.Single(c => c.Type == "jti").Value;
    string refreshJti = refreshToken.Claims.Single(c => c.Type == "jti").Value;
    Assert.NotEqual(accessJti, refreshJti);

    UserToken persisted = Assert.Single(db.UserTokens.ToList());
    Assert.Equal(accessJti, persisted.Id);
    Assert.Equal(refreshJti, persisted.RefreshId);
    Assert.Equal(user.Id, persisted.UserId);
    Assert.True(persisted.ValidTime > DateTime.UtcNow);
  }

  [Fact]
  public void GenerateToken_WithExtraClaims_IncludesThem()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JWTBuilder.Result result = builder.GenerateToken(
        db, "user-1",
        extraClaims: [new Claim("role", "admin"), new Claim("scope", "read")]);

    JwtSecurityToken token = Decode(result.Token);

    Assert.Equal("admin", token.Claims.Single(c => c.Type == "role").Value);
    Assert.Equal("read", token.Claims.Single(c => c.Type == "scope").Value);
  }

  [Fact]
  public void GenerateToken_WithLifetimeOverride_UsesIt()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JWTBuilder.Result result = builder.GenerateToken(
        db, "user-1", lifetime: TimeSpan.FromHours(2));

    JwtSecurityToken token = Decode(result.Token);

    TimeSpan lifetime = (token.ValidTo - token.ValidFrom);
    Assert.True(lifetime >= TimeSpan.FromHours(2) - TimeSpan.FromSeconds(5));
    Assert.True(lifetime <= TimeSpan.FromHours(2) + TimeSpan.FromSeconds(5));
  }

  [Fact]
  public void GenerateToken_UsesDefaultConfiguredLifetime()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JWTBuilder.Result result = builder.GenerateToken(db, "user-1");

    JwtSecurityToken token = Decode(result.Token);
    TimeSpan lifetime = token.ValidTo - token.ValidFrom;

    Assert.True(lifetime >= TimeSpan.FromMinutes(TestConfig.LifeTimeMinutes) - TimeSpan.FromSeconds(5));
    Assert.True(lifetime <= TimeSpan.FromMinutes(TestConfig.LifeTimeMinutes) + TimeSpan.FromSeconds(5));
  }

  [Fact]
  public void GenerateToken_TwoCalls_ProduceDifferentJtis()
  {
    using AppDbContext db = TestDb.Create();
    JWTBuilder builder = CreateBuilder();

    JwtSecurityToken first = Decode(builder.GenerateToken(db, "user-1").Token);
    JwtSecurityToken second = Decode(builder.GenerateToken(db, "user-1").Token);

    Assert.NotEqual(
        first.Claims.Single(c => c.Type == "jti").Value,
        second.Claims.Single(c => c.Type == "jti").Value);
  }

  [Fact]
  public void GenerateToken_PassesSignatureValidation()
  {
    using AppDbContext db = TestDb.Create();
    SymmetricSecurityKey key = new(RandomNumberGenerator.GetBytes(32));
    JWTBuilder builder = new(key, TestConfig.Create());

    JWTBuilder.Result result = builder.GenerateToken(db, "user-1");

    TokenValidationParameters validation = new()
    {
      IssuerSigningKey = key,
      ValidIssuer = TestConfig.Authority,
      ValidAudience = TestConfig.Audience,
      ValidateIssuer = true,
      ValidateAudience = true,
      ValidateLifetime = true,
      ValidateIssuerSigningKey = true,
      ClockSkew = TimeSpan.FromSeconds(5),
    };

    ClaimsPrincipal principal = new JwtSecurityTokenHandler().ValidateToken(result.Token, validation, out SecurityToken securityToken);

    // JwtSecurityTokenHandler maps "sub" -> ClaimTypes.NameIdentifier by default
    Assert.Equal("user-1",
        principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
        ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
  }
}
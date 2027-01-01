using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OpenChatRoom.Tests.Helpers;

namespace OpenChatRoom.Tests.Authorization;

public class JwtValidityHandlerTests : IDisposable
{
  private readonly AppDbContext _db = TestDb.Create();

  public void Dispose() => _db.Dispose();

  private static ClaimsPrincipal Principal(params Claim[] claims) =>
      PrincipalFactory.Authenticated(claims);

  private static async Task<(bool Succeeded, bool Failed, string? Error)> Run(
      ClaimsPrincipal user,
      JwtValidityRequirement requirement,
      AppDbContext db)
  {
    DefaultHttpContext http = new();
    AuthorizationHandlerContext context = new([requirement], user, http);
    JwtValidityHandler handler = new(new UserAccessor(db), db);

    await handler.HandleAsync(context);

    return (context.HasSucceeded, context.HasFailed, http.Items["ErrorMessage"] as string);
  }

  private Task<(bool Succeeded, bool Failed, string? Error)> RunAccess(
      ClaimsPrincipal user, AppDbContext? db = null) =>
      Run(user, new JwtValidityRequirement(useRefreshTokens: false), db ?? _db);

  private Task<(bool Succeeded, bool Failed, string? Error)> RunRefresh(
      ClaimsPrincipal user, AppDbContext? db = null) =>
      Run(user, new JwtValidityRequirement(useRefreshTokens: true), db ?? _db);

  private User SeedUser(string username = "alice")
  {
    User user = new(username, "Alice", "salt", "verifier");
    _db.Users.Add(user);
    _db.SaveChanges();
    return user;
  }

  private UserToken SeedUserToken(User user, string id = "token-1", string refreshId = "refresh-1")
  {
    UserToken token = new(id, refreshId, user, DateTime.UtcNow.AddDays(7));
    _db.UserTokens.Add(token);
    _db.SaveChanges();
    return token;
  }

  [Fact]
  public async Task UnauthenticatedPrincipal_Fails()
  {
    User user = SeedUser();

    ClaimsPrincipal principal = new(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, user.Id)]));

    (bool succeeded, bool failed, string? error) = await RunAccess(principal);

    Assert.False(succeeded);
    Assert.True(failed);
    Assert.Equal("Could not validate the JWT", error);
  }

  [Fact]
  public async Task UnknownSub_Fails()
  {
    SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, "nobody"),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "false"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("User not found", result.Error);
  }

  [Fact]
  public async Task MissingAuthClaim_Fails()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "false")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("User is not authenticated", result.Error);
  }

  [Fact]
  public async Task AuthClaimNotTrue_Fails()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "false"),
        new Claim("auth", "yes")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("User is not authenticated", result.Error);
  }

  [Fact]
  public async Task MissingJti_Fails()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim("isRefreshToken", "false"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("Missing the Jti field in the JWT", result.Error);
  }

  [Fact]
  public async Task MissingIsRefreshToken_Fails()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("Missing the isRefreshToken field in the JWT", result.Error);
  }

  [Fact]
  public async Task UnparseableIsRefreshToken_Fails()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "banana"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("Wrong isRefreshToken value: expected true/false", result.Error);
  }

  [Fact]
  public async Task RefreshTokenAgainstAccessRequirement_FailsWrongTokenType()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "refresh-1"),
        new Claim("isRefreshToken", "true"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("Wrong token type", result.Error);
  }

  [Fact]
  public async Task AccessTokenAgainstRefreshRequirement_FailsWrongTokenType()
  {
    User user = SeedUser();

    (bool Succeeded, bool Failed, string? Error) result = await RunRefresh(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "false")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("Wrong token type", result.Error);
  }

  [Fact]
  public async Task RegisteredAccessToken_Succeeds()
  {
    User user = SeedUser();
    SeedUserToken(user, id: "token-1");

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "token-1"),
        new Claim("isRefreshToken", "false"),
        new Claim("auth", "true")));

    Assert.True(result.Succeeded);
    Assert.False(result.Failed);
    Assert.Null(result.Error);
  }

  [Fact]
  public async Task UnregisteredAccessToken_Fails()
  {
    User user = SeedUser();
    SeedUserToken(user, id: "token-1");

    (bool Succeeded, bool Failed, string? Error) result = await RunAccess(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "unknown"),
        new Claim("isRefreshToken", "false"),
        new Claim("auth", "true")));

    Assert.False(result.Succeeded);
    Assert.True(result.Failed);
    Assert.Equal("This JWT is not registered", result.Error);
  }

  [Fact]
  public async Task RegisteredRefreshToken_Succeeds()
  {
    User user = SeedUser();
    SeedUserToken(user, id: "token-1", refreshId: "refresh-1");

    (bool Succeeded, bool Failed, string? Error) result = await RunRefresh(Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "refresh-1"),
        new Claim("isRefreshToken", "true")));

    Assert.True(result.Succeeded);
    Assert.False(result.Failed);
    Assert.Null(result.Error);
  }

  [Fact]
  public async Task RefreshRequirement_SetsCurrentUser()
  {
    User user = SeedUser();
    SeedUserToken(user, id: "token-1", refreshId: "refresh-1");
    UserAccessor accessor = new(_db);
    JwtValidityHandler handler = new(accessor, _db);

    DefaultHttpContext http = new();
    ClaimsPrincipal principal = Principal(
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),
        new Claim(JwtRegisteredClaimNames.Jti, "refresh-1"),
        new Claim("isRefreshToken", "true"));
    AuthorizationHandlerContext context =
        new([new JwtValidityRequirement(useRefreshTokens: true)], principal, http);

    await handler.HandleAsync(context);

    Assert.True(context.HasSucceeded);
    Assert.Equal(user.Id, accessor.GetCurrentUser()?.Id);
  }
}
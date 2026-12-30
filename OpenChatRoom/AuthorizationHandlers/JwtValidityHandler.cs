using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

public sealed class JwtValidityRequirement(bool useRefreshTokens) : IAuthorizationRequirement
{
  public string RequiredAuthValue { get; } = "true";

  public bool UseRefreshTokens { get; } = useRefreshTokens;
}

public class JwtValidityHandler(UserAccessor accessor, AppDbContext dbContext) : AuthorizationHandler<JwtValidityRequirement>
{
  private readonly UserAccessor _accessor = accessor;
  private readonly AppDbContext _dbContext = dbContext;

  protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, JwtValidityRequirement requirement)
  {
    HttpContext? http = TryGetHttpContext(context);

    if (!context.User.Identity?.IsAuthenticated ?? true)
    {
      http?.Items["ErrorMessage"] = "Could not validate the JWT";
      context.Fail();
      return;
    }

    // Get user manually, as UserAccessor relies on dependencies not yet built at that point
    User? user = GetCurrentUser(context);
    if (user == null)
    {
      http?.Items["ErrorMessage"] = "User not found";
      context.Fail();
      return;
    }

    // Ensure auth = true -> Only for access tokens
    string? authClaim = context.User.FindFirst("auth")?.Value;
    if ((string.IsNullOrWhiteSpace(authClaim) || authClaim != requirement.RequiredAuthValue) && !requirement.UseRefreshTokens)
    {
      http?.Items["ErrorMessage"] = "User is not authenticated";
      context.Fail();
      return;
    }

    // Ensure the token has a JTI field
    string? jti = context.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
    if (string.IsNullOrWhiteSpace(jti))
    {
      http?.Items["ErrorMessage"] = "Missing the Jti field in the JWT";
      context.Fail();
      return;
    }

    // Ensure the token type is the correct one
    string? isTypeRefreshString = context.User.FindFirst("isRefreshToken")?.Value;
    if (string.IsNullOrWhiteSpace(isTypeRefreshString))
    {
      http?.Items["ErrorMessage"] = "Missing the isRefreshToken field in the JWT";
      context.Fail();
      return;
    }
    if (!bool.TryParse(isTypeRefreshString, out bool isTypeRefresh))
    {
      http?.Items["ErrorMessage"] = "Wrong isRefreshToken value: expected true/false";
      context.Fail();
      return;
    }
    if (isTypeRefresh ^ requirement.UseRefreshTokens)
    {
      http?.Items["ErrorMessage"] = "Wrong token type";
      context.Fail();
      return;
    }

    // Ensure token is registered
    UserToken? userToken;

    if (requirement.UseRefreshTokens)
      userToken = _dbContext.UserTokens.FirstOrDefault(t => t.RefreshId == jti);
    else
      userToken = _dbContext.UserTokens.FirstOrDefault(t => t.Id == jti);

    if (userToken != null)
    {
      context.Succeed(requirement);
      return;
    }
    http?.Items["ErrorMessage"] = "This JWT is not registered";
    context.Fail();
  }

  private static HttpContext? TryGetHttpContext(AuthorizationHandlerContext context)
  {
    if (context.Resource is HttpContext http)
      return http;

    if (context.Resource is AuthorizationFilterContext mvc)
      return mvc.HttpContext;

    return null;
  }

  private User? GetCurrentUser(AuthorizationHandlerContext context)
  {
    string? userId = context.User
        .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (string.IsNullOrWhiteSpace(userId))
      return null;

    User? user = _dbContext.Users.Include(u => u.SentRequests)
    .Include(u => u.ReceivedRequests).FirstOrDefault(u => u.Id == userId);

    _accessor.SetCurrentUser(user);

    return user;
  }
}

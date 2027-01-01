using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace OpenChatRoom.Tests.Helpers;

public static class PrincipalFactory
{
  // ClaimsIdentity with an authenticationType => Identity.IsAuthenticated == true
  public static ClaimsPrincipal Authenticated(params Claim[] claims)
  {
    return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
  }

  // No authenticationType => Identity.IsAuthenticated == false
  public static ClaimsPrincipal Unauthenticated(params Claim[] claims)
  {
    return new ClaimsPrincipal(new ClaimsIdentity(claims));
  }

  public static DefaultHttpContext ContextWith(ClaimsPrincipal user)
  {
    return new DefaultHttpContext { User = user };
  }
}
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;

public class UserAccessor(AppDbContext db)
{
  private readonly AppDbContext _db = db;

  private User? CurrentUser;

  // NOTE: This version of GetCurrentUser IS ONLY TO BE ON CONTROLLERS WITH [Authorize(Policy = AuthorizationType.Authenticated)]
  public User? GetCurrentUser()
  {
    return CurrentUser;
  }

  // The same method as GetCurrentUser but for Friends
  public User? GetCurrentUser(HttpContext context)
  {
    string? userId = context.User
        .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (string.IsNullOrWhiteSpace(userId))
      return null;

    return _db.Users.FirstOrDefault(u => u.Id == userId);
  }

  // The same method as GetCurrentUser but for Friends
  public User? GetCurrentUserWithFriends(HttpContext context)
  {
    string? userId = context.User
        .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (string.IsNullOrWhiteSpace(userId))
      return null;

    return _db.Users.Include(u => u.SentRequests)
    .Include(u => u.ReceivedRequests).FirstOrDefault(u => u.Id == userId);
  }

  public void SetCurrentUser(User? user)
  {
    CurrentUser = user;
  }
}

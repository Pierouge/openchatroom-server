using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using OpenChatRoom.Tests.Helpers;

namespace OpenChatRoom.Tests.Services;

public class UserAccessorTests
{
  private static User SeedUser(AppDbContext db, string username = "alice")
  {
    User user = new(username, "Alice", "salt", "verifier");
    db.Users.Add(user);
    db.SaveChanges();
    return user;
  }

  private static DefaultHttpContext ContextWithSub(string? sub)
  {
    List<Claim> claims = sub is null ? [] : [new Claim(JwtRegisteredClaimNames.Sub, sub)];
    return PrincipalFactory.ContextWith(PrincipalFactory.Authenticated([.. claims]));
  }

  [Fact]
  public void GetCurrentUser_WithSubClaim_ReturnsUser()
  {
    using AppDbContext db = TestDb.Create();
    User user = SeedUser(db);
    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUser(ContextWithSub(user.Id));

    Assert.NotNull(result);
    Assert.Equal(user.Id, result.Id);
  }

  [Fact]
  public void GetCurrentUser_WithoutSubClaim_ReturnsNull()
  {
    using AppDbContext db = TestDb.Create();
    SeedUser(db);
    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUser(ContextWithSub(sub: null));

    Assert.Null(result);
  }

  [Fact]
  public void GetCurrentUser_WithBlankSub_ReturnsNull()
  {
    using AppDbContext db = TestDb.Create();
    SeedUser(db);
    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUser(ContextWithSub("   "));

    Assert.Null(result);
  }

  [Fact]
  public void GetCurrentUser_UnknownSub_ReturnsNull()
  {
    using AppDbContext db = TestDb.Create();
    SeedUser(db);
    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUser(ContextWithSub("nobody"));

    Assert.Null(result);
  }

  [Fact]
  public void SetCurrentUser_GetCurrentUser_RoundTrips()
  {
    using AppDbContext db = TestDb.Create();
    User user = SeedUser(db);
    UserAccessor accessor = new(db);

    Assert.Null(accessor.GetCurrentUser());

    accessor.SetCurrentUser(user);

    Assert.Equal(user, accessor.GetCurrentUser());
  }

  [Fact]
  public void SetCurrentUser_Null_ClearsCurrentUser()
  {
    using AppDbContext db = TestDb.Create();
    User user = SeedUser(db);
    UserAccessor accessor = new(db);
    accessor.SetCurrentUser(user);

    accessor.SetCurrentUser(null);

    Assert.Null(accessor.GetCurrentUser());
  }

  [Fact]
  public void GetCurrentUserWithFriends_LoadsSentAndReceivedRequests()
  {
    using AppDbContext db = TestDb.Create();
    User alice = SeedUser(db, "alice");
    User bob = SeedUser(db, "bob");
    db.FriendRequests.Add(new FriendRequest(alice, bob));
    db.FriendRequests.Add(new FriendRequest(bob, alice));
    db.SaveChanges();

    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUserWithFriends(ContextWithSub(alice.Id));

    Assert.NotNull(result);
    Assert.Equal(alice.Id, result.Id);
    Assert.Single(result.SentRequests);
    Assert.Single(result.ReceivedRequests);
  }

  [Fact]
  public void GetCurrentUserWithFriends_NoSubClaim_ReturnsNull()
  {
    using AppDbContext db = TestDb.Create();
    SeedUser(db);
    UserAccessor accessor = new(db);

    User? result = accessor.GetCurrentUserWithFriends(ContextWithSub(sub: null));

    Assert.Null(result);
  }
}
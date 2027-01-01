namespace OpenChatRoom.Tests.Services;

public class HubConnectionRegistryTests
{
  [Fact]
  public void Register_TwoConnectionsForSameUser_ReturnsBoth()
  {
    HubConnectionRegistry registry = new();

    registry.Register("conn-1", "user-1");
    registry.Register("conn-2", "user-1");

    Assert.Equal(["conn-1", "conn-2"], registry.GetConnectionsForUser("user-1").Order());
  }

  [Fact]
  public void GetConnectionsForUser_OnlyReturnsThatUsersConnections()
  {
    HubConnectionRegistry registry = new();

    registry.Register("conn-1", "user-1");
    registry.Register("conn-2", "user-2");
    registry.Register("conn-3", "user-1");

    Assert.Equal(["conn-1", "conn-3"], registry.GetConnectionsForUser("user-1").Order());
    Assert.Equal(["conn-2"], registry.GetConnectionsForUser("user-2").Order());
  }

  [Fact]
  public void GetConnectionsForUser_UnknownUser_ReturnsEmpty()
  {
    HubConnectionRegistry registry = new();
    registry.Register("conn-1", "user-1");

    Assert.Empty(registry.GetConnectionsForUser("user-2"));
  }

  [Fact]
  public void Unregister_RemovesTheConnection()
  {
    HubConnectionRegistry registry = new();
    registry.Register("conn-1", "user-1");
    registry.Register("conn-2", "user-1");

    registry.Unregister("conn-1");

    Assert.Equal(["conn-2"], registry.GetConnectionsForUser("user-1").Order());
  }

  [Fact]
  public void Unregister_UnknownConnection_DoesNotThrow()
  {
    HubConnectionRegistry registry = new();

    registry.Unregister("ghost");
  }

  [Fact]
  public void Register_SameConnectionIdAgain_MovesItToTheNewUser()
  {
    HubConnectionRegistry registry = new();
    registry.Register("conn-1", "user-1");

    registry.Register("conn-1", "user-2");

    Assert.Empty(registry.GetConnectionsForUser("user-1"));
    Assert.Equal(["conn-1"], registry.GetConnectionsForUser("user-2").Order());
  }
}
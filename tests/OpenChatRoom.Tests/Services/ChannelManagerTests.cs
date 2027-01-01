using OpenChatRoom.Tests.Helpers;

namespace OpenChatRoom.Tests.Services;

public class ChannelManagerTests
{
  [Fact]
  public void FindChannelMembers_MapsUsersToUserInfo()
  {
    User alice = new("alice", "Alice", "salt", "verifier") { IsAdmin = true };
    User bob = new("bob", "Bob", "salt", "verifier");
    Channel channel = new() { Name = "general" };
    channel.Members.Add(alice);
    channel.Members.Add(bob);

    List<User.UserInfo> members = ChannelManager.FindChannelMembers(channel);

    Assert.Equal(2, members.Count);
    Assert.Contains(members, m => m.Id == alice.Id && m.Username == "alice" && m.VisibleName == "Alice" && m.IsAdmin);
    Assert.Contains(members, m => m.Id == bob.Id && m.Username == "bob" && m.VisibleName == "Bob" && !m.IsAdmin);
  }

  [Fact]
  public void FindChannelMembers_NoMembers_ReturnsEmpty()
  {
    Channel channel = new() { Name = "general" };

    List<User.UserInfo> members = ChannelManager.FindChannelMembers(channel);

    Assert.Empty(members);
  }

  // Seeds a channel with `messageCount` messages (m1..mN, oldest to newest)
  // plus one noise message living in a different channel.
  private static AppDbContext SeedChannel(int messageCount = 5)
  {
    AppDbContext db = TestDb.Create();

    User author = new("alice", "Alice", "salt", "verifier");
    db.Users.Add(author);

    Channel channel = new() { Name = "general" };
    db.Channels.Add(channel);
    db.SaveChanges();

    DateTime start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    for (int i = 1; i <= messageCount; i++)
    {
      db.Messages.Add(new Message
      {
        Text = $"m{i}",
        AuthorId = author.Id,
        Author = author,
        ChannelId = channel.Id,
        Channel = channel,
        Time = start.AddMinutes(i),
      });
    }

    Channel other = new() { Name = "random" };
    db.Channels.Add(other);
    db.Messages.Add(new Message
    {
      Text = "noise",
      AuthorId = author.Id,
      Author = author,
      ChannelId = other.Id,
      Channel = other,
      Time = start.AddMinutes(99),
    });

    db.SaveChanges();
    return db;
  }

  [Fact]
  public void GetChannelMessages_ReturnsNewestFirst()
  {
    using AppDbContext db = SeedChannel();
    Channel channel = db.Channels.Single(c => c.Name == "general");

    List<Message> page = ChannelManager.GetChannelMessages(db, channel, limit: 5, page: 1);

    Assert.Equal(["m5", "m4", "m3", "m2", "m1"], page.Select(m => m.Text));
  }

  [Fact]
  public void GetChannelMessages_ExcludesOtherChannels()
  {
    using AppDbContext db = SeedChannel();
    Channel channel = db.Channels.Single(c => c.Name == "general");

    List<Message> page = ChannelManager.GetChannelMessages(db, channel, limit: 10, page: 1);

    Assert.DoesNotContain(page, m => m.Text == "noise");
    Assert.Equal(5, page.Count);
  }

  [Fact]
  public void GetChannelMessages_Paginates()
  {
    using AppDbContext db = SeedChannel();
    Channel channel = db.Channels.Single(c => c.Name == "general");

    Assert.Equal(["m5", "m4"], ChannelManager.GetChannelMessages(db, channel, limit: 2, page: 1).Select(m => m.Text));
    Assert.Equal(["m3", "m2"], ChannelManager.GetChannelMessages(db, channel, limit: 2, page: 2).Select(m => m.Text));
    Assert.Equal(["m1"], ChannelManager.GetChannelMessages(db, channel, limit: 2, page: 3).Select(m => m.Text));
  }

  [Fact]
  public void GetChannelMessages_PageBelowOne_IsClampedToFirstPage()
  {
    using AppDbContext db = SeedChannel();
    Channel channel = db.Channels.Single(c => c.Name == "general");

    Assert.Equal(["m5", "m4"], ChannelManager.GetChannelMessages(db, channel, limit: 2, page: 0).Select(m => m.Text));
    Assert.Equal(["m5", "m4"], ChannelManager.GetChannelMessages(db, channel, limit: 2, page: -3).Select(m => m.Text));
  }

  [Fact]
  public void GetChannelMessages_EmptyChannel_ReturnsEmpty()
  {
    using AppDbContext db = TestDb.Create();
    User author = new("alice", "Alice", "salt", "verifier");
    db.Users.Add(author);
    Channel channel = new() { Name = "empty" };
    db.Channels.Add(channel);
    db.SaveChanges();

    List<Message> page = ChannelManager.GetChannelMessages(db, channel, limit: 10, page: 1);

    Assert.Empty(page);
  }
}
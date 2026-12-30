public static class ChannelManager
{
  public static List<User.UserInfo> FindChannelMembers(Channel channel)
  {
    return [.. channel.Members.Select(u => u.GetInfo())];
  }

  public static List<Message> GetChannelMessages(AppDbContext _context, Channel channel, int limit, int page)
  {
    if (page < 1) page = 1;

    return [.. _context.Messages.Where(m => m.Channel == channel).OrderByDescending(m => m.Time)
        .Skip((page - 1) * limit).Take(limit)];
  }
}

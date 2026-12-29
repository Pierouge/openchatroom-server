public abstract class ChannelRecords
{
  public record ChannelMessagesReturn(List<User.UserInfo> Users, List<Message> Messages);
}

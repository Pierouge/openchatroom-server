using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("channel")]
public class ChannelController(AppDbContext context, IConfiguration configuration, UserAccessor accessor) : ControllerBase
{
  private readonly AppDbContext _context = context;
  private readonly IConfigurationSection configurationSection = configuration.GetSection(
      "UserConfig"
  );
  private readonly UserAccessor _accessor = accessor;

  // NOTE: This method returns both users and messages to get both info at the same time to limit internet traffic and overhead.
  // This however, becomes slower if most users load often more than one page of messages (data repeated), which usually is not the case
  [HttpGet("{channelId}/{page}")]
  [Authorize(Policy = AuthorizationType.Authenticated)]
  public ActionResult<ChannelRecords.ChannelMessagesReturn> GetChannelMessages(string channelId, int page)
  {
    if (string.IsNullOrEmpty(channelId))
      return BadRequest("Missing data");

    if (page < 1) page = 1;

    Channel? channel = _context.Channels.Include(c => c.Members).Where(c => c.Id == channelId).FirstOrDefault();
    if (channel == null)
      return NotFound("Such channel was not found");

    // Then check if the user has access to such channel
    User user = _accessor.GetCurrentUser(HttpContext)!;

    List<User.UserInfo> users = ChannelManager.FindChannelMembers(channel);

    if (users.Find(u => u.Id == user.Id) == null)
      return Forbid("User does not have access to such channel");

    List<Message> messages = ChannelManager.GetChannelMessages(
            _context,
            channel,
            limit: configurationSection.GetValue<int>("MessageCountPerRequest"),
            page: page
        );

    // Finally return the messages and users
    return Ok(new ChannelRecords.ChannelMessagesReturn(users, messages));
  }
}


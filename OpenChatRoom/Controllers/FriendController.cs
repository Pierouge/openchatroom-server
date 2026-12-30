using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("friendRequest")]
[Authorize(Policy = AuthorizationType.Authenticated)]
public class FriendRequestController(AppDbContext context, UserAccessor accessor, IHubContext<AppHub> hubContext) : ControllerBase
{
  private readonly AppDbContext _context = context;
  private readonly UserAccessor _accessor = accessor;
  private readonly IHubContext<AppHub> _hubContext = hubContext;

  [HttpGet]
  [Produces("application/json")]
  public ActionResult<List<FriendRequest>> GetFriendRequests()
  {
    User? user = _accessor.GetCurrentUserWithFriends(HttpContext)!;

    List<FriendRequest> friendRequests = [];
    friendRequests.AddRange(user.SentRequests);
    friendRequests.AddRange(user.ReceivedRequests);

    return Ok(friendRequests);
  }

  [HttpPost("send")]
  [Consumes("text/plain")]
  public async Task<ActionResult> SendFriendRequest(string receiverId)
  {
    User? author = _accessor.GetCurrentUserWithFriends(HttpContext)!;

    User? receiver = _context.Users.Where(u => u.Id == receiverId).FirstOrDefault();
    if (receiver == null) return NotFound("Could not find such user");

    if (author == receiver)
      return BadRequest("Cannot send a request to yourself");

    if (author.SentRequests.Any(f => f.Receiver == receiver))
      return Conflict("Request has already been sent");

    if (author.ReceivedRequests.Any(f => f.Author == receiver))
    {
      return await AcceptFriendRequest(receiverId);
    }

    FriendRequest friendRequest = new(author, receiver);
    _context.FriendRequests.Add(friendRequest);
    _context.SaveChanges();

    // Inform connected clients of the new request
    await _hubContext.Clients.Group($"user:{author.Id}").SendAsync(AppHubRecords.ClientMethods.FriendStatusChanged, friendRequest);
    await _hubContext.Clients.Group($"user:{receiver.Id}").SendAsync(AppHubRecords.ClientMethods.FriendStatusChanged, friendRequest);

    return Ok();
  }

  [HttpPatch("{authorId}")]
  [Consumes("text/plain")]
  public async Task<ActionResult> AcceptFriendRequest([FromRoute] string authorId)
  {
    User? user = _accessor.GetCurrentUserWithFriends(HttpContext)!;

    FriendRequest? friendRequest = user.ReceivedRequests.Find(f => f.AuthorId == authorId);

    if (friendRequest == null) return NotFound("The request was not found");

    friendRequest.IsAccepted = true;

    try
    {
      _context.FriendRequests.Update(friendRequest);
      _context.SaveChanges();

      // Inform connected clients of the new request
      await _hubContext.Clients.Group($"user:{friendRequest.AuthorId}").SendAsync(AppHubRecords.ClientMethods.FriendStatusChanged, friendRequest);
      await _hubContext.Clients.Group($"user:{friendRequest.ReceiverId}").SendAsync(AppHubRecords.ClientMethods.FriendStatusChanged, friendRequest);

      return Ok();
    }
    catch (DbUpdateConcurrencyException)
    {
      return StatusCode(StatusCodes.Status412PreconditionFailed, "This friendRequest is already being edited");
    }
  }

  [HttpDelete("{friendId}")]
  [Consumes("text/plain")]
  public async Task<ActionResult> RemoveFriendRequest([FromRoute] string friendId)
  {
    User? user = _accessor.GetCurrentUserWithFriends(HttpContext)!;

    FriendRequest? friendRequest = user.SentRequests.Find(f => f.ReceiverId == friendId);
    friendRequest ??= user.ReceivedRequests.Find(f => f.AuthorId == friendId);
    if (friendRequest == null) return NotFound("Could not find such request");

    _context.FriendRequests.Remove(friendRequest);
    _context.SaveChanges();

    // Inform connected clients of the end of the friendship
    await _hubContext.Clients.Group($"user:{friendRequest.AuthorId}").SendAsync(AppHubRecords.ClientMethods.FriendRemoved, friendRequest.ReceiverId);
    await _hubContext.Clients.Group($"user:{friendRequest.ReceiverId}").SendAsync(AppHubRecords.ClientMethods.FriendRemoved, friendRequest.AuthorId);

    return Ok();
  }
}

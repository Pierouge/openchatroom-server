using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

public class User
{

  public User() { }

  public User(string username, string visibleName, string salt, string verifier)
  {
    Username = username;
    VisibleName = visibleName;
    Salt = salt;
    Verifier = verifier;
  }

  [Required]
  [StringLength(32)]
  [Column("id")]
  public string Id { get; set; } = IdGenerator.GenerateId();

  [Required]
  [StringLength(32)]
  [Column("username")]
  [NotNullOrWhiteSpace]
  [UsernameFormat]
  public string Username { get; set; } = null!;

  [Required]
  [StringLength(64)]
  [Column("visibleName")]
  [NotNullOrWhiteSpace]
  public string VisibleName { get; set; } = null!;

  [Required]
  [StringLength(512)]
  [Column("verifier")]
  [NotNullOrWhiteSpace]
  public string Verifier { get; set; } = null!;

  [Required]
  [StringLength(512)]
  [Column("salt")]
  [NotNullOrWhiteSpace]
  public string Salt { get; set; } = null!;

  [Required]
  [Column("isAdmin")]
  public bool IsAdmin { get; set; } = false;

  [Timestamp]
  [Column("RowVersion")]
  public byte[] RowVersion { get; set; } = [];

  // Set foreign keys here
  [JsonIgnore] public List<Server> Servers { get; } = [];
  [JsonIgnore] public List<Server> OwnedServers { get; } = [];
  [JsonIgnore] public List<Message> Messages { get; } = [];
  [JsonIgnore] public List<Channel> PrivateChannels { get; } = [];
  [JsonIgnore] public List<FriendRequest> SentRequests { get; } = [];
  [JsonIgnore] public List<FriendRequest> ReceivedRequests { get; } = [];
  [JsonIgnore] public List<UserToken> UserTokens { get; } = [];

  // Public info about User
  public record UserInfo(
      string Id,
      string Username,
      string VisibleName,
      bool IsAdmin);

  // NOTE: ALWAYS use this instead of serializing users for online export
  public UserInfo GetInfo()
  {
    return new(Id, Username, VisibleName, IsAdmin);
  }
}

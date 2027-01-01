using Microsoft.Extensions.Configuration;

namespace OpenChatRoom.Tests.Helpers;

public static class TestConfig
{
  public const string Authority = "https://auth.openchatroom.test";
  public const string Audience = "openchatroom";
  public const int LifeTimeMinutes = 15;
  public const int RefreshLifeTimeDays = 7;

  public static IConfiguration Create()
  {
    return new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
      ["Jwt:Authority"] = Authority,
      ["Jwt:Audience"] = Audience,
      ["Jwt:LifeTimeMinutes"] = LifeTimeMinutes.ToString(),
      ["Jwt:RefreshLifeTimeDays"] = RefreshLifeTimeDays.ToString(),
        })
        .Build();
  }
}
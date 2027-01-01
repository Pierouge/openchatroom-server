namespace OpenChatRoom.Tests.Services;

public class SrpInfoStorageTests
{
  private static SrpInfoStorage.Data Entry(string suffix = "1")
  {
    return new SrpInfoStorage.Data(
        ServerSecretEphemeral: $"serverEphemeral{suffix}",
        ClientPublicEphemeral: $"clientEphemeral{suffix}",
        Salt: $"salt{suffix}",
        Verifier: $"verifier{suffix}"
    );
  }

  [Fact]
  public void AddEntry_GetEntry_ReturnsStoredData()
  {
    SrpInfoStorage storage = new();
    SrpInfoStorage.Data entry = Entry();

    storage.AddEntry("login-1", entry);

    Assert.Equal(entry, storage.GetEntry("login-1"));
  }

  [Fact]
  public void GetEntry_UnknownKey_ReturnsNull()
  {
    SrpInfoStorage storage = new();

    Assert.Null(storage.GetEntry("nope"));
  }

  [Fact]
  public void AddEntry_SameKey_OverwritesPrevious()
  {
    SrpInfoStorage storage = new();

    storage.AddEntry("login-1", Entry("first"));
    storage.AddEntry("login-1", Entry("second"));

    Assert.Equal(Entry("second"), storage.GetEntry("login-1"));
  }

  [Fact]
  public void RemoveEntry_ExistingKey_ReturnsTrueAndRemoves()
  {
    SrpInfoStorage storage = new();
    storage.AddEntry("login-1", Entry());

    Assert.True(storage.RemoveEntry("login-1"));
    Assert.Null(storage.GetEntry("login-1"));
  }

  [Fact]
  public void RemoveEntry_ExistingKey_CalledTwice_SecondReturnsFalse()
  {
    SrpInfoStorage storage = new();
    storage.AddEntry("login-1", Entry());

    storage.RemoveEntry("login-1");

    Assert.False(storage.RemoveEntry("login-1"));
  }

  [Fact]
  public void RemoveEntry_UnknownKey_ReturnsFalse()
  {
    SrpInfoStorage storage = new();

    Assert.False(storage.RemoveEntry("nope"));
  }

  [Fact]
  public async Task CleanDictionaryAsync_FreshEntries_SurviveLongDelay()
  {
    SrpInfoStorage storage = new();
    storage.AddEntry("login-1", Entry("a"));
    storage.AddEntry("login-2", Entry("b"));

    await storage.CleanDictionaryAsync(TimeSpan.FromDays(1));

    Assert.NotNull(storage.GetEntry("login-1"));
    Assert.NotNull(storage.GetEntry("login-2"));
  }

  [Fact]
  public async Task CleanDictionaryAsync_ZeroDelay_RemovesAllEntries()
  {
    SrpInfoStorage storage = new();
    storage.AddEntry("login-1", Entry("a"));
    storage.AddEntry("login-2", Entry("b"));

    // Guarantee at least one tick elapsed since AddEntry stamped the entries
    await Task.Delay(TimeSpan.FromMilliseconds(5));

    await storage.CleanDictionaryAsync(TimeSpan.Zero);

    Assert.Null(storage.GetEntry("login-1"));
    Assert.Null(storage.GetEntry("login-2"));
  }

  [Fact]
  public async Task CleanDictionaryAsync_EmptyStorage_DoesNotThrow()
  {
    SrpInfoStorage storage = new();

    await storage.CleanDictionaryAsync(TimeSpan.Zero);
  }
}
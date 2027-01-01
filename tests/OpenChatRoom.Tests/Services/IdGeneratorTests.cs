namespace OpenChatRoom.Tests.Services;

public class IdGeneratorTests
{
  [Fact]
  public void GenerateId_Returns32CharLowercaseHex()
  {
    string id = IdGenerator.GenerateId();

    Assert.Equal(32, id.Length);
    Assert.Matches("^[0-9a-f]{32}$", id);
  }

  [Fact]
  public void GenerateId_IsUniqueAcrossCalls()
  {
    HashSet<string> ids = [.. Enumerable.Range(0, 1000).Select(_ => IdGenerator.GenerateId())];

    Assert.Equal(1000, ids.Count);
  }
}
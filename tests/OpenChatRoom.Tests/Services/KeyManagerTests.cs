using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace OpenChatRoom.Tests.Services;

public class KeyManagerTests : IDisposable
{
  private readonly string _directory;

  public KeyManagerTests()
  {
    _directory = Path.Combine(Path.GetTempPath(), "openchatroom-keytests", Guid.NewGuid().ToString("N"));
  }

  public void Dispose()
  {
    if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
  }

  private string KeyPath(string fileName = "jwt.key") => Path.Combine(_directory, fileName);

  [Fact]
  public void GetOrGenKey_MissingFile_GeneratesAndPersistsKey()
  {
    SymmetricSecurityKey key = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(32, key.Key.Length);
    Assert.True(File.Exists(KeyPath()));

    string hex = File.ReadAllText(KeyPath());
    Assert.Equal(64, hex.Length);
    Assert.Equal(hex, hex.ToLowerInvariant());
    Assert.Equal(Convert.ToHexString(key.Key).ToLowerInvariant(), hex);
  }

  [Fact]
  public void GetOrGenKey_CreatesMissingDirectories()
  {
    string path = Path.Combine(_directory, "nested", "deeper", "jwt.key");

    SymmetricSecurityKey key = KeyManager.GetOrGenKey(path);

    Assert.True(File.Exists(path));
    Assert.Equal(32, key.Key.Length);
  }

  [Fact]
  public void GetOrGenKey_ValidLowercaseHexFile_ReusesExistingKey()
  {
    Directory.CreateDirectory(_directory);
    byte[] expected = RandomNumberGenerator.GetBytes(32);
    File.WriteAllText(KeyPath(), Convert.ToHexString(expected).ToLowerInvariant());

    SymmetricSecurityKey key = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(expected, key.Key);
  }

  [Fact]
  public void GetOrGenKey_ValidUppercaseHexFile_StillReuses()
  {
    Directory.CreateDirectory(_directory);
    byte[] expected = RandomNumberGenerator.GetBytes(32);
    File.WriteAllText(KeyPath(), Convert.ToHexString(expected));

    SymmetricSecurityKey key = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(expected, key.Key);
  }

  [Fact]
  public void GetOrGenKey_GarbageContent_Regenerates()
  {
    Directory.CreateDirectory(_directory);
    File.WriteAllText(KeyPath(), "not-a-hex-key");

    SymmetricSecurityKey key = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(32, key.Key.Length);
    string hex = File.ReadAllText(KeyPath());
    Assert.Matches("^[0-9a-f]{64}$", hex);
  }

  [Fact]
  public void GetOrGenKey_WrongLengthKey_Regenerates()
  {
    Directory.CreateDirectory(_directory);
    byte[] shortKey = RandomNumberGenerator.GetBytes(31);
    File.WriteAllText(KeyPath(), Convert.ToHexString(shortKey).ToLowerInvariant());

    SymmetricSecurityKey key = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(32, key.Key.Length);
    string hex = File.ReadAllText(KeyPath());
    Assert.Matches("^[0-9a-f]{64}$", hex);
  }

  [Fact]
  public void GetOrGenKey_CalledTwice_ReturnsTheSameKey()
  {
    SymmetricSecurityKey first = KeyManager.GetOrGenKey(KeyPath());
    SymmetricSecurityKey second = KeyManager.GetOrGenKey(KeyPath());

    Assert.Equal(first.Key, second.Key);
  }
}
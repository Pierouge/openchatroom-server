using Microsoft.AspNetCore.DataProtection;

namespace OpenChatRoom.Tests.Services;

public class MessageEncryptorTests
{
  private static MessageEncryptor CreateEncryptor()
  {
    return new MessageEncryptor(new EphemeralDataProtectionProvider());
  }

  [Fact]
  public void EncryptDecrypt_RoundTrips()
  {
    MessageEncryptor encryptor = CreateEncryptor();
    string plaintext = "Hello, chatroom! 🔐";

    string ciphertext = encryptor.Encrypt(plaintext);

    Assert.NotEqual(plaintext, ciphertext);
    Assert.Equal(plaintext, encryptor.Decrypt(ciphertext));
  }

  [Fact]
  public void Encrypt_SamePlaintext_ProducesDifferentCiphertexts()
  {
    MessageEncryptor encryptor = CreateEncryptor();

    string first = encryptor.Encrypt("same message");
    string second = encryptor.Encrypt("same message");

    Assert.NotEqual(first, second);
  }

  [Fact]
  public void EncryptDecrypt_MultipleMessages_AreIndependent()
  {
    MessageEncryptor encryptor = CreateEncryptor();

    string first = encryptor.Encrypt("first");
    string second = encryptor.Encrypt("second");

    Assert.Equal("first", encryptor.Decrypt(first));
    Assert.Equal("second", encryptor.Decrypt(second));
  }

  [Fact]
  public void Decrypt_TamperedCiphertext_Throws()
  {
    MessageEncryptor encryptor = CreateEncryptor();
    string ciphertext = encryptor.Encrypt("secret message");

    char[] chars = ciphertext.ToCharArray();
    int middle = chars.Length / 2;
    chars[middle] = chars[middle] == 'A' ? 'B' : 'A';

    Assert.ThrowsAny<Exception>(() => encryptor.Decrypt(new string(chars)));
  }
}
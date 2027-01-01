using System.ComponentModel.DataAnnotations;

namespace OpenChatRoom.Tests.Validation;

public class UsernameFormatAttributeTests
{
  private class Model
  {
    [UsernameFormat]
    public string Username { get; set; } = null!;
  }

  private static (bool IsValid, string? ErrorMessage) Validate(string? value)
  {
    Model model = new() { Username = value! };
    List<ValidationResult> results = [];
    ValidationContext context = new(model, serviceProvider: null, items: null);

    bool isValid = Validator.TryValidateObject(model, context, results, validateAllProperties: true);

    return (isValid, results.FirstOrDefault()?.ErrorMessage);
  }

  [Theory]
  [InlineData("alice")]
  [InlineData("alice123")]
  [InlineData("0")]
  [InlineData("a1b2c3")]
  [InlineData("lowercaseonly")]
  public void ValidUsernames_Pass(string username)
  {
    Assert.True(Validate(username).IsValid);
  }

  [Theory]
  [InlineData("Alice")]       // uppercase
  [InlineData("ALICE123")]    // uppercase
  [InlineData("a b")]         // space
  [InlineData("a-b")]         // dash
  [InlineData("a_b")]         // underscore
  [InlineData("a.b")]         // dot
  [InlineData("élise")]       // non-ascii
  [InlineData("")]            // empty
  public void InvalidUsernames_Fail(string username)
  {
    (bool isValid, string? error) = Validate(username);

    Assert.False(isValid);
    Assert.Equal("Username contains invalid characters.", error);
  }

  [Fact]
  public void Null_Fails()
  {
    (bool isValid, string? error) = Validate(value: null);

    Assert.False(isValid);
    Assert.Equal("Username must be a string.", error);
  }
}
using System.ComponentModel.DataAnnotations;

namespace OpenChatRoom.Tests.Validation;

public class NotNullOrWhiteSpaceAttributeTests
{
  private class Model
  {
    [NotNullOrWhiteSpace]
    public string Value { get; set; } = null!;
  }

  private static (bool IsValid, string? ErrorMessage) Validate(string? value)
  {
    Model model = new() { Value = value! };
    List<ValidationResult> results = [];
    ValidationContext context = new(model, serviceProvider: null, items: null);

    bool isValid = Validator.TryValidateObject(model, context, results, validateAllProperties: true);

    return (isValid, results.FirstOrDefault()?.ErrorMessage);
  }

  [Theory]
  [InlineData("alice")]
  [InlineData("Alice B")]
  [InlineData("0")]
  public void NonBlankValues_Pass(string value)
  {
    Assert.True(Validate(value).IsValid);
  }

  [Theory]
  [InlineData("")]
  [InlineData(" ")]
  [InlineData("   ")]
  [InlineData("\t")]
  [InlineData("\n")]
  public void BlankValues_Fail(string value)
  {
    (bool isValid, string? error) = Validate(value);

    Assert.False(isValid);
    Assert.Equal("Value cannot be null, empty, or whitespace.", error);
  }

  [Fact]
  public void Null_Fails()
  {
    (bool isValid, string? error) = Validate(value: null);

    Assert.False(isValid);
    Assert.Equal("Value cannot be null, empty, or whitespace.", error);
  }
}
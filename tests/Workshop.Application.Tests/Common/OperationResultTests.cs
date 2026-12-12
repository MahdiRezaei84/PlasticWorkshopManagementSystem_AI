using Workshop.Application.Common;

namespace Workshop.Application.Tests.Common;

public class OperationResultTests
{
    [Fact]
    public void Success_IsSucceededWithMessageAndNoFieldErrors()
    {
        var result = OperationResult.Success("ok");

        Assert.True(result.IsSucceeded);
        Assert.Equal("ok", result.Message);
        Assert.Empty(result.FieldErrors);
    }

    [Fact]
    public void Failed_IsNotSucceededWithMessage()
    {
        var result = OperationResult.Failed("failed");

        Assert.False(result.IsSucceeded);
        Assert.Equal("failed", result.Message);
        Assert.Empty(result.FieldErrors);
    }

    [Fact]
    public void Failed_WithFieldErrors_KeepsACopyOfTheErrors()
    {
        var errors = new Dictionary<string, string> { ["Amount"] = "required" };

        var result = OperationResult.Failed("failed", errors);
        errors.Add("Other", "late");

        Assert.False(result.IsSucceeded);
        Assert.Single(result.FieldErrors);
        Assert.Equal("required", result.FieldErrors["Amount"]);
    }
}

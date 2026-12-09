using Xunit;

namespace ChatApp.Api.Tests;

public class UnitTest1
{
    [Fact]
    public void ValidMessageRequest_ContainsUserAndText()
    {
        // Arrange
        var user = "Mayank";
        var text = "Hello ChatApp";

        // Act
        var request = new TestMessageRequest(user, text);

        // Assert
        Assert.Equal("Mayank", request.User);
        Assert.Equal("Hello ChatApp", request.Text);
    }

    private record TestMessageRequest(string User, string Text);
}
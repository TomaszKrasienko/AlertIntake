using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services.Implementations;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogRedactorTests
{
    [Theory]
    [InlineData("Authorization: Bearer abc.def-123", "Authorization: Bearer [REDACTED:token]")]
    [InlineData("jwt eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.sig_part-1 used", "jwt [REDACTED:jwt] used")]
    [InlineData("login failed password=hunter2 for user", "login failed password=[REDACTED:secret] for user")]
    [InlineData("got \"password\": \"hunter2\" in body", "got \"password\": \"[REDACTED:secret]\" in body")]
    [InlineData("access_token=abc123&x=1", "access_token=[REDACTED:secret]&x=1")]
    [InlineData("Server=db;User Id=sa;Password=P@ss;", "Server=db;User Id=sa;Password=[REDACTED:secret];")]
    [InlineData("mail to jan.kowalski@example.com sent", "mail to [REDACTED:email] sent")]
    [InlineData("client 10.0.12.7 timed out", "client [REDACTED:ip] timed out")]
    [InlineData("card 4111 1111 1111 1111 declined", "card [REDACTED:card] declined")]
    public void GivenSensitiveValue_WhenRedact_ThenReplacedWithTypedMarker(string message, string expected)
    {
        // Act
        var result = _sut.Redact([Entry(message)]);

        // Assert
        result.ShouldBe([Entry(expected)]);
    }

    [Theory]
    [InlineData("Order 42 failed with status 500")]
    [InlineData("Started at 1765533600000")]
    public void GivenPlainMessage_WhenRedact_ThenUnchanged(string message)
    {
        // Act
        var result = _sut.Redact([Entry(message)]);

        // Assert
        result.ShouldBe([Entry(message)]);
    }

    [Fact]
    public void GivenUrlWithCredentials_WhenRedactText_ThenPasswordReplaced()
    {
        // Act
        var result = _sut.RedactText("cannot reach postgres://app:hunter2@db.internal/orders");

        // Assert
        result.ShouldBe("cannot reach postgres://app:[REDACTED:secret]@db.internal/orders");
    }

    #region Arrange

    private readonly LogRedactor _sut = new();

    private static LogEntryDto Entry(string message) =>
        new(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero), "Error", message);

    #endregion
}

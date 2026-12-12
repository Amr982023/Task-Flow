using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.UnitTests.Domain;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_normalizes_the_email_to_lower_case()
    {
        var user = User.Create("Amr Ali", "  Amr.Ali@Example.COM ", "hash", SystemRole.StandardUser, null, Now).Value;

        user.Email.Should().Be("amr.ali@example.com");
        user.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    [InlineData("two@@example.com")]
    [InlineData("white space@example.com")]
    public void Create_rejects_invalid_emails(string email)
    {
        User.Create("Amr", email, "hash", SystemRole.StandardUser, null, Now).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Create_requires_a_password_hash()
    {
        User.Create("Amr", "amr@example.com", " ", SystemRole.StandardUser, null, Now).Error
            .Should().Be(UserErrors.PasswordHashRequired);
    }

    [Fact]
    public void Deactivate_and_Activate_toggle_the_account()
    {
        var user = User.Create("Amr", "amr@example.com", "hash", SystemRole.StandardUser, null, Now).Value;

        user.Deactivate().IsSuccess.Should().BeTrue();
        user.Deactivate().IsFailure.Should().BeTrue();
        user.Activate().IsSuccess.Should().BeTrue();
    }
}

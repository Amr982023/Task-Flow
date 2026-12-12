using TaskFlow.Domain.Common;

namespace TaskFlow.UnitTests.Domain;

public class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("X.NotFound", "missing");

    [Fact]
    public void A_successful_result_exposes_its_value()
    {
        Result<int> result = 42;

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void A_failed_result_converts_from_an_error_and_hides_the_value()
    {
        Result<int> result = SomeError;

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(SomeError);
        var read = () => result.Value;
        read.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void A_failure_must_carry_an_error()
    {
        var create = () => Result.Failure(Error.None);

        create.Should().Throw<ArgumentException>();
    }
}

namespace Vibe.UI.Tests.Services;

public class FormValidatorsTests
{
    [Fact]
    public void CreditCard_RejectsNumbersShorterThanStandardCardLengths()
    {
        var validator = FormValidators.CreditCard();

        var result = validator("0");

        result.ShouldBe("Card number must be between 12 and 19 digits");
    }

    [Theory]
    [InlineData("4111 1111 1111 1111")]
    [InlineData("3782-822463-10005")]
    [InlineData("4222 2222 2222 2")]
    public void CreditCard_AcceptsConventionalValidCardNumbers(string cardNumber)
    {
        var validator = FormValidators.CreditCard();

        var result = validator(cardNumber);

        result.ShouldBeNull();
    }

    [Fact]
    public void CreditCard_RejectsNonDigitCharactersAfterRemovingAcceptedSeparators()
    {
        var validator = FormValidators.CreditCard();

        var result = validator("4111 1111 1111 111a");

        result.ShouldBe("Card number must contain only digits");
    }

    [Fact]
    public void CreditCard_RejectsNumbersLongerThanStandardCardLengths()
    {
        var validator = FormValidators.CreditCard();

        var result = validator("41111111111111111111");

        result.ShouldBe("Card number must be between 12 and 19 digits");
    }

    [Theory]
    [InlineData("name@example.com", true)]
    [InlineData("first.last+tag@mail.example.co.uk", true)]
    [InlineData("a@b.c", true)]
    [InlineData("name@example", false)]
    [InlineData("name@.com", false)]
    [InlineData("name@example.", false)]
    [InlineData("@example.com", false)]
    [InlineData("name@@example.com", false)]
    [InlineData("na me@example.com", false)]
    [InlineData("name@example.com ", false)]
    [InlineData("name", false)]
    public void Email_ChecksTheShapeOfAnAddress(string value, bool valid)
    {
        (FormValidators.Email()(value) is null).ShouldBe(valid);
    }

    [Fact]
    public void Email_AnswersAtOnceForVeryLongText()
    {
        var text = "a@" + new string('.', 500_000) + "@";

        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var result = FormValidators.Email("Email")(text);

        result.ShouldBe("Email must be a valid email address");
        elapsed.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Pattern_StopsWhenThePatternTakesTooLong()
    {
        var validator = FormValidators.Pattern("^(a+)+$", "Letters only");

        var result = await Task.Run(() => validator(new string('a', 40) + "!"))
            .WaitAsync(TimeSpan.FromSeconds(20));

        result.ShouldBe("Letters only");
    }
}

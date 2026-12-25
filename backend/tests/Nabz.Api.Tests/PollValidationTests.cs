using Nabz.Api.Controllers;
using Xunit;

namespace Nabz.Api.Tests;

public sealed class PollValidationTests
{
    [Fact]
    public void AcceptsValidPollWithTwoOptions()
    {
        var request = new SavePollRequest { Question = "کدام موضوع را بیشتر می‌پسندید؟", Options = ["فرهنگ", "فناوری"], IsActive = true };
        Assert.Null(AdminPollsController.Validate(request));
    }

    [Fact]
    public void RejectsQuestionWithoutText()
    {
        var request = new SavePollRequest { Question = " ", Options = ["بله", "خیر"] };
        Assert.NotNull(AdminPollsController.Validate(request));
    }

    [Fact]
    public void RejectsFewerThanTwoOptions()
    {
        var request = new SavePollRequest { Question = "پرسش", Options = ["فقط یک گزینه"] };
        Assert.NotNull(AdminPollsController.Validate(request));
    }

    [Fact]
    public void RejectsDuplicateOptionsIgnoringCase()
    {
        var request = new SavePollRequest { Question = "پرسش", Options = ["News", "news"] };
        Assert.Contains("تکراری", AdminPollsController.Validate(request));
    }

    [Fact]
    public void RejectsPastClosingTime()
    {
        var request = new SavePollRequest { Question = "پرسش", Options = ["بله", "خیر"], EndsAtUtc = DateTime.UtcNow.AddMinutes(-1) };
        Assert.Contains("آینده", AdminPollsController.Validate(request));
    }
}

using qatu.application.service.impl.email;

namespace qatu.tests.unit.application.service;

public class EmailTemplatesTests
{
    [Fact]
    public void AcceptedRequestTemplate_ContainsDecisionAndSessionInstructions()
    {
        var subject = EmailTemplates.GetAcceptedRequestSubject();
        var body = EmailTemplates.GetAcceptedRequestBody();

        Assert.Contains("accepted", subject, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("accepted", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sign in again", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("The Qatu team", body);
    }

    [Fact]
    public void RejectedRequestTemplate_ContainsDecisionAndRetryPeriod()
    {
        var subject = EmailTemplates.GetRejectedRequestSubject();
        var body = EmailTemplates.GetRejectedRequestBody();

        Assert.Contains("salesperson request", subject, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not accepted", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("30 days", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("The Qatu team", body);
    }
}

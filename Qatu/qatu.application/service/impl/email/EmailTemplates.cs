namespace qatu.application.service.impl.email;

/// <summary>
/// Provides the plain-text content used for salesperson request notifications.
/// </summary>
public static class EmailTemplates
{
    public static string GetAcceptedRequestSubject()
    {
        return "Your salesperson request has been accepted";
    }
    
    public static string GetRejectedRequestSubject()
    {
        return "Update on your salesperson request";
    }

    public static string GetRejectedRequestBody()
    {
        return """
               Hello,

               We reviewed your request to become a salesperson on Qatu. Unfortunately, your request was not accepted at this time.

               You can submit a new request 30 days after your previous request was sent. Before applying again, please verify that your address and seller information are complete and up to date.

               Thank you for your interest in selling on Qatu.

               Regards,
               The Qatu team
               """;
    }

    public static string GetAcceptedRequestBody()
    {
        return """
               Hello,

               Your request to become a salesperson on Qatu has been accepted. Your salesperson profile is now active, and you can start using the seller features available to your account.

               To receive your updated permissions, refresh your session or sign in again before accessing the seller features.

               Welcome to Qatu!

               Regards,
               The Qatu team
               """;
    }
}

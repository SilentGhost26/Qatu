using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;

if (args.Length < 2)
{
    Console.WriteLine("Arguments are missing");
    Console.WriteLine("Run the program with the following command: dotnet run <projectId> <email>");
    return;
}

var projectId = args[0];
var email = args[1];
FirebaseApp.Create(new AppOptions
    {
        Credential = GoogleCredential.GetApplicationDefault(),
        ProjectId = projectId
    });

var user = await FirebaseAuth.DefaultInstance.GetUserByEmailAsync(email);
if (user == null)
{
    Console.WriteLine($"User with email {email} not found");
    Console.WriteLine("Ensure that a user with the email is already added in your firebase project");
}

var claims = new Dictionary<string, object>(user.CustomClaims ?? new Dictionary<string, object>())
{
    ["role"] = new[] { "Admin" }
};

await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(user.Uid, claims);

Console.WriteLine($"User with email {email} now is admin");
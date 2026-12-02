namespace qatu.application.Exceptions;

/// <summary>Indicates that an authenticated user cannot access the requested resource.</summary>
/// <param name="message">The reason access is denied.</param>
public class ForbiddenException(string message) : Exception(message);

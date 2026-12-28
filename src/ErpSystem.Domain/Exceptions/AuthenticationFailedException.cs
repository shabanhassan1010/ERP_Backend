namespace ErpSystem.Domain.Exceptions;

// The person could not be signed in. The middleware turns it into 401.
public class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message) : base(message)
    {
    }
}

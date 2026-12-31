namespace ErpSystem.Domain.Exceptions;

// Signed in, but not allowed. For rules that depend on the position, because [Authorize] knows only the login roles. The middleware turns it into 403.
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}

namespace ErpSystem.Domain.Exceptions;

// Somebody already has this value, such as a company code. The middleware turns it into 409.
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

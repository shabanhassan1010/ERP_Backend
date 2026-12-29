namespace ErpSystem.Domain.Exceptions;

// The row does not exist. The middleware turns it into 404.
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

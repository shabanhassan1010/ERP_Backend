namespace ErpSystem.Domain.Exceptions;

// The request is well formed, but a rule of the system refuses it. The middleware turns it into 422.
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message)
    {
    }
}

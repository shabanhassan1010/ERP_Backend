namespace ErpSystem.Domain.Exceptions;

// Somebody else saved the same row after this person opened it. The middleware turns it into 409 with its own code, so the screen can offer to load it again.
public class ConcurrencyException : Exception
{
    public ConcurrencyException() : base("Somebody else has changed this since you opened it. Open it again, then make your change.")
    {
    }
}

namespace ErpSystem.Application.Interfaces;

// Who sent this request. It comes from the access token, never from the body, so nobody can write another person's id.
public interface ICurrentUser
{
    Guid UserId { get; }
}

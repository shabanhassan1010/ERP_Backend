namespace ErpSystem.Domain.Identity;

// Table RefreshToken: keeps a person signed in after the short access token ends.
// Not in the ERD, because it is technical. Only the hash is stored, never the token itself.
public class RefreshToken
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }          // the 3 hours without use: each refresh gives a new token with a new time
    public DateTime SessionStartedAt { get; set; }   // the 12 hours in all: time of the password sign-in, copied to each new token
    public bool IsRevoked { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Me.DTOs;

// The page "My profile". The name and the login roles are in GET /me/access already.
public class MyProfileResponse
{
    public PositionLevel? PositionLevel { get; set; }   // null = this login has no employee, such as the first HR login
}

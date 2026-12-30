using ErpSystem.Application.Features.Me.DTOs;
using MediatR;

namespace ErpSystem.Application.Features.Me.Queries.GetMyProfile;

// Empty on purpose: "me" comes from the token, so nobody can ask about another person.
public record GetMyProfileQuery : IRequest<MyProfileResponse>;

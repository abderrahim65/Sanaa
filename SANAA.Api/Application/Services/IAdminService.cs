using SANAA.Api.Contracts.Admin;

namespace SANAA.Api.Application.Services;

public interface IAdminService
{
    Task<AdminAiStatusDto> GetAiStatusAsync(CancellationToken cancellationToken);

    Task<RollbackAiIndexResult> RollbackAiIndexAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken cancellationToken);

    Task<UpdateUserStatusResult> UpdateUserStatusAsync(
        Guid targetUserId,
        Guid currentAdminId,
        bool isActive,
        CancellationToken cancellationToken);
}

public enum RollbackAiIndexOutcome
{
    RolledBack,
    Unavailable,
    Conflict
}

public sealed record RollbackAiIndexResult(
    RollbackAiIndexOutcome Outcome,
    AdminAiRollbackDto? Rollback,
    string? Error);

public enum UpdateUserStatusOutcome
{
    Updated,
    NotFound,
    CannotDisableSelf,
    LastActiveAdministrator,
    IdentityFailure
}

public sealed record UpdateUserStatusResult(
    UpdateUserStatusOutcome Outcome,
    IReadOnlyList<string> Errors);

using SANAA.Api.Contracts.Requests;

namespace SANAA.Api.Application.Services;

public interface IRequestService
{
    Task<RequestPageDto> GetPageAsync(
        Guid clientId,
        bool isStaff,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<RequestDetailDto?> GetByIdAsync(
        Guid id,
        Guid clientId,
        bool isStaff,
        CancellationToken cancellationToken);

    Task<RequestSummaryDto?> CreateAsync(
        Guid clientId,
        CreateRequestDto request,
        CancellationToken cancellationToken);

    Task<RequestMessageDto?> AddMessageAsync(
        Guid requestId,
        Guid authorId,
        bool isStaff,
        string body,
        CancellationToken cancellationToken);
}

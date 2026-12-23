using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SANAA.Api.Contracts.Admin;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;

namespace SANAA.Api.Application.Services;

public sealed class AdminService(
    SanaaDbContext dbContext,
    UserManager<AppUser> userManager,
    IHttpClientFactory httpClientFactory,
    CatalogueVersionProvider catalogueVersionProvider,
    ILogger<AdminService> logger) : IAdminService
{
    public async Task<AdminAiStatusDto> GetAiStatusAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTimeOffset.UtcNow.AddHours(-24);
        var searches = await dbContext.SearchQueryLogs
            .AsNoTracking()
            .Where(search => search.CreatedAt >= cutoff)
            .OrderByDescending(search => search.CreatedAt)
            .Take(1000)
            .ToArrayAsync(cancellationToken);
        var feedbackCount = await dbContext.SearchFeedback
            .AsNoTracking()
            .CountAsync(feedback => feedback.CreatedAt >= cutoff, cancellationToken);
        var usefulCount = await dbContext.SearchFeedback
            .AsNoTracking()
            .CountAsync(
                feedback => feedback.CreatedAt >= cutoff && feedback.IsUseful,
                cancellationToken);

        AiStatusResponse? aiStatus = null;
        try
        {
            using var response = await httpClientFactory.CreateClient("AiSearch")
                .GetAsync("admin/status", cancellationToken);
            response.EnsureSuccessStatusCode();
            aiStatus = await response.Content.ReadFromJsonAsync<AiStatusResponse>(
                cancellationToken: cancellationToken)
                ?? throw new JsonException("The AI status response was empty.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "AI status unavailable; serving local metrics.");
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "AI status response invalid; serving local metrics.");
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "AI status timed out; serving local metrics.");
        }

        var durations = searches.Select(search => search.DurationMs).Order().ToArray();
        var recentLatencies = searches.Take(20).Reverse().Select(search => search.DurationMs).ToArray();
        return new AdminAiStatusDto(
            aiStatus?.Available ?? false,
            aiStatus?.Mode ?? "text",
            aiStatus?.ModelVersion ?? "unavailable",
            aiStatus?.IndexVersion ?? catalogueVersionProvider.Version,
            aiStatus?.CatalogueFingerprint ?? catalogueVersionProvider.Version,
            aiStatus?.Documents ?? 0,
            aiStatus?.PublishedAt,
            searches.Length,
            searches.Length == 0 ? 0 : (double)searches.Count(search => !search.Succeeded) / searches.Length,
            Percentile(durations, 0.50),
            Percentile(durations, 0.95),
            feedbackCount == 0 ? 0 : (double)usefulCount / feedbackCount,
            aiStatus?.PreviousVersion,
            aiStatus?.CanRollback ?? false,
            recentLatencies);
    }

    public async Task<RollbackAiIndexResult> RollbackAiIndexAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClientFactory.CreateClient("AiSearch")
                .PostAsync("admin/rollback", content: null, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                return new RollbackAiIndexResult(
                    RollbackAiIndexOutcome.Conflict,
                    null,
                    "Aucune version précédente disponible pour le retour arrière.");
            }
            response.EnsureSuccessStatusCode();
            var payload = await response.Content.ReadFromJsonAsync<AiRollbackResponse>(
                cancellationToken: cancellationToken)
                ?? throw new JsonException("Empty rollback response.");
            return new RollbackAiIndexResult(
                RollbackAiIndexOutcome.RolledBack,
                new AdminAiRollbackDto(
                    payload.Status,
                    payload.ActiveVersion,
                    payload.Mode,
                    payload.ModelVersion),
                null);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "AI rollback failed: service unavailable.");
            return new RollbackAiIndexResult(
                RollbackAiIndexOutcome.Unavailable,
                null,
                "Le service IA est indisponible.");
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "AI rollback response invalid.");
            return new RollbackAiIndexResult(
                RollbackAiIndexOutcome.Unavailable,
                null,
                "Réponse invalide du service IA.");
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "AI rollback timed out.");
            return new RollbackAiIndexResult(
                RollbackAiIndexOutcome.Unavailable,
                null,
                "Le service IA n'a pas répondu à temps.");
        }
    }

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(
        CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.CreatedAt)
            .Take(500)
            .ToArrayAsync(cancellationToken);
        var result = new List<AdminUserDto>(users.Length);
        foreach (var user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new AdminUserDto(
                user.Id,
                user.Email ?? string.Empty,
                user.DisplayName,
                roles.ToArray(),
                user.IsActive,
                user.CreatedAt));
        }

        return result;
    }

    public async Task<UpdateUserStatusResult> UpdateUserStatusAsync(
        Guid targetUserId,
        Guid currentAdminId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var target = await userManager.FindByIdAsync(targetUserId.ToString());
        if (target is null)
        {
            return new UpdateUserStatusResult(UpdateUserStatusOutcome.NotFound, []);
        }

        if (!isActive && targetUserId == currentAdminId)
        {
            return new UpdateUserStatusResult(UpdateUserStatusOutcome.CannotDisableSelf, []);
        }

        if (!isActive && await userManager.IsInRoleAsync(target, "Admin"))
        {
            var activeAdmins = (await userManager.GetUsersInRoleAsync("Admin"))
                .Count(user => user.IsActive && user.Id != targetUserId);
            if (activeAdmins == 0)
            {
                return new UpdateUserStatusResult(
                    UpdateUserStatusOutcome.LastActiveAdministrator,
                    []);
            }
        }

        target.IsActive = isActive;
        var result = await userManager.UpdateAsync(target);
        return result.Succeeded
            ? new UpdateUserStatusResult(UpdateUserStatusOutcome.Updated, [])
            : new UpdateUserStatusResult(
                UpdateUserStatusOutcome.IdentityFailure,
                result.Errors.Select(error => error.Description).ToArray());
    }

    private static long Percentile(IReadOnlyList<long> values, double percentile)
    {
        if (values.Count == 0) return 0;
        var index = (int)Math.Ceiling(values.Count * percentile) - 1;
        return values[Math.Clamp(index, 0, values.Count - 1)];
    }

    private sealed class AiStatusResponse
    {
        [JsonPropertyName("available")]
        public bool Available { get; init; }

        [JsonPropertyName("mode")]
        public string Mode { get; init; } = string.Empty;

        [JsonPropertyName("model_version")]
        public string ModelVersion { get; init; } = string.Empty;

        [JsonPropertyName("index_version")]
        public string IndexVersion { get; init; } = string.Empty;

        [JsonPropertyName("catalogue_fingerprint")]
        public string CatalogueFingerprint { get; init; } = string.Empty;

        [JsonPropertyName("documents")]
        public int Documents { get; init; }

        [JsonPropertyName("published_at")]
        public DateTimeOffset? PublishedAt { get; init; }

        [JsonPropertyName("previous_version")]
        public string? PreviousVersion { get; init; }

        [JsonPropertyName("can_rollback")]
        public bool CanRollback { get; init; }
    }

    private sealed class AiRollbackResponse
    {
        [JsonPropertyName("status")]
        public string Status { get; init; } = string.Empty;

        [JsonPropertyName("active_version")]
        public string ActiveVersion { get; init; } = string.Empty;

        [JsonPropertyName("mode")]
        public string Mode { get; init; } = string.Empty;

        [JsonPropertyName("model_version")]
        public string ModelVersion { get; init; } = string.Empty;
    }
}

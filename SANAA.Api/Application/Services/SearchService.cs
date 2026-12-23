using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SANAA.Api.Domain;
using SANAA.Api.Infrastructure;
using SANAA.Api.Contracts.Products;

namespace SANAA.Api.Application.Services;

public sealed class SearchService(
    CatalogueVersionProvider catalogueVersionProvider,
    IProductService productService,
    IHttpClientFactory httpClientFactory,
    SanaaDbContext dbContext,
    ILogger<SearchService> logger)
{
    private const string FallbackModelVersion = "text-fallback-1.0.0";

    public async Task<SearchResponseDto> SearchAsync(
        SearchRequestDto request,
        Guid? clientId,
        CancellationToken cancellationToken)
    {
        var searchId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();
        var text = request.Text.Trim();
        var candidates = await productService.GetAdmissibleProductsAsync(
            request.Category,
            request.Material,
            request.MaxWidthCm,
            request.MaxDepthCm,
            request.MaxHeightCm,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return await BuildTextResponseAsync(
                searchId, text, request, stopwatch, degraded: false, null, clientId, cancellationToken);
        }

        if (string.IsNullOrEmpty(text))
        {
            return await BuildTextResponseAsync(
                searchId, text, request, stopwatch, degraded: false, null, clientId, cancellationToken);
        }

        try
        {
            using var response = await httpClientFactory.CreateClient("AiSearch").PostAsJsonAsync(
                "search",
                new AiSearchRequest
                {
                    Text = text,
                    AdmissibleIds = candidates.Select(candidate => candidate.Id.ToString()).ToArray(),
                    MaxResults = request.Limit
                },
                cancellationToken);
            response.EnsureSuccessStatusCode();

            var aiResponse = await response.Content.ReadFromJsonAsync<AiSearchResponse>(
                cancellationToken: cancellationToken)
                ?? throw new JsonException("The AI service returned an empty search response.");

            if (aiResponse.Results is null
                || string.IsNullOrWhiteSpace(aiResponse.ModelVersion)
                || string.IsNullOrWhiteSpace(aiResponse.IndexVersion)
                || !IsCompatibleIndexVersion(aiResponse.IndexVersion, catalogueVersionProvider.Version)
                || aiResponse.Mode is not ("tfidf" or "embeddings"))
            {
                throw new JsonException("The AI service returned an invalid search contract.");
            }

            var admissibleProducts = candidates.ToDictionary(product => product.Id);
            var results = aiResponse.Results
                .Where(result =>
                    Guid.TryParse(result.Id, out var id)
                    && admissibleProducts.ContainsKey(id)
                    && double.IsFinite(result.Score)
                    && result.Score >= 0
                    && result.Score <= 1
                    && result.Rank >= 1)
                .OrderBy(result => result.Rank)
                .ThenBy(result => result.Id, StringComparer.Ordinal)
                .DistinctBy(result => result.Id, StringComparer.Ordinal)
                .Take(request.Limit)
                .Select((result, index) => new SearchResultDto(
                    admissibleProducts[Guid.Parse(result.Id)],
                    result.Score,
                    index + 1))
                .ToArray();

            var responseMode = string.Equals(aiResponse.Mode, "embeddings", StringComparison.Ordinal)
                ? "semantic"
                : "tfidf";
            var searchResponse = new SearchResponseDto(
                searchId,
                responseMode,
                false,
                null,
                aiResponse.ModelVersion,
                aiResponse.IndexVersion,
                stopwatch.ElapsedMilliseconds,
                results);
            await RecordSearchAsync(text, clientId, searchResponse, cancellationToken);
            return searchResponse;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "AI search unavailable; using text fallback for {SearchId}.", searchId);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "AI search response invalid; using text fallback for {SearchId}.", searchId);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "AI search timed out; using text fallback for {SearchId}.", searchId);
        }

        return await BuildTextResponseAsync(
            searchId,
            text,
            request,
            stopwatch,
            degraded: true,
            "La recherche IA est indisponible. Les résultats utilisent la recherche textuelle.",
            clientId,
            cancellationToken);
    }

    private async Task<SearchResponseDto> BuildTextResponseAsync(
        Guid searchId,
        string text,
        SearchRequestDto request,
        Stopwatch stopwatch,
        bool degraded,
        string? message,
        Guid? clientId,
        CancellationToken cancellationToken)
    {
        var results = string.IsNullOrEmpty(text)
            ? (await productService.GetAdmissibleProductsAsync(
                    request.Category,
                    request.Material,
                    request.MaxWidthCm,
                    request.MaxDepthCm,
                    request.MaxHeightCm,
                    cancellationToken))
                .Take(request.Limit)
                .Select((product, index) => new SearchResultDto(product, 0, index + 1))
                .ToArray()
            : (await productService.SearchTextAsync(
                    text,
                    request.Category,
                    request.Material,
                    request.MaxWidthCm,
                    request.MaxDepthCm,
                    request.MaxHeightCm,
                    request.Limit,
                    cancellationToken))
                .Select((result, index) => new SearchResultDto(result.Product, result.Score, index + 1))
                .ToArray();

        var response = new SearchResponseDto(
            searchId,
            "text",
            degraded,
            message,
            FallbackModelVersion,
            catalogueVersionProvider.Version,
            stopwatch.ElapsedMilliseconds,
            results);
        await RecordSearchAsync(text, clientId, response, cancellationToken);
        return response;
    }

    private async Task RecordSearchAsync(
        string text,
        Guid? clientId,
        SearchResponseDto response,
        CancellationToken cancellationToken)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))
            .ToLowerInvariant();
        dbContext.SearchQueryLogs.Add(new SearchQueryLog
        {
            Id = response.SearchId,
            TextHash = hash,
            ResultCount = response.Results.Count,
            DurationMs = response.DurationMs,
            ModelVersion = response.ModelVersion,
            IndexVersion = response.IndexVersion,
            Mode = response.Mode,
            Succeeded = !response.Degraded,
            CreatedAt = DateTimeOffset.UtcNow,
            ClientId = clientId
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static bool IsCompatibleIndexVersion(string aiIndexVersion, string expectedVersion)
    {
        if (string.Equals(aiIndexVersion, expectedVersion, StringComparison.Ordinal))
        {
            return true;
        }

        const string prefix = "catalogue-";
        var expectedFingerprint = expectedVersion.StartsWith(prefix, StringComparison.Ordinal)
            ? expectedVersion[prefix.Length..]
            : expectedVersion;
        return !string.IsNullOrEmpty(expectedFingerprint)
            && aiIndexVersion.EndsWith($"-{expectedFingerprint}", StringComparison.Ordinal);
    }

    private sealed class AiSearchRequest
    {
        [JsonPropertyName("text")]
        public string Text { get; init; } = string.Empty;

        [JsonPropertyName("admissible_ids")]
        public IReadOnlyList<string> AdmissibleIds { get; init; } = [];

        [JsonPropertyName("max_results")]
        public int MaxResults { get; init; }
    }

    private sealed class AiSearchResponse
    {
        [JsonPropertyName("results")]
        public List<AiSearchResult> Results { get; init; } = [];

        [JsonPropertyName("model_version")]
        public string ModelVersion { get; init; } = string.Empty;

        [JsonPropertyName("index_version")]
        public string IndexVersion { get; init; } = string.Empty;

        [JsonPropertyName("duration_ms")]
        public long DurationMs { get; init; }

        [JsonPropertyName("mode")]
        public string Mode { get; init; } = string.Empty;
    }

    private sealed class AiSearchResult
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        [JsonPropertyName("score")]
        public double Score { get; init; }

        [JsonPropertyName("rank")]
        public int Rank { get; init; }
    }
}

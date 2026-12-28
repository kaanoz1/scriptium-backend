using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ScriptiumBackend.Utils.RateLimiting;

/// <summary>
/// Limits per visitor. Each one has a bucket that allows a burst and refills every second, so quick
/// clicks and typing pass while a script is slowed down. Our own services are not limited.
/// </summary>
public static class RateLimiting
{
    /// <summary>For endpoints that search the texts.</summary>
    public const string Search = "search";

    /// <summary>For endpoints that run the embedding model.</summary>
    public const string SemanticSearch = "semantic-search";

    private static readonly TimeSpan RefillPeriod = TimeSpan.FromSeconds(1);

    public static IServiceCollection AddScriptiumRateLimiter(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                context => PerVisitor(context, burst: 150, perSecond: 10));
            options.AddPolicy(Search, context => PerVisitor(context, burst: 60, perSecond: 2));
            options.AddPolicy(SemanticSearch, context => PerVisitor(context, burst: 20, perSecond: 1));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = Reject;
        });

    private static RateLimitPartition<string> PerVisitor(HttpContext context, int burst, int perSecond) =>
        ClientAddress.Visitor(context) is { } visitor
            ? RateLimitPartition.GetTokenBucketLimiter(visitor, _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = burst,
                TokensPerPeriod = perSecond,
                ReplenishmentPeriod = RefillPeriod,
                QueueLimit = 0,
            })
            : RateLimitPartition.GetNoLimiter("");

    private static async ValueTask Reject(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var wait = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? retryAfter
            : RefillPeriod;
        var seconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));

        var response = context.HttpContext.Response;
        response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        await response.WriteAsync("Too many requests. Please slow down.", cancellationToken);
    }
}

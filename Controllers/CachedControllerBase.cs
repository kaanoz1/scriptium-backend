using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using ScriptiumBackend.Interfaces;
using ScriptiumBackend.Services.ServiceInterfaces;

namespace ScriptiumBackend.Controllers;

/// <summary>
/// Common response handling: <c>{ data }</c> envelope, URL-keyed caching, 404 for <c>null</c> and a
/// logged 500 for unexpected errors.
/// </summary>
public abstract class CachedControllerBase(ICacheService cacheService, ILogger logger) : Controller
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(10);

    /// <summary>Serves from / stores into the URL cache.</summary>
    protected Task<IActionResult> Cached<T>(Func<Task<T?>> build, string? keySuffix = null,
        TimeSpan? validFor = null, string notFound = "Not found.") where T : class, ICacheable
    {
        var cacheKey = Request.GetEncodedPathAndQuery() + keySuffix;
        var lifetime = validFor ?? DefaultLifetime;

        return Respond(cacheKey, notFound, async () =>
        {
            if (await cacheService.Get<T>(cacheKey, lifetime) is { } cached) return cached.Data;

            var data = await build();
            if (data is not null) await cacheService.Save(cacheKey, data, lifetime);
            return data;
        });
    }

    /// <summary>For paged / filtered lists, which would only bloat the cache.</summary>
    protected Task<IActionResult> Uncached<T>(Func<Task<T?>> build) where T : class =>
        Respond(Request.GetEncodedPathAndQuery(), "Not found.", build);

    private async Task<IActionResult> Respond<T>(string path, string notFound, Func<Task<T?>> load) where T : class
    {
        try
        {
            var data = await load();
            return data is null ? NotFound(notFound) : Ok(new { data });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Endpoint failed: {Path}", path);
            return StatusCode(500, "Internal server error.");
        }
    }
}

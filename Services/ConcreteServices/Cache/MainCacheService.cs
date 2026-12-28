using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Classes;
using ScriptiumBackend.Db;
using ScriptiumBackend.Interfaces;
using ScriptiumBackend.Services.ServiceInterfaces;
using Util = ScriptiumBackend.Model.Util;

namespace ScriptiumBackend.Services.ConcreteServices.Cache;

public class MainCacheService(ScriptiumDbContext context) : ICacheService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(10);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public async Task<string?> GetPlain(string url)
    {
        var cache = await context.Caches
            .FirstOrDefaultAsync(c => c.Url == url);

        if (cache == null) return null;

        await RecordFetch(cache);

        return cache.Data;
    }

    public async Task<Util.Cache?> GetPlainCache(string url)
    {
        var cache = await context.Caches
            .FirstOrDefaultAsync(c => c.Url == url);

        if (cache is null)
            return null;

        await RecordFetch(cache);

        return cache;
    }

    private async Task RecordFetch(Util.Cache cache)
    {
        var record = new Util.CacheRecord
        {
            Cache = cache,
            FetchedAt = DateTime.UtcNow
        };

        await context.Set<Util.CacheRecord>().AddAsync(record);
        await context.SaveChangesAsync();
    }

    public async Task<SerializedCache<T>?> Get<T>(string url, TimeSpan? maxAge = null)
    {
        var rawCache = await this.GetPlainCache(url);

        if (rawCache is null)
            return null;

        if (maxAge is not null && DateTime.UtcNow - rawCache.UpdatedAt >= maxAge)
            return null;

        try
        {
            var serialized = JsonSerializer.Deserialize<T>(rawCache.Data, JsonOptions);

            ArgumentNullException.ThrowIfNull(serialized);

            return new SerializedCache<T>(rawCache, serialized);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Cache Deserialization Error ({url}): {ex.Message}");

            // Unreadable, e.g. written before a field was added: let Save replace it at once.
            rawCache.UpdatedAt = DateTime.UnixEpoch;
            return null;
        }
    }


    public Task<Util.Cache> Save<T>(string url, T data, TimeSpan? validDuration = null) where T : ICacheable =>
        Store(url, JsonSerializer.Serialize(data, JsonOptions), validDuration);

    public Task<Util.Cache> Save<T>(string url, List<T> data, TimeSpan? validDuration = null) where T : ICacheable =>
        Store(url, JsonSerializer.Serialize(data, JsonOptions), validDuration);

    private async Task<Util.Cache> Store(string url, string data, TimeSpan? validDuration)
    {
        var now = DateTime.UtcNow;
        var cache = await context.Caches.FirstOrDefaultAsync(c => c.Url == url);

        if (cache is null)
        {
            cache = new Util.Cache { Url = url, Data = data, CreatedAt = now, UpdatedAt = now, Records = [] };
            // Get found nothing to record the first visit on.
            cache.Records.Add(new Util.CacheRecord { Cache = cache, FetchedAt = now });
            await context.Caches.AddAsync(cache);
        }
        else
        {
            if (now - cache.UpdatedAt < (validDuration ?? DefaultLifetime)) return cache;

            cache.Data = data;
            cache.UpdatedAt = now;
        }

        await context.SaveChangesAsync();
        return cache;
    }
}

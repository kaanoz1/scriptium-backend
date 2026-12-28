using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ScriptiumBackend.Classes;
using ScriptiumBackend.Interfaces;
using ScriptiumBackend.Model.Util;

namespace ScriptiumBackend.Services.ServiceInterfaces;

public interface ICacheService
{
    Task<string?> GetPlain(string url);


    Task<Cache?> GetPlainCache(string url);


    /// <summary>Returns null when the entry is missing or older than <paramref name="maxAge"/>, ten days by default.</summary>
    Task<SerializedCache<T>?> Get<T>(string url, TimeSpan? maxAge = null); // where T : ICacheable; # Will be fixed


    Task<Cache> Save<T>(string url, T data, TimeSpan? validDuration = null)
        where T : ICacheable;

    Task<Cache> Save<T>(string url, List<T> data, TimeSpan? validDuration = null)
        where T : ICacheable;
}
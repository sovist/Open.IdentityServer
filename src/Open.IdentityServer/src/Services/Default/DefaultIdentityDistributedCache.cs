// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;

namespace Open.IdentityServer.Services.Default;

/// <summary>
/// Default identity distributed cache: passes every call to the registered <see cref="IDistributedCache"/>.
/// </summary>
public class DefaultIdentityDistributedCache : IIdentityDistributedCache
{
    private readonly IDistributedCache _inner;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultIdentityDistributedCache"/> class.
    /// </summary>
    /// <param name="distributedCache">The distributed cache that stores the entries.</param>
    public DefaultIdentityDistributedCache(IDistributedCache distributedCache)
    {
        _inner = distributedCache;
    }

    /// <summary>
    /// Maps the key IdentityServer uses to the key the entry is stored under.
    /// </summary>
    /// <param name="key">The key IdentityServer uses.</param>
    /// <returns>The key the entry is stored under. The same key by default.</returns>
    protected virtual string GetKey(string key)
    {
        return key;
    }

    /// <inheritdoc/>
    public byte[] Get(string key)
    {
        return _inner.Get(GetKey(key));
    }

    /// <inheritdoc/>
    public Task<byte[]> GetAsync(string key, CancellationToken token = default)
    {
        return _inner.GetAsync(GetKey(key), token);
    }

    /// <inheritdoc/>
    public void Refresh(string key)
    {
        _inner.Refresh(GetKey(key));
    }

    /// <inheritdoc/>
    public Task RefreshAsync(string key, CancellationToken token = default)
    {
        return _inner.RefreshAsync(GetKey(key), token);
    }

    /// <inheritdoc/>
    public void Remove(string key)
    {
        _inner.Remove(GetKey(key));
    }

    /// <inheritdoc/>
    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        return _inner.RemoveAsync(GetKey(key), token);
    }

    /// <inheritdoc/>
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        _inner.Set(GetKey(key), value, options);
    }

    /// <inheritdoc/>
    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        return _inner.SetAsync(GetKey(key), value, options, token);
    }
}
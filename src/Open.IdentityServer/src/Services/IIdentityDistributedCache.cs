// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using Microsoft.Extensions.Caching.Distributed;

namespace Open.IdentityServer.Services;

/// <summary>
/// The distributed cache IdentityServer keeps its own entries in.
/// By default they go to the registered <see cref="IDistributedCache"/>; replace it to store them elsewhere or under other keys.
/// </summary>
public interface IIdentityDistributedCache : IDistributedCache
{
}
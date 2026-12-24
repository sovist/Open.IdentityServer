// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Threading.Tasks;
using Open.IdentityServer.Models;

namespace Open.IdentityServer.Validation;

/// <summary>
/// Default authorize scope provider: no client has a default scope, so an authorize request without one is refused
/// </summary>
internal class DefaultAuthorizeDefaultScopeProvider : IAuthorizeDefaultScopeProvider
{
    /// <inheritdoc/>
    public Task<string> GetDefaultScopeAsync(Client client)
    {
        return Task.FromResult<string>(null);
    }
}
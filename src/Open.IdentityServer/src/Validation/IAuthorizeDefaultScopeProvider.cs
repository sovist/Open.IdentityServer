// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Threading.Tasks;
using Open.IdentityServer.Models;

namespace Open.IdentityServer.Validation;

/// <summary>
/// Provides the scope an authorize request is validated with when the client sends none
/// </summary>
public interface IAuthorizeDefaultScopeProvider
{
    /// <summary>
    /// Returns the space-separated scope the client's authorize request without a scope is validated with.
    /// The scope is validated as if the client had sent it.
    /// </summary>
    /// <param name="client">The client of the authorize request.</param>
    /// <returns>The default scope, or null or empty when the client has none and the request stays refused.</returns>
    Task<string> GetDefaultScopeAsync(Client client);
}
# Fork.Open.IdentityServer

A build of [Open.IdentityServer](https://github.com/RockSolidKnowledge/Open.IdentityServer), the OpenID Connect and OAuth 2.0 framework for ASP.NET Core, published from the fork [sovist/Open.IdentityServer](https://github.com/sovist/Open.IdentityServer). It adds a few extension points upstream doesn't have.

- **Same assemblies and namespaces** as upstream (`using Open.IdentityServer;`): switching between a package and its upstream counterpart changes only the package reference. Don't reference both in one application.
- **Same behavior by default**, apart from the check session fix below. Each extension point does nothing until you use it.
- **Five packages**, always used at the same version: `Fork.Open.IdentityServer`, `.Storage`, `.EntityFramework`, `.EntityFramework.Storage` and `.AspNetIdentity`.
- **.NET 10 and .NET 11**: each package holds a build for both, and NuGet picks the one that matches your application. Upstream's packages are built for .NET 10 only.
- **Versions** follow upstream's: `3.1.7` is upstream 3.1.7 plus the changes below. `3.1.7-preview.N` was built before upstream released 3.1.7.

## What differs from upstream

| Change | Use it to |
|---|---|
| `AuthenticationOptions.CheckSessionCookieName` is virtual | choose the cookie name per request, for example per tenant |
| `InteractionResponse.GetInteractionResult` is virtual | return your own result from the authorize endpoint |
| `IIdentityDistributedCache` and `DefaultIdentityDistributedCache` | store IdentityServer's cache entries under other keys, for example with a prefix |
| `IAuthorizeDefaultScopeProvider` and `AddAuthorizeDefaultScopeProvider<T>()` | supply the scope of an authorize request that sends none |
| Check session endpoint fix | nothing to set up: with several cookie names in use, simultaneous requests no longer get each other's name |

`DefaultReplayCache`, `DistributedDeviceFlowThrottlingService` and `DistributedCacheAuthorizationParametersMessageStore` take `IIdentityDistributedCache` in their constructors instead of `IDistributedCache`. That matters only to code that creates or derives from them.

Usage and documentation: see [upstream](https://github.com/RockSolidKnowledge/Open.IdentityServer). Problems specific to this build: [the fork's issues](https://github.com/sovist/Open.IdentityServer/issues).

Not affiliated with or endorsed by Rock Solid Knowledge or the original IdentityServer4 authors. Apache 2.0 license, as upstream.

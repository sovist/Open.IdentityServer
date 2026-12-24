// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using IdentityServer.UnitTests.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Open.IdentityServer.Infrastructure;
using Open.IdentityServer.Models;
using Open.IdentityServer.Services;
using Open.IdentityServer.Services.Default;
using Open.IdentityServer.Stores;
using Open.IdentityServer.Stores.Default;
using Xunit;

namespace Open.IdentityServer.UnitTests.Services.Default;

public sealed class DefaultIdentityDistributedCacheTests : IDisposable
{
    private readonly MockDistributedCache _inner = new();
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    private IIdentityDistributedCache Service => Resolve<IIdentityDistributedCache>();
    private IReplayCache ReplayCache => Resolve<IReplayCache>();
    private IDeviceFlowThrottlingService DeviceFlowThrottling => Resolve<IDeviceFlowThrottlingService>();
    private IAuthorizationParametersMessageStore AuthorizationParametersStore => Resolve<IAuthorizationParametersMessageStore>();

    private DistributedCacheStateDataFormatter StateDataFormatter => new(
        new HttpContextAccessor { HttpContext = new DefaultHttpContext { RequestServices = _scope.ServiceProvider } }, "scheme");

    public DefaultIdentityDistributedCacheTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDistributedCache>(_inner);
        services.AddTransient<IIdentityDistributedCache, PrefixedCache>();
        services.AddTransient<IAuthorizationParametersMessageStore, DistributedCacheAuthorizationParametersMessageStore>();
        services.AddIdentityServer().AddInMemoryClients([]).AddJwtBearerClientAuthentication();

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
    }

    [Fact]
    public void IIdentityDistributedCache_Set_ShouldStoreEntryUnderMappedKey_When_GetKeyIsOverridden()
    {
        // Arrange
        var options = new DistributedCacheEntryOptions();

        // Act
        Service.Set("key", [1], options);

        // Assert
        _inner.Entries.Keys.Should().Equal("prefix:key");
        Service.Get("key").Should().Equal(1);
    }

    [Fact]
    public async Task IIdentityDistributedCache_SetAsync_ShouldStoreEntryUnderMappedKey_When_GetKeyIsOverridden()
    {
        // Arrange
        var options = new DistributedCacheEntryOptions();

        // Act
        await Service.SetAsync("key", [1], options);

        // Assert
        _inner.Entries.Keys.Should().Equal("prefix:key");

        var value = await Service.GetAsync("key");
        value.Should().Equal(1);
    }

    [Fact]
    public void IIdentityDistributedCache_Remove_ShouldRemoveEntryUnderMappedKey_When_GetKeyIsOverridden()
    {
        // Arrange
        _inner.Entries["prefix:key"] = [1];

        // Act
        Service.Remove("key");

        // Assert
        _inner.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task IIdentityDistributedCache_RemoveAsync_ShouldRemoveEntryUnderMappedKey_When_GetKeyIsOverridden()
    {
        // Arrange
        _inner.Entries["prefix:key"] = [1];

        // Act
        await Service.RemoveAsync("key");

        // Assert
        _inner.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task IIdentityDistributedCache_Refresh_ShouldRefreshEntryUnderMappedKey_When_GetKeyIsOverridden()
    {
        // Arrange
        var inner = new Mock<IDistributedCache>();
        var service = new PrefixedCache(inner.Object);

        // Act
        service.Refresh("sync");
        await service.RefreshAsync("async");

        // Assert
        inner.Verify(_ => _.Refresh("prefix:sync"), Times.Once);
        inner.Verify(_ => _.RefreshAsync("prefix:async", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void IIdentityDistributedCache_Set_ShouldKeepKey_When_GetKeyIsNotOverridden()
    {
        // Arrange
        var service = new DefaultIdentityDistributedCache(_inner);

        // Act
        service.Set("key", [1], new DistributedCacheEntryOptions());

        // Assert
        _inner.Entries.Keys.Should().Equal("key");
    }

    [Fact]
    public void IIdentityDistributedCache_ShouldBeDefault_When_OnlyOidcStateDataFormatterCacheIsAdded()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDistributedCache>(_inner);
        services.AddOidcStateDataFormatterCache();

        using var provider = services.BuildServiceProvider();

        // Act
        var cache = provider.GetRequiredService<IIdentityDistributedCache>();

        // Assert
        cache.Should().BeOfType<DefaultIdentityDistributedCache>();
    }

    [Fact]
    public async Task IReplayCache_Add_ShouldUseReplacedCache()
    {
        // Arrange
        var expiration = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        await ReplayCache.AddAsync("purpose", "handle", expiration);

        // Assert
        ShouldHaveStoredOneEntryUnderMappedKey();
    }

    [Fact]
    public async Task IDeviceFlowThrottlingService_ShouldSlowDown_ShouldUseReplacedCache()
    {
        // Arrange
        var deviceCode = new DeviceCode { Lifetime = 300 };

        // Act
        await DeviceFlowThrottling.ShouldSlowDown("code", deviceCode);

        // Assert
        ShouldHaveStoredOneEntryUnderMappedKey();
    }

    [Fact]
    public async Task IAuthorizationParametersMessageStore_Write_ShouldUseReplacedCache()
    {
        // Arrange
        var message = new Message<IDictionary<string, string[]>>(new Dictionary<string, string[]>());

        // Act
        await AuthorizationParametersStore.WriteAsync(message);

        // Assert
        ShouldHaveStoredOneEntryUnderMappedKey();
    }

    [Fact]
    public void DistributedCacheStateDataFormatter_Protect_ShouldUseReplacedCache()
    {
        // Arrange
        var properties = new AuthenticationProperties(new Dictionary<string, string> { ["key"] = "value" });

        // Act
        var state = StateDataFormatter.Protect(properties);

        // Assert
        ShouldHaveStoredOneEntryUnderMappedKey();
        StateDataFormatter.Unprotect(state).Items["key"].Should().Be("value");
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }

    private T Resolve<T>()
    {
        return _scope.ServiceProvider.GetRequiredService<T>();
    }

    private void ShouldHaveStoredOneEntryUnderMappedKey()
    {
        _inner.Entries.Keys.Should().ContainSingle().Which.Should().StartWith("prefix:");
    }

    private class PrefixedCache : DefaultIdentityDistributedCache
    {
        public PrefixedCache(IDistributedCache distributedCache)
            : base(distributedCache)
        {
        }

        protected override string GetKey(string key)
        {
            return $"prefix:{key}";
        }
    }
}
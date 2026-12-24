// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using System.Collections.Specialized;
using System.Threading.Tasks;
using AwesomeAssertions;
using Open.IdentityServer.UnitTests.Validation.Setup;
using Open.IdentityServer.Models;
using Open.IdentityServer.Validation;
using Xunit;

namespace Open.IdentityServer.UnitTests.Validation.AuthorizeRequest_Validation
{
    public class Authorize_ProtocolValidation_DefaultScope
    {
        private const string Category = "AuthorizeRequest Protocol Validation";

        private StubAuthorizeDefaultScopeProvider _stubDefaultScopeProvider = new StubAuthorizeDefaultScopeProvider();
        private AuthorizeRequestValidator _subject;

        public Authorize_ProtocolValidation_DefaultScope()
        {
            _subject = Factory.CreateAuthorizeRequestValidator(defaultScopeProvider: _stubDefaultScopeProvider);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [Trait("Category", Category)]
        public async Task IAuthorizeRequestValidator_Validate_ShouldUseDefaultScope_When_ScopeIsMissingOrEmpty(string scope)
        {
            // Arrange
            _stubDefaultScopeProvider.DefaultScope = "openid resource";

            var parameters = CreateCodeClientParameters(scope);

            // Act
            var result = await _subject.ValidateAsync(parameters);

            // Assert
            result.IsError.Should().BeFalse();
            result.ValidatedRequest.RequestedScopes.Should().BeEquivalentTo("openid", "resource");
            result.ValidatedRequest.Raw[OidcConstants.AuthorizeRequest.Scope].Should().Be("openid resource");
            _stubDefaultScopeProvider.Client.ClientId.Should().Be("codeclient");
        }

        [Fact]
        [Trait("Category", Category)]
        public async Task IAuthorizeRequestValidator_Validate_ShouldFailWithInvalidScope_When_DefaultScopeIsNotAllowed()
        {
            // Arrange
            // codeclient doesn't allow offline access
            _stubDefaultScopeProvider.DefaultScope = "openid offline_access";

            var parameters = CreateCodeClientParameters(scope: null);

            // Act
            var result = await _subject.ValidateAsync(parameters);

            // Assert
            result.IsError.Should().BeTrue();
            result.Error.Should().Be(OidcConstants.AuthorizeErrors.InvalidScope);
        }

        [Fact]
        [Trait("Category", Category)]
        public async Task IAuthorizeRequestValidator_Validate_ShouldNotAskProvider_When_ScopeIsSent()
        {
            // Arrange
            _stubDefaultScopeProvider.DefaultScope = "openid resource";

            var parameters = CreateCodeClientParameters(scope: "openid");

            // Act
            var result = await _subject.ValidateAsync(parameters);

            // Assert
            result.IsError.Should().BeFalse();
            result.ValidatedRequest.RequestedScopes.Should().BeEquivalentTo("openid");
            _stubDefaultScopeProvider.WasCalled.Should().BeFalse();
        }

        private static NameValueCollection CreateCodeClientParameters(string scope)
        {
            var parameters = new NameValueCollection();
            parameters.Add(OidcConstants.AuthorizeRequest.ClientId, "codeclient");
            parameters.Add(OidcConstants.AuthorizeRequest.RedirectUri, "https://server/cb");
            parameters.Add(OidcConstants.AuthorizeRequest.ResponseType, OidcConstants.ResponseTypes.Code);

            if (scope != null)
            {
                parameters.Add(OidcConstants.AuthorizeRequest.Scope, scope);
            }

            return parameters;
        }
    }

    public class StubAuthorizeDefaultScopeProvider : IAuthorizeDefaultScopeProvider
    {
        public string DefaultScope { get; set; }
        public Client Client { get; private set; }
        public bool WasCalled => Client != null;

        public Task<string> GetDefaultScopeAsync(Client client)
        {
            Client = client;
            return Task.FromResult(DefaultScope);
        }
    }
}
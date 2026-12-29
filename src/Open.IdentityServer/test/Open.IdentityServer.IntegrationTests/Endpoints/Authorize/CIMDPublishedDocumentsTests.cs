// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using IdentityServer.IntegrationTests.Common;
using Microsoft.Extensions.DependencyInjection;
using Open.IdentityServer.Models;
using Open.IdentityServer.Stores;
using Open.IdentityServer.Test;
using Xunit;

namespace Open.IdentityServer.IntegrationTests.Endpoints.Authorize;

/// <summary>
/// Runs the metadata documents that real clients publish through an authorize request.
/// Only the network is replaced: the store, the loader, the mapper and the typed HttpClient are the registered ones.
/// </summary>
public class CIMDPublishedDocumentsTests
{
    private const string Category = "Authorize endpoint";

    private const string CodeIssued = "code issued";
    private const string ErrorPage = "error page";

    // The documents as served on 2026-12-29
    private const string ClaudeUrl = "https://claude.ai/oauth/mcp-oauth-client-metadata";
    private const string ClaudeRedirectUri = "https://claude.ai/api/mcp/auth_callback";
    private const string Claude = """
        {
          "client_id": "https://claude.ai/oauth/mcp-oauth-client-metadata",
          "client_name": "Claude",
          "client_uri": "https://claude.ai",
          "redirect_uris": [
            "https://claude.ai/api/mcp/auth_callback"
          ],
          "grant_types": [
            "authorization_code",
            "refresh_token",
            "urn:ietf:params:oauth:grant-type:jwt-bearer"
          ],
          "response_types": [
            "code"
          ],
          "token_endpoint_auth_method": "none"
        }
        """;

    private const string ClaudeCodeUrl = "https://claude.ai/oauth/claude-code-client-metadata";
    private const string ClaudeCode = """
        {
          "client_id": "https://claude.ai/oauth/claude-code-client-metadata",
          "client_name": "Claude Code",
          "client_uri": "https://claude.ai",
          "redirect_uris": [
            "http://localhost/callback",
            "http://127.0.0.1/callback"
          ],
          "grant_types": [
            "authorization_code",
            "refresh_token"
          ],
          "response_types": [
            "code"
          ],
          "application_type": "native",
          "token_endpoint_auth_method": "none"
        }
        """;

    private const string VsCodeUrl = "https://vscode.dev/oauth/client-metadata.json";
    private const string VsCodeRedirectUri = "http://127.0.0.1:33418/";
    private const string VsCode = """
        {
          "client_name": "Visual Studio Code",
          "logo_uri": "https://code.visualstudio.com/assets/branding/code-stable.png",
          "grant_types": [
            "authorization_code",
            "refresh_token",
            "urn:ietf:params:oauth:grant-type:device_code"
          ],
          "response_types": [
            "code"
          ],
          "token_endpoint_auth_method": "none",
          "application_type": "native",
          "client_id": "https://vscode.dev/oauth/client-metadata.json",
          "client_uri": "https://vscode.dev/product",
          "redirect_uris": [
            "http://127.0.0.1:33418/",
            "https://vscode.dev/redirect"
          ]
        }
        """;

    private const string ChatGptUrl = "https://chatgpt.com/oauth/client.json";
    private const string ChatGptRedirectUri = "https://chatgpt.com/connector_platform_oauth_redirect";
    private const string ChatGpt = """
        {
          "client_id": "https://chatgpt.com/oauth/client.json",
          "client_uri": "https://chatgpt.com/",
          "client_ip_ranges_uri": "https://openai.com/chatgpt-connectors-oauth.json",
          "redirect_uris": [
            "https://chatgpt.com/connector_platform_oauth_redirect"
          ],
          "client_name": "ChatGPT",
          "logo_uri": "https://persistent.oaistatic.com/sonic/misc/openai-logo.png",
          "token_endpoint_auth_method": "private_key_jwt",
          "token_endpoint_auth_methods_supported": [
            "none",
            "private_key_jwt"
          ],
          "grant_types": [
            "authorization_code",
            "refresh_token",
            "urn:ietf:params:oauth:grant-type:jwt-bearer"
          ],
          "response_types": [
            "code"
          ],
          "token_endpoint_auth_signing_alg": "RS256",
          "jwks_uri": "https://chatgpt.com/oauth/jwks.json"
        }
        """;

    [Theory]
    [Trait("Category", Category)]
    [InlineData(ClaudeUrl, Claude, ClaudeRedirectUri)]
    [InlineData(VsCodeUrl, VsCode, VsCodeRedirectUri)]
    [InlineData(ClaudeCodeUrl, ClaudeCode, "http://localhost/callback")]
    [InlineData(ChatGptUrl, ChatGpt, ChatGptRedirectUri)]
    public async Task authorize_with_published_document_should_issue_code(string clientId, string document, string redirectUri)
    {
        var pipeline = CreatePipeline(Serve(document));

        var outcome = await AuthorizeAsync(pipeline, clientId, redirectUri);

        outcome.Should().Be(CodeIssued);
    }

    // The same documents with only the suspected field changed
    [Theory]
    [Trait("Category", Category)]
    [InlineData(ClaudeUrl, Claude, ClaudeRedirectUri)]
    [InlineData(VsCodeUrl, VsCode, VsCodeRedirectUri)]
    [InlineData(ClaudeCodeUrl, ClaudeCode, "http://localhost/callback")]
    public async Task authorize_with_scope_added_to_published_document_should_issue_code(string clientId, string document, string redirectUri)
    {
        var pipeline = CreatePipeline(Serve(AddScope(document)));

        var outcome = await AuthorizeAsync(pipeline, clientId, redirectUri);

        outcome.Should().Be(CodeIssued);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task authorize_with_scope_added_and_no_client_authentication_in_chatgpt_document_should_issue_code()
    {
        var document = SetAuthMethod(AddScope(ChatGpt), "private_key_jwt", "none");
        var pipeline = CreatePipeline(Serve(document));

        var outcome = await AuthorizeAsync(pipeline, ChatGptUrl, ChatGptRedirectUri);

        outcome.Should().Be(CodeIssued);
    }

    [Theory]
    [Trait("Category", Category)]
    [InlineData("http://localhost:51234/callback", false)]
    [InlineData("http://127.0.0.1:51234/callback", false)]
    [InlineData("http://127.0.0.1:51234/callback", true)]
    public async Task authorize_with_any_port_on_loopback_redirect_uri_should_issue_code(string redirectUri, bool useAppAuthValidator)
    {
        // With a scope, so that only the redirect URI can fail
        var pipeline = CreatePipeline(Serve(AddScope(ClaudeCode)), useAppAuthValidator: useAppAuthValidator);

        var outcome = await AuthorizeAsync(pipeline, ClaudeCodeUrl, redirectUri);

        outcome.Should().Be(CodeIssued);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task authorize_when_document_request_times_out_should_show_error_page()
    {
        var handler = new DocumentHandler(async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var pipeline = CreatePipeline(handler, client => client.Timeout = TimeSpan.FromMilliseconds(100));

        var outcome = await AuthorizeAsync(pipeline, ClaudeUrl, ClaudeRedirectUri);

        outcome.Should().StartWith(ErrorPage);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task concurrent_lookups_of_same_document_should_request_it_once()
    {
        var release = new TaskCompletionSource();
        var handler = new DocumentHandler(async _ =>
        {
            await release.Task;
            return CreateResponse(AddScope(Claude));
        });
        var pipeline = CreatePipeline(handler);
        using var firstScope = pipeline.Server!.Services.CreateScope();
        using var secondScope = pipeline.Server.Services.CreateScope();

        // Each lookup runs up to the handler's wait before it returns, so both are in flight at the release
        var first = firstScope.ServiceProvider.GetRequiredService<IClientStore>().FindClientByIdAsync(ClaudeUrl);
        var second = secondScope.ServiceProvider.GetRequiredService<IClientStore>().FindClientByIdAsync(ClaudeUrl);
        release.SetResult();
        await Task.WhenAll(first, second);

        handler.RequestCount.Should().Be(1);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task authorize_when_client_requires_secret_but_has_none_should_show_error_page_for_configured_and_cimd_client()
    {
        var pipeline = CreatePipeline(Serve(SetAuthMethod(AddScope(Claude), "none", "client_secret_basic")));

        var configuredClientOutcome = await AuthorizeAsync(pipeline, "configured_client", "https://localhost/callback");
        var cimdClientOutcome = await AuthorizeAsync(pipeline, ClaudeUrl, ClaudeRedirectUri);

        configuredClientOutcome.Should().StartWith(ErrorPage);
        cimdClientOutcome.Should().StartWith(ErrorPage);
    }

    private static IdentityServerPipeline CreatePipeline(
        HttpMessageHandler documentHandler,
        Action<HttpClient>? configureClient = null,
        bool useAppAuthValidator = false)
    {
        var pipeline = new IdentityServerPipeline();
        pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });
        pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        pipeline.ApiScopes.Add(new ApiScope("api1"));
        pipeline.Clients.Add(new Client
        {
            ClientId = "configured_client",
            AllowedGrantTypes = GrantTypes.Code,
            RedirectUris = ["https://localhost/callback"],
            AllowedScopes = ["openid", "api1"],
            RequireClientSecret = true
        });

        pipeline.Initialize(services =>
        {
            var builder = services
                .AddIdentityServerBuilder()
                .AddClientInitiatedMetadataDocumentStore(configureClient)
                .AddSimpleClientInitiatedMetadataDocumentReferenceTrustValidator(options =>
                    options.MatchingUris = ["https://claude.ai/", "https://vscode.dev/", "https://chatgpt.com/"]);

            if (useAppAuthValidator)
            {
                builder.AddAppAuthRedirectUriValidator();
            }

            services.AddHttpClient(nameof(IClientMetadataDocumentClient))
                .ConfigurePrimaryHttpMessageHandler(() => documentHandler);
        });

        return pipeline;
    }

    private static async Task<string> AuthorizeAsync(IdentityServerPipeline pipeline, string clientId, string redirectUri)
    {
        await pipeline.LoginAsync("bob");
        pipeline.BrowserClient!.AllowAutoRedirect = false;

        var url = pipeline.CreateAuthorizeUrl(
            clientId: clientId,
            responseType: "code",
            scope: "openid api1",
            redirectUri: redirectUri,
            state: "123_state",
            nonce: "123_nonce",
            codeChallenge: "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM",
            codeChallengeMethod: "S256");

        var response = await pipeline.BrowserClient.GetAsync(url, TestContext.Current.CancellationToken);
        var location = response.Headers.Location?.ToString() ?? string.Empty;

        if (location.StartsWith(IdentityServerPipeline.ErrorPage))
        {
            await pipeline.BrowserClient.GetAsync(location, TestContext.Current.CancellationToken);
            return $"{ErrorPage}: {pipeline.ErrorMessage?.Error}, {pipeline.ErrorMessage?.ErrorDescription}";
        }

        return location.StartsWith(redirectUri) && location.Contains("code=")
            ? CodeIssued
            : $"{(int)response.StatusCode} {location}";
    }

    private static string AddScope(string document) => document.Insert(1, "\"scope\": \"openid api1\",");

    private static string SetAuthMethod(string document, string from, string to) =>
        document.Replace($"\"token_endpoint_auth_method\": \"{from}\"", $"\"token_endpoint_auth_method\": \"{to}\"");

    private static DocumentHandler Serve(string document) => new(_ => Task.FromResult(CreateResponse(document)));

    private static HttpResponseMessage CreateResponse(string document) =>
        new(HttpStatusCode.OK) { Content = new StringContent(document) };

    private class DocumentHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => _requestCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            return respond(cancellationToken);
        }
    }
}
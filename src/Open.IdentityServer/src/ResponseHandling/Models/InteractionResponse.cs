// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modified by Rock Solid Knowledge Ltd. Copyright in modifications 2026, Rock Solid Knowledge Ltd.
// Modified by Oleksandr Semeniuk, 2026. See FORK.md.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using Open.IdentityServer.Endpoints.Results;
using Open.IdentityServer.Extensions;
using Open.IdentityServer.Hosting;
using Open.IdentityServer.Validation;

namespace Open.IdentityServer.ResponseHandling;

/// <summary>
/// Indicates interaction outcome for user on authorization endpoint.
/// </summary>
public class InteractionResponse
{
    /// <summary>
    /// Gets or sets a value indicating whether the user must login.
    /// </summary>
    /// <value>
    ///   <c>true</c> if this instance is login; otherwise, <c>false</c>.
    /// </value>
    public bool IsLogin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user should create an account.
    /// </summary>
    /// <value>
    ///   <c>true</c> if this instance is create; otherwise, <c>false</c>.
    /// </value>
    public bool IsCreateAccount { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user must consent.
    /// </summary>
    /// <value>
    /// <c>true</c> if this instance is consent; otherwise, <c>false</c>.
    /// </value>
    public bool IsConsent { get; set; }

    /// <summary>
    /// Gets a value indicating whether the result is an error.
    /// </summary>
    /// <value>
    ///   <c>true</c> if this instance is error; otherwise, <c>false</c>.
    /// </value>
    public bool IsError => Error != null;

    /// <summary>
    /// Gets or sets the error.
    /// </summary>
    /// <value>
    /// The error.
    /// </value>
    public string Error { get; set; }

    /// <summary>
    /// Gets or sets the error description.
    /// </summary>
    /// <value>
    /// The error description.
    /// </value>
    public string ErrorDescription { get; set; }

    /// <summary>
    /// Gets a value indicating whether the user must be redirected to a custom page.
    /// </summary>
    /// <value>
    /// <c>true</c> if this instance is redirect; otherwise, <c>false</c>.
    /// </value>
    public bool IsRedirect => RedirectUrl.IsPresent();

    /// <summary>
    /// Gets or sets the URL for the custom page.
    /// </summary>
    /// <value>
    /// The redirect URL.
    /// </value>
    public string RedirectUrl { get; set; }

    /// <summary>
    /// Gets the result that sends the user to the page the interaction needs.
    /// A derived response can override it to return a result of its own.
    /// </summary>
    /// <param name="request">The validated authorize request.</param>
    /// <returns>The endpoint result, or <see langword="null"/> when no interaction is needed and the authorize response can be created.</returns>
    public virtual IEndpointResult GetInteractionResult(ValidatedAuthorizeRequest request)
    {
        if (IsLogin)
        {
            return new LoginPageResult(request);
        }
        if (IsCreateAccount)
        {
            return new CreateAccountPageResult(request);
        }
        if (IsConsent)
        {
            return new ConsentPageResult(request);
        }
        if (IsRedirect)
        {
            return new CustomRedirectResult(request, RedirectUrl);
        }

        return null;
    }
}
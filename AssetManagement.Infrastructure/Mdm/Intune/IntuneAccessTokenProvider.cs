using AssetManagement.Application.Common.Interfaces.Mdm;
using Azure.Core;
using Azure.Identity;
using AssetManagement.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Mdm.Intune;

/// <summary>
/// Acquires app-only Microsoft Graph tokens with the <c>MicrosoftGraphEmail</c> app registration.
/// </summary>
/// <remarks>
/// Registered as a singleton, so the credential caches the token until it expires.
/// </remarks>
internal sealed class IntuneAccessTokenProvider : IIntuneAccessTokenProvider
{
    private readonly Lazy<TokenCredential> _credential;
    private readonly string _scope;

    public IntuneAccessTokenProvider(IOptions<MicrosoftGraphEmailOptions> graphOptions, IOptions<IntuneOptions> options)
    {
        ArgumentNullException.ThrowIfNull(graphOptions);
        ArgumentNullException.ThrowIfNull(options);

        var credentials = graphOptions.Value;

        _credential = new Lazy<TokenCredential>(() =>
            new ClientSecretCredential(credentials.TenantId, credentials.ClientId, credentials.ClientSecret));

        var graphUri = new Uri(options.Value.GraphBaseUrl);
        _scope = $"{graphUri.Scheme}://{graphUri.Authority}/.default";
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var token = await _credential.Value.GetTokenAsync(new TokenRequestContext([_scope]), cancellationToken);

            return token.Token;
        }
        catch (AuthenticationFailedException exception)
        {
            throw new MdmProviderException("Could not acquire a Microsoft Graph token for Intune.", 401, exception);
        }
    }
}

namespace AssetManagement.Infrastructure.Mdm.Intune;

/// <summary>
/// Provides the Microsoft Graph access token for the Intune calls.
/// </summary>
public interface IIntuneAccessTokenProvider
{
    /// <exception cref="AssetManagement.Application.Common.Interfaces.Mdm.MdmProviderException">
    /// The token could not be acquired.
    /// </exception>
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}

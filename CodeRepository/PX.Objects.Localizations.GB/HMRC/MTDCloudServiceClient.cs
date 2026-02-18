using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using IdentityModel;
using IdentityModel.Client;
using Newtonsoft.Json;
using PX.CloudServices;
using PX.CloudServices.Diagnostic;
using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.Localizations.GB.HMRC
{
	// ReSharper disable once InconsistentNaming
	[PXInternalUseOnly]
	#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
	public interface IMTDCloudServiceClient
	{
		Task<Dictionary<string, string>> GetApiUrlsAsync();
		Task<Uri> CreateAuthorizeUrlAsync(string state, string redirectUri);
		Task<TokenResponse> RequestAuthorizationCodeTokenAsync(string code, string redirectUri);
		Task<TokenResponse> RequestRefreshTokenAsync(string refreshToken);
		Task<string> RequestClientCredentialsTokenAsync();
	}
	#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member

	// ReSharper disable once InconsistentNaming
	internal sealed class MTDCloudServiceClient : IMTDCloudServiceClient, ICloudServiceClientWithDiagnostics
	{
		private const string DiscoveryServiceName = "hmrc-making-tax-digital";
		internal const string Description = "HMRC Making Tax Digital";

		private const string Scope = "read:vat write:vat";

		private readonly ICloudServiceClient _cloudServiceClient;

		public MTDCloudServiceClient(ICloudServiceClientFactory cloudServiceClientFactory)
		{
			_cloudServiceClient = cloudServiceClientFactory.CreateClient(typeof(MTDCloudApplicationProcessor), DiscoveryServiceName);
		}

		async Task<Dictionary<string, string>> IMTDCloudServiceClient.GetApiUrlsAsync()
		{
			var baseUrl = await _cloudServiceClient.GetServiceUrlAsync();
			var authorization = await _cloudServiceClient.GetAuthorizationHeaderAsync();
			var result = new Dictionary<string, string>();
			using (var httpClient = _cloudServiceClient.CreateHttpClient())
			{
				httpClient.DefaultRequestHeaders.Authorization = authorization;
				var response = await httpClient.GetAsync(baseUrl);
				if (response.IsSuccessStatusCode
				    && response.Content.Headers.ContentType.ToString().ToLower().Contains("application/json"))
				{
					string urlsStr = await response.Content.ReadAsStringAsync();
					try
					{
						result = JsonConvert.DeserializeObject<Dictionary<string, string>>(urlsStr);
					}
					catch (JsonException e)
					{
						PXTrace.WriteError(e);
					}
				}
				else if (!response.Content.Headers.ContentType.ToString().ToLower().Contains("application/json"))
				{
					throw new PXException(Messages.NonJSONContentType);
				}
			}
			return result;
		}

		async Task<Uri> IMTDCloudServiceClient.CreateAuthorizeUrlAsync(string state, string redirectUri)
		{
			using (var httpClient = _cloudServiceClient.CreateHttpClient())
			{
				var baseUrl = await _cloudServiceClient.GetServiceUrlAsync();
				var authorization = await _cloudServiceClient.GetAuthorizationHeaderAsync();
				var tokenRefreshed = false;

				while (true)
				{
					var serviceResponse = await httpClient.SendAsync(new HttpRequestMessage
					{
						Method = HttpMethod.Get,
						RequestUri = new Uri(new RequestUrl(new Uri(baseUrl, "oauth2/authorize").ToString())
							.CreateAuthorizeUrl(
								clientId: null, //doesn't matter
								responseType: OidcConstants.ResponseTypes.Code,
								scope: Scope,
								redirectUri: redirectUri,
								state: state
							)),
						Headers = { Authorization = authorization },
					});

					switch (serviceResponse.StatusCode)
					{
						case HttpStatusCode.Redirect:
							return new Uri(serviceResponse.Headers.Location.ToString());
						case HttpStatusCode.Unauthorized:
						case HttpStatusCode.Forbidden:
							if (tokenRefreshed)
								// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [UK functionality, no need to localize]
								throw new PXException($"{serviceResponse.StatusCode} while trying to get service url even after refreshing token");

							authorization = await _cloudServiceClient.GetFreshAuthorizationHeaderAsync(serviceResponse);
							tokenRefreshed = true;
							continue;
						default:
							var response = await serviceResponse.Content.ReadAsStringAsync();
							throw new InvalidOperationException($"Unexpected status code {serviceResponse.StatusCode}, Content: {response}");
					}
				}
			}
		}

		async Task<TokenResponse> IMTDCloudServiceClient.RequestAuthorizationCodeTokenAsync(string code, string redirectUri)
		{
			var baseUrl = await _cloudServiceClient.GetServiceUrlAsync();
			var authorization = await _cloudServiceClient.GetAuthorizationHeaderAsync();
			using (var httpClient = _cloudServiceClient.CreateHttpClient())
			{
				return await httpClient.RequestAuthorizationCodeTokenAsync(
					new AuthorizationCodeTokenRequest
					{
						Address = new Uri(baseUrl, "oauth2/token").ToString(),
						Code = code,
						RedirectUri = redirectUri,
						Headers = { Authorization = authorization },
					});
			}
		}

		async Task<TokenResponse> IMTDCloudServiceClient.RequestRefreshTokenAsync(string refreshToken)
		{
			var baseUrl = await _cloudServiceClient.GetServiceUrlAsync();
			var authorization = await _cloudServiceClient.GetAuthorizationHeaderAsync();
			using (var httpClient = _cloudServiceClient.CreateHttpClient())
			{
				return await httpClient.RequestRefreshTokenAsync(new RefreshTokenRequest
				{
					Address = new Uri(baseUrl, "oauth2/token").ToString(),
					RefreshToken = refreshToken,
					Headers = { Authorization = authorization },
				});
			}
		}

		async Task<string> IMTDCloudServiceClient.RequestClientCredentialsTokenAsync()
		{
			try
			{
				var baseUrl = await _cloudServiceClient.GetServiceUrlAsync();
				var authorization = await _cloudServiceClient.GetAuthorizationHeaderAsync();
				using (var httpClient = _cloudServiceClient.CreateHttpClient())
				{
					var tokenResult = await httpClient.RequestClientCredentialsTokenAsync(
						new ClientCredentialsTokenRequest
						{
							Address = new Uri(baseUrl, "oauth2/token").ToString(),
							Headers = { Authorization = authorization },
						}
					);
					if (tokenResult.IsError)
						// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [legacy code]
						// Acuminator disable once PX1051 NonLocalizableString [legacy code]
						throw new PXException(tokenResult.Error);
					return tokenResult.AccessToken;
				}
			}
			catch
			{
				throw new PXException(Messages.UnretrievableToken);
			}
		}

		#region ICloudServiceClientWithDiagnostics
		string ICloudServiceClientWithDiagnostics.ServiceName => DiscoveryServiceName;
		string ICloudServiceClientWithDiagnostics.Description => Description;
		bool ICloudServiceClientWithDiagnostics.IsActive => PXAccess.FeatureInstalled<FeaturesSet.uKLocalization>();
		string ICloudServiceClientWithDiagnostics.HowToActivate => PXMessages.LocalizeFormatNoPrefix(Messages.HowToEnableService, CS.Messages.UKLocalizationFeatureName);
		Task<IEnumerable<(bool Success, string Message)>> ICloudServiceClientWithDiagnostics.TestAsync() =>	Task.FromResult(Enumerable.Empty<(bool, string)>());
		#endregion
	}
}

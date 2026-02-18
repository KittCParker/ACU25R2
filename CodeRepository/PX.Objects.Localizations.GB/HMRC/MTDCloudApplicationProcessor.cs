using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IdentityModel;
using IdentityModel.Client;
using PX.Api.Services;
using PX.Data;
using PX.OAuthClient.DAC;
using PX.OAuthClient.Handlers;
using PX.OAuthClient.Processors;
using static PX.Data.PXAccess;

namespace PX.Objects.Localizations.GB.HMRC
{
	public class MTDCloudApplicationProcessor : IExternalApplicationProcessor
	{
		private readonly IMTDCloudServiceClient _mtdCloudServiceClient;
		private readonly ICompanyService _companyService;

		public MTDCloudApplicationProcessor(IMTDCloudServiceClient mtdCloudServiceClient, ICompanyService companyService)
		{
			_mtdCloudServiceClient = mtdCloudServiceClient;
			_companyService = companyService;
		}

		public void SignIn(OAuthApplication oAuthApplication, ref OAuthToken token)
		{
			var redirectUri = AuthenticationHandler.ReturnUrl;
			Uri url;

			char StateSeparator = '@';
			string B64UPrefix = "b64u_";
			var loginName = _companyService.IsMultiCompany
				? GetCompanyName()
				: _companyService.GetSingleCompanyLoginName();

			string state = B64UPrefix + Base64Url.Encode(Encoding.UTF8.GetBytes($"{oAuthApplication.ApplicationID}{StateSeparator}{loginName}"));

			try
			{
				url = _mtdCloudServiceClient.CreateAuthorizeUrlAsync(state, redirectUri).Result;
			}
			catch (Exception e)
			{
				string UrlError = e.ToString();
				PXTrace.WriteError(UrlError);
				throw new PXException(Messages.UnretrievableRedirectURL);
			}

			var redirectUrl = url.ToString();

			if (!string.IsNullOrEmpty(redirectUrl))
			{
				throw new PXRedirectToUrlException(redirectUrl, PXBaseRedirectException.WindowMode.InlineWindow,
					"Authenticate");
			}
		}

		public void ProcessAuthorizationCode(string code, OAuthApplication application, OAuthToken token)
		{
			var redirectUri = AuthenticationHandler.ReturnUrl;
			object key = Guid.NewGuid();
			PXLongOperation.StartOperation(key, () =>
				{
					ProcessAuthorizationCodeImpl(code, application, token, redirectUri).Wait();
				}
			);
			PXLongOperation.WaitCompletion(key);
		}

		public void RefreshAccessToken(OAuthToken token, OAuthApplication oAuthApplication)
		{
			object key = Guid.NewGuid();
			PXLongOperation.StartOperation(key, () =>
				{
					RefreshAccessTokenImpl(token, oAuthApplication).Wait();
				}
			);
			PXLongOperation.WaitCompletion(key);
		}

		private async Task ProcessAuthorizationCodeImpl(string code, OAuthApplication application, OAuthToken token,
			string redirectUri)
		{
			var tokenResponse = await _mtdCloudServiceClient.RequestAuthorizationCodeTokenAsync(code, redirectUri);
			FillTokenFromTokenResponse(tokenResponse, token);
		}

		private async Task RefreshAccessTokenImpl(OAuthToken token, OAuthApplication oAuthApplication)
		{
			var tokenResult = await _mtdCloudServiceClient.RequestRefreshTokenAsync(token.RefreshToken);
			FillTokenFromTokenResponse(tokenResult, token);
		}

		private void FillTokenFromTokenResponse(TokenResponse tokenResponse, OAuthToken token)
		{
			token.AccessToken = tokenResponse.AccessToken;
			token.RefreshToken = tokenResponse.RefreshToken;
			token.UtcExpiredOn = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn);
			token.Bearer = string.Empty;
		}

		public string ResourceHtml(OAuthToken token, OAuthResource resource, OAuthApplication application)
		{
			return string.Empty;
		}

		public async Task<IEnumerable<Resource>> GetResources(OAuthToken token, OAuthApplication application)
		{
			return await Task.FromResult(Enumerable.Empty<Resource>());
		}

		public bool IsSignedIn(OAuthApplication application, OAuthToken Token)
		{
			return !string.IsNullOrEmpty(Token?.AccessToken);
		}

		public const string Type = "RCMTD";
		public string TypeCode => Type;
		public string TypeName => MTDCloudServiceClient.Description;
		public bool HasRefreshToken => true;
		public string SignInFailedMessage => "Authentication failed. Sign in to the selected application.";
	}
}

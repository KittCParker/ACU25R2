using IdentityModel.Client;
using PX.Commerce.Amazon.API.Rest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	public interface IAmazonCloudServiceClient
	{
		Task<string> Authorize(AmazonStateParameters cloudServiceParameters);
		Task<ServiceURl> GetServiceUrlAndHeader();
		Task<TokenResponse> ProcessAuthorizationCode(string code, string seller, int? bindingId);
		Task<Token> GetAccessToken(BCBindingAmazon bindingAmazon, CancellationToken cancellationToken = default);
		Task<Uri> RefreshServiceUrlAsync();
		Task<AuthenticationHeaderValue> GetFreshAuthorizationHeaderAsync(HttpResponseMessage HttpResponseMessage);
	}

	public class ServiceURl
	{
		public Uri Uri { get; set; }
		public AuthenticationHeaderValue AuthenticationHeaderValue { get; set; }
	}
}

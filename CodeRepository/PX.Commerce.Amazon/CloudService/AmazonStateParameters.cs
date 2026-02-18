using IdentityModel.Client;
using System;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using PX.Commerce.Amazon.API.Rest;
using PX.Data;

namespace PX.Commerce.Amazon
{
	public class AmazonStateParameters
	{
		private const string Separator = ",";

		public string State { get; }
		public string MarketplaceURL { get; }
		public string RedirectURI { get; }

		public AmazonStateParameters(string bindingID, string marketplaceURL, string companyKey)
		{
			State = string.Join(Separator, bindingID, companyKey);
			MarketplaceURL = marketplaceURL;
			RedirectURI = AmazonAuthenticationHandler.ReturnUrl;
		}

		public static (int, string) GetSplittedState(string authorizeResponseState)
		{
			if (string.IsNullOrWhiteSpace(authorizeResponseState) || !authorizeResponseState.Contains(Separator))
			{
				throw new InvalidOperationException("Wrong state");
			}
			int separatorIndex = authorizeResponseState.IndexOf(Separator);

			string binding = authorizeResponseState.Substring(0, separatorIndex);
			string companyKey = authorizeResponseState.Substring(separatorIndex + 1);

			int bindingID;
			if (!int.TryParse(binding, out bindingID))
			{
				throw new PXException(AmazonMessages.WrongBindingState, binding);
			}

			if (string.IsNullOrWhiteSpace(companyKey))
			{
				throw new PXException(AmazonMessages.WrongBindingCompany, companyKey);
			}

			return (bindingID, companyKey);
		}
	}
}

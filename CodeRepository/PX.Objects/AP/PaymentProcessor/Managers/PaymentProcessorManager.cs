using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

using PX.Api.Webhooks.DAC;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.CR;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;
using PX.SM;

namespace PX.Objects.AP.PaymentProcessor.Managers
{
	[PXInternalUseOnly]
	public abstract class PaymentProcessorManager
	{
		public abstract bool IsCurrencySupported(string currencyId);
		public abstract bool IsCountrySupported(string countryId);
		public abstract Task<ExternalWebhook> SubscribeWebhookAsync(APExternalPaymentProcessor externalPaymentProcessor, WebHook webHook, OrganizationUserData organizationUser);
		public abstract Task<ExternalWebhook> UnsubscribeWebhookAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task<ExternalVendor> CreateVendorAsync(APExternalPaymentProcessor externalPaymentProcessor, Location location, OrganizationUserData organizationUser);
		public abstract Task<ExternalVendor> GetVendorDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorVendor vendor, OrganizationUserData organizationUser);
		public abstract Task<ExternalVendor> UpdateVendorAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorVendor vendor, OrganizationUserData organizationUser);
		public abstract Task<ExternalOrganization> CreateOrganizationAsync(APExternalPaymentProcessor externalPaymentProcessor, Organization organization);
		public abstract Task OnboardOrganizationAsync(APExternalPaymentProcessor externalPaymentProcessor, Organization organization);
		public abstract Task ManageFundingAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData oganizationUser);
		public abstract Task FundingAccountUserVerificationAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData oganizationUser);
		public abstract Task ShowMfaAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser, string initialAction);
		public abstract Task CreateUserAsync(APExternalPaymentProcessor extPaymentProcessor, Organization organization, Users user);
		public abstract Task UpdateUserAsync(APExternalPaymentProcessor extPaymentProcessor, Organization organization, Users user);
		public abstract Task ArchiveUserAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task RestoreUserAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task<IEnumerable<ExternalBankAccountUser>> GetUserBankAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorAccount externalAccount, OrganizationUserData organizationUser);
		public abstract Task RefreshFundingAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task RefreshFundingAccountUsersAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task<MfaResponse> GetSessionDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser);
		public abstract Task<ExternalBankAccount> GetBankAccountDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorAccount externalAccount, OrganizationUserData organizationUser);
		public abstract Task ArchiveBankAccountAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorAccount account, OrganizationUserData organizationUser);
		public abstract Task ArchiveBankAccountUserAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorAccountUser accountUser, OrganizationUserData organizationUser);
		public abstract Task<ExternalPayment> ProcessPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser);
		public abstract Task<ExternalPayment> CancelPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser);
		public abstract Task<ExternalPayment> VoidPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser);
		public abstract Task UpdatePaymentDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser);
		public abstract Task ProcessOnboardResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor);
		public abstract Task ProcessFundingAccountsResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor);
		public abstract Task ProcessUserVerificationResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor);
		public abstract MfaResponse ProcessMfaResponse(string responseStr, APExternalPaymentProcessor externalPaymentProcessor);

		public abstract Task<ExternalPaymentOptions> GetVendorPaymentOptionsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorVendor vendor, OrganizationUserData organizationUser, decimal amount);

		protected virtual APExternalPaymentProcessorMaint GetPaymentProcessorGraph()
		{
			return GetAPExternalPaymentProcessorGraph(null);
		}
		protected virtual APExternalPaymentProcessorMaint GetAPExternalPaymentProcessorGraph(
			APExternalPaymentProcessor externalPaymentProcessor,
			int? organizationID = null)
		{
			var graph = PXGraph.CreateInstance<APExternalPaymentProcessorMaint>();
			if (externalPaymentProcessor?.ExternalPaymentProcessorID != null)
			{
				graph.ExternalPaymentProcessor.Current = SelectFrom<APExternalPaymentProcessor>
					.Where<APExternalPaymentProcessor.externalPaymentProcessorID.IsEqual<@P.AsString>>
					.View.Select(graph, externalPaymentProcessor.ExternalPaymentProcessorID);
			}
			if (organizationID != null)
			{
				graph.PaymentProcessorOrganizations.Current = SelectFrom<APPaymentProcessorOrganization>
					.Where<APPaymentProcessorOrganization.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorOrganization.organizationID.IsEqual<@P.AsInt>>>
					.View.Select(graph, externalPaymentProcessor.ExternalPaymentProcessorID, organizationID);
			}
			return graph;
		}

		public virtual T ParseResponse<T>(string responseStr)
		{
			try
			{
				return JsonSerializer.Deserialize<T>(responseStr);
			}
			catch (Exception ex)
			{
				throw new PXException(CA.Messages.CouldNotParseResponseFromForm, ex);
			}
		}
	}
}

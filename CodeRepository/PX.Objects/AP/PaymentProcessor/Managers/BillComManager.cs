using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using PX.Api.Webhooks.DAC;
using PX.Common;
using PX.Common.Extensions;
using PX.Data;
using PX.Objects.AP.PaymentProcessor.Common;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Descriptor;
using PX.Objects.AP.PaymentProcessor.GraphExtensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.CS.DAC;
using PX.Objects.GL.DAC;
using PX.Objects.PO;
using PX.PaymentProcessor.Common;
using PX.PaymentProcessor.Data;
using PX.SM;

using Partition = PX.PaymentProcessor.BillCom.Partition;

namespace PX.Objects.AP.PaymentProcessor.Managers
{
	internal class BillComManager : PaymentProcessorManager
	{
		private readonly Func<string, IPaymentProcessorClient> _clientFactory;
		private readonly ICurrentUserInformationProvider _currentUserInformationProvider;

		private const string VendorAcctType = "BUSINESS";
		private const string CheckingAcct = "CHECKING";
		private const string SavingAcct = "SAVINGS";
		private const string VoidPaymentReason = "Payment voiding requested by Acumatica user";
		private const string BankAccount = "BANK_ACCOUNT";
		private const string InvoiceNbr = "Invoice Nbr. ";
		private const string ExtInvoiceNbr = "Ext. Invoice Nbr. ";
		private const string PONbr = "PO Nbr. ";
		private const string ExtPONbr = "Ext. PO Nbr. ";
		private const string PrePayNbr = "Prepay. Nbr. ";

		public BillComManager(Func<string, IPaymentProcessorClient> clientFactory, ICurrentUserInformationProvider currentUserInformationProvider)
		{
			_clientFactory = clientFactory;
			_currentUserInformationProvider = currentUserInformationProvider;
		}

		private IPaymentProcessorClient GetClient(APExternalPaymentProcessor externalPaymentProcessor)
			=> _clientFactory(externalPaymentProcessor.IsProduction == true ? Partition.P : Partition.S);

		#region public
		public override bool IsCurrencySupported(string CurrencyID)
		{
			return SupportedCurrencies.IsSupported(CurrencyID);
		}

		public bool IsAdjustmentsCurrencySupported(APPayment payment)
		{
			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();

			foreach (APAdjust adj in graphExt.GetPaymentAdjustments(payment))
			{
				APInvoice bill = APInvoice.PK.Find(apPaymentEntry, adj?.AdjdDocType, adj?.AdjdRefNbr);

				if (bill != null && !SupportedCurrencies.IsSupported(bill.CuryID))
					return false;
			}

			foreach (POAdjust res in graphExt.GetPOAdjustments(payment))
			{
				POOrder order = POOrder.PK.Find(apPaymentEntry, res?.AdjdOrderType, res?.AdjdOrderNbr);

				if (order != null && !SupportedCurrencies.IsSupported(order.CuryID))
					return false;
			}

			return true;
		}

		public override bool IsCountrySupported(string CountryID)
		{
			return SupportedCountries.IsSupported(CountryID);
		}
		
		public override async Task ShowMfaAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser, string action)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);

			var externalUserID = eppUser.ExternalUserID;
			var externalOrganizationID = eppOrganization.ExternalOrganizationID;
			var widgetSessionId = await GetUserSessionIdForWidgetAsync(externalPaymentProcessor, externalOrganizationID, externalUserID);
			var widgetData = new WidgetData()
			{
				SessionId = widgetSessionId,
				ExternalOrganizationId = externalOrganizationID,
				ExternalUserId = externalUserID,
				InitialAction = action
			};
			var formOpts = await GetClient(externalPaymentProcessor).RedirectToMfaProcessWidgetAsync(widgetData);
			throw new PXPluginRedirectException<PXPluginRedirectOptions>(formOpts);
		}

		public override async Task ManageFundingAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationId);
			var extOrganizationId = eppOrganization.ExternalOrganizationID;

			var externalUserId = eppUser.ExternalUserID;
			var widgetSessionId = await GetUserSessionIdForWidgetAsync(externalPaymentProcessor, extOrganizationId, externalUserId);
			var widgetData = new WidgetData()
			{
				SessionId = widgetSessionId,
				ExternalOrganizationId = extOrganizationId,
				ExternalUserId = eppUser.ExternalUserID,
			};
			var formOpts = await GetClient(externalPaymentProcessor).RedirectToFundingWidgetAsync(widgetData);
			throw new PXPluginRedirectException<PXPluginRedirectOptions>(formOpts);
		}

		public override async Task FundingAccountUserVerificationAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser)
		{
			int organizationId = (int)organizationUser.OrganizationId;
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationId);
			string extOrganizationId = eppOrganization.ExternalOrganizationID;

			string externalUserId = eppUser.ExternalUserID;
			string widgetSessionId = await GetUserSessionIdForWidgetAsync(externalPaymentProcessor, extOrganizationId, externalUserId);
			WidgetData widgetData = new WidgetData()
			{
				SessionId = widgetSessionId,
				ExternalOrganizationId = extOrganizationId,
				ExternalUserId = eppUser.ExternalUserID,
			};
			var formOpts = await GetClient(externalPaymentProcessor).RedirectToUserVerificationWidgetAsync(widgetData);
			throw new PXPluginRedirectException<PXPluginRedirectOptions>(formOpts);
		}

		public override async Task OnboardOrganizationAsync(APExternalPaymentProcessor externalPaymentProcessor, Organization organization)
		{
			if (organization == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organization.OrganizationID);
			var eppOrganization = APPaymentProcessorOrganization.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, organization.OrganizationID);
			if (eppOrganization == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			if (eppOrganization.IsOnboarded == true)
				return;

			var userId = _currentUserInformationProvider.GetUserId();
			if (userId == null)
				throw new PXException(Messages.UserDoesNotExist);

			var eppUser = APPaymentProcessorUser.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, eppOrganization.OrganizationID, userId);
			if (eppUser == null)
			{
				using (new OnboardingProcessScope(eppOrganization.OrganizationID.Value))
				{
					eppUser = graph.AddPaymentProcessorUser(eppOrganization.OrganizationID.Value, userId.Value);
				}
			}

			var externalOrganizationId = eppOrganization.ExternalOrganizationID;
			var externalUserId = eppUser?.ExternalUserID;
			if (externalOrganizationId == null)
			{
				var extOrganization = await CreateOrganizationAsync(externalPaymentProcessor, organization);
				externalOrganizationId = extOrganization.Id;
				if (externalOrganizationId == null)
					throw new PXException(Messages.ExternalOrganizationDoesNotExist, organization.OrganizationCD.Trim());
				graph.RefreshProcessorOrganizationExternalId(organization, extOrganization);
				externalUserId = null;
			}

			if (externalUserId == null)
			{
				var user = Users.PK.Find(graph, userId.Value);
				var userData = BuildUserRequest(eppUser, user, externalOrganizationId);
				var extUser = await GetClient(externalPaymentProcessor).CreateUserAsync(userData);
				externalUserId = extUser.Id;
				graph.RefreshProcessorUserExternalId(eppOrganization, user, extUser);
			}

			var widgetSessionId = await GetUserSessionIdForWidgetAsync(externalPaymentProcessor, externalOrganizationId, externalUserId);
			var widgetData = new WidgetData()
			{
				SessionId = widgetSessionId,
				ExternalOrganizationId = externalOrganizationId,
				ExternalUserId = externalUserId,
			};
			var formOpts = await GetClient(externalPaymentProcessor).RedirectToOnboardingWidgetAsync(widgetData);
			throw new PXPluginRedirectException<PXPluginRedirectOptions>(formOpts);
		}

		public override MfaResponse ProcessMfaResponse(string responseStr, APExternalPaymentProcessor externalPaymentProcessor)
		{
			var response = ParseResponse<MfaResponse>(responseStr);
			if (externalPaymentProcessor.UserSessionStore != null)
			{
				var store = PaymentProcessorSessionHelper.AddOrUpdateUserSessionIdInStore(externalPaymentProcessor.UserSessionStore.Value,
					response.OrganizationId, response.SessionId);
				PaymentProcessorSessionHelper.SaveUserSessionStore(store);
			}
			return response;
		}

		public override async Task ProcessOnboardResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor)
		{
			var onboardResp = ParseResponse<OnboardingResponse>(responseStr);

			if (externalPaymentProcessor.UserSessionStore != null)
			{
				var store = PaymentProcessorSessionHelper.AddOrUpdateUserSessionIdInStore(externalPaymentProcessor.UserSessionStore.Value,
					onboardResp.OrganizationId, onboardResp.SessionId);
				externalPaymentProcessor.UserSessionStore = store;
				PaymentProcessorSessionHelper.SaveUserSessionStore(store);
			}

			if (!onboardResp.ClosedManually)
			{
				APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
				var organization = graph.GetOrganizationByExtOrganizationId(onboardResp.OrganizationId);
				if (organization != null)
				{
					graph.UpdateOrganizationStatus(organization, true);
					var organizationUser = new OrganizationUserData() { OrganizationId = organization.OrganizationID };
					await RefreshFundingAccountsAsync(graph, externalPaymentProcessor, organizationUser);
					await RefreshFundingAccountUsersAsync(graph, externalPaymentProcessor, organizationUser);
				}
			}
		}

		public override async Task ProcessFundingAccountsResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor)
		{
			var accountsResp = ParseResponse<FundingAccountsResponse>(responseStr);
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var organization = graph.GetOrganizationByExtOrganizationId(accountsResp.OrganizationId);
			graph.PaymentProcessorOrganizations.Current = organization;

			if (externalPaymentProcessor.UserSessionStore != null)
			{
				var store = PaymentProcessorSessionHelper.AddOrUpdateUserSessionIdInStore(externalPaymentProcessor.UserSessionStore.Value,
					accountsResp.OrganizationId, accountsResp.SessionId);
				externalPaymentProcessor.UserSessionStore = store;
				PaymentProcessorSessionHelper.SaveUserSessionStore(store);
			}

			if (organization != null)
			{
				var organizationUser = new OrganizationUserData() { OrganizationId = organization.OrganizationID };
				await RefreshFundingAccountsAsync(graph, externalPaymentProcessor, organizationUser);
				await RefreshFundingAccountUsersAsync(graph, externalPaymentProcessor, organizationUser);
			}
		}

		public override async Task ProcessUserVerificationResponseAsync(string responseStr, APExternalPaymentProcessor externalPaymentProcessor)
		{
			var accountsResp = ParseResponse<UserVerificationResponse>(responseStr);
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			APPaymentProcessorOrganization organization = graph.GetOrganizationByExtOrganizationId(accountsResp.OrganizationId);
			graph.PaymentProcessorOrganizations.Current = organization;

			if (externalPaymentProcessor.UserSessionStore != null)
			{
				UserSessionStore store = PaymentProcessorSessionHelper.AddOrUpdateUserSessionIdInStore(externalPaymentProcessor.UserSessionStore.Value,
					accountsResp.OrganizationId, accountsResp.SessionId);
				externalPaymentProcessor.UserSessionStore = store;
				PaymentProcessorSessionHelper.SaveUserSessionStore(store);
			}

			if (organization != null)
			{
				OrganizationUserData organizationUser = new OrganizationUserData() { OrganizationId = organization.OrganizationID };
				await RefreshFundingAccountUsersAsync(graph, externalPaymentProcessor, organizationUser);
			}
		}

		public override async Task RefreshFundingAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationUser.OrganizationId);
			await RefreshFundingAccountsAsync(graph, externalPaymentProcessor, organizationUser);
			await RefreshFundingAccountUsersAsync(graph, externalPaymentProcessor, organizationUser);
		}

		public override async Task RefreshFundingAccountUsersAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationUser.OrganizationId);
			await RefreshFundingAccountUsersAsync(graph, externalPaymentProcessor, organizationUser);
		}

		public override async Task<ExternalOrganization> CreateOrganizationAsync(APExternalPaymentProcessor externalPaymentProcessor, Organization organization)
		{
			OrganizationMaint organizationMaint = PXGraph.CreateInstance<OrganizationMaint>();
			organizationMaint.OrganizationView.Current = organization;
			organizationMaint.BAccount.Current = organizationMaint.BAccount.Search<OrganizationBAccount.bAccountID>(organization.BAccountID);
			var request = BuildOrganizationRequest(organizationMaint);
			var response = await GetClient(externalPaymentProcessor).CreateOrganizationAsync(request);
			return response;
		}

		public override async Task CreateUserAsync(APExternalPaymentProcessor extPaymentProcessor,
			Organization organization, Users user)
		{
			var organizationId = organization.OrganizationID;
			var userId = user.PKID;

			if (organizationId == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			var extPaymentProcessorGraph = GetAPExternalPaymentProcessorGraph(extPaymentProcessor, organizationId);
			var (extOrganization, extUser) = GetOrganizationAndUser(extPaymentProcessorGraph, organizationId, userId, false);
			var extOrganizationId = extOrganization.ExternalOrganizationID;

			if (extOrganizationId == null)
				throw new PXException(AP.PaymentProcessor.Messages.ExternalOrganizationDoesNotExist, organization?.OrganizationCD.Trim());

			var userData = BuildUserRequest(extUser, user, extOrganizationId);
			var response = await GetClient(extPaymentProcessor).CreateUserAsync(userData);
			var organizationUser = new OrganizationUserData();
			organizationUser.OrganizationId = organizationId;
			organizationUser.UserId = userId;
			extPaymentProcessorGraph.RefreshProcessorUserExternalId(extOrganization, user, response);
			await RefreshFundingAccountsAsync(extPaymentProcessorGraph, extPaymentProcessor, organizationUser);
			await RefreshFundingAccountUsersAsync(extPaymentProcessorGraph, extPaymentProcessor, organizationUser);
		}

		public override async Task UpdateUserAsync(APExternalPaymentProcessor extPaymentProcessor,
			Organization organization, Users user)
		{
			var organizationId = organization.OrganizationID;
			var userId = user.PKID;

			if (organizationId == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			var extPaymentProcessorGraph = GetAPExternalPaymentProcessorGraph(extPaymentProcessor, organizationId);
			var (extOrganization, extUser) = GetOrganizationAndUser(extPaymentProcessorGraph, organizationId, userId, false);
			var extOrganizationId = extOrganization.ExternalOrganizationID;

			if (extOrganizationId == null)
				throw new PXException(AP.PaymentProcessor.Messages.ExternalOrganizationDoesNotExist, organization?.OrganizationCD.Trim());

			var userData = BuildUpdateUserRequest(extUser, user, extOrganizationId);
			var response = await GetClient(extPaymentProcessor).UpdateUserAsync(userData);
		}

		public override async Task ArchiveUserAsync(APExternalPaymentProcessor externalPaymentProcessor,
			OrganizationUserData organizationUser)
		{
			if (organizationUser.OrganizationId == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationUser.OrganizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var extOrganzationId = eppOrganization.ExternalOrganizationID;

			if (extOrganzationId == null)
			{
				var organization = Organization.PK.Find(graph, organizationUser.OrganizationId);
				throw new PXException(AP.PaymentProcessor.Messages.ExternalOrganizationDoesNotExist, organization?.OrganizationCD.Trim());
			}

			var extUserId = eppUser.ExternalUserID;
			var userData = new UserData() { ExternalUserId = extUserId,  ExternalOrganizationId = extOrganzationId };
			var externalUser = await GetClient(externalPaymentProcessor).ArchiveUserAsync(userData);
			graph.UpdateOrganizationUser(eppUser, externalUser);
		}

		public override async Task RestoreUserAsync(APExternalPaymentProcessor externalPaymentProcessor,
			OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			if (organizationUser.OrganizationId == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			var graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationId, organizationUser.UserId, validateExtUser: false);
			var extOrganizationId = eppOrganization.ExternalOrganizationID;

			if (extOrganizationId == null)
			{
				var organization = Organization.PK.Find(graph, organizationUser.OrganizationId);
				throw new PXException(AP.PaymentProcessor.Messages.ExternalOrganizationDoesNotExist, organization?.OrganizationCD.Trim());
			}

			var extUserId = eppUser.ExternalUserID;
			var userData = new UserData() { ExternalOrganizationId = extOrganizationId, ExternalUserId = extUserId };
			var externalUser = await GetClient(externalPaymentProcessor).RestoreUserAsync(userData);
			graph.UpdateOrganizationUser(eppUser, externalUser);
		}

		public override async Task<IEnumerable<ExternalBankAccountUser>> GetUserBankAccountsAsync(APExternalPaymentProcessor externalPaymentProcessor, APPaymentProcessorAccount externalAccount,
			OrganizationUserData organizationUser)
		{
			var graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var bankAccountParams = new GetBankAccountParams();
			bankAccountParams.ExternalBankAccountId = externalAccount.ExternalAccountID;
			var response = await PerformApiCallWithRetry(async () =>
			{
				var sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				bankAccountParams.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).GetUserBankAccountsAsync(bankAccountParams);
			}, externalPaymentProcessor);

			return response;
		}

		public override async Task<MfaResponse> GetSessionDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData organizationUser)
		{
			var graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var sessionParams = new GetSessionParams();
			sessionParams.ExternalOrganizationId = eppOrganizationID;
			sessionParams.ExternalUserId = eppUserID;

			var mfaResponse = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				sessionParams.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).GetSessionDetailsAsync(sessionParams);
			}, externalPaymentProcessor);

			return mfaResponse;
		}

		public override async Task<ExternalBankAccount> GetBankAccountDetailsAsync(APExternalPaymentProcessor extPaymentProcessor,
			APPaymentProcessorAccount extBankAccount, OrganizationUserData organizationUser)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(extPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			GetBankAccountParams bankAccountParams = new GetBankAccountParams()
			{
				ExternalBankAccountId = extBankAccount.ExternalAccountID
			};

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(extPaymentProcessor, eppOrganizationID, eppUserID);
				bankAccountParams.SessionId = sessionId;
				return await GetClient(extPaymentProcessor).GetBankAccountDetailsAsync(bankAccountParams);
			}, extPaymentProcessor);

			return response;
		}

		public override async Task ArchiveBankAccountAsync(APExternalPaymentProcessor extPaymentProcessor,
			APPaymentProcessorAccount extBankAccount, OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			var graph = GetAPExternalPaymentProcessorGraph(extPaymentProcessor, organizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var bankAccountParams = new GetBankAccountParams() { ExternalBankAccountId = extBankAccount.ExternalAccountID };
			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(extPaymentProcessor, eppOrganizationID, eppUserID);
				bankAccountParams.SessionId = sessionId;
				return await GetClient(extPaymentProcessor).ArchiveBankAccountAsync(bankAccountParams);
			}, extPaymentProcessor);

			graph.UpdateBankAccount(extBankAccount, response);
		}

		public override async Task ArchiveBankAccountUserAsync(APExternalPaymentProcessor extPaymentProcessor,
			APPaymentProcessorAccountUser extBankAccountUser, OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			var graph = GetAPExternalPaymentProcessorGraph(extPaymentProcessor, organizationUser.OrganizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var bankAccountUserParams = new GetBankAccountUserParams();
			bankAccountUserParams.ExternalBankAccountUserId = extBankAccountUser.ExternalID;

			var response = await PerformApiCallWithRetry(async () =>
			{
				var sessionId = await GetUserSessionIdAsync(extPaymentProcessor, eppOrganizationID, eppUserID);
				bankAccountUserParams.SessionId = sessionId;
				return await GetClient(extPaymentProcessor).ArchiveBankAccountUserAsync(bankAccountUserParams);
			}, extPaymentProcessor);

			graph.UpdateBankAccountUser(response);
		}
		#endregion

		#region Webhook requests

		public override async Task<ExternalWebhook> SubscribeWebhookAsync(APExternalPaymentProcessor externalPaymentProcessor, WebHook webHook, OrganizationUserData orgUserData)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, orgUserData);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;

			WebhookData data = new ()
			{
				Name = eppOrganization.ExternalPaymentProcessorID + " " + eppOrganization.OrganizationID + " Webhook",
				Url = webHook.Url
			};

			ExternalWebhook response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				data.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).SubscribeWebhookAsync(data);
			}, externalPaymentProcessor);

			graph.UpdateWebhookInfoForOrganization(eppOrganization, webHook, response);
			return response;
		}

		public override async Task<ExternalWebhook> UnsubscribeWebhookAsync(APExternalPaymentProcessor externalPaymentProcessor, OrganizationUserData orgUserData)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, orgUserData);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;

			WebhookData webhookData = new WebhookData()
			{
				WebhookId = eppOrganization.ExternalWebhookID,
			};

			ExternalWebhook response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				webhookData.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).UnsubscribeWebhookAsync(webhookData);
			}, externalPaymentProcessor);

			graph.DeleteWebHookSubscription(eppOrganization, response);
			return response;
		}
		#endregion

		#region Vendor requests

		public override async Task<ExternalPaymentOptions> GetVendorPaymentOptionsAsync(APExternalPaymentProcessor externalPaymentProcessor,
			APPaymentProcessorVendor vendor, OrganizationUserData organizationUser, decimal amount)
		{
			if (vendor?.ExternalVendorID == null) { return null; }

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var vendorParams = new GetPaymentOptionsParam();
			vendorParams.VendorID = vendor.ExternalVendorID;
			vendorParams.Amount = amount;

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				vendorParams.SessionID = sessionId;
				return await GetClient(externalPaymentProcessor).GetPaymentOptions(vendorParams);
			}, externalPaymentProcessor);

			return response;
		}


		public override async Task<ExternalVendor> GetVendorDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor,
			APPaymentProcessorVendor vendor, OrganizationUserData organizationUser)
		{
			if (vendor?.ExternalVendorID == null) { return null; }

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;

			VendorLocationMaint vendorLocationMaint = PXGraph.CreateInstance<VendorLocationMaint>();
			VendorLocationMaintEPPExt graphExt = vendorLocationMaint.GetExtension<VendorLocationMaintEPPExt>();
			CR.Location location = CR.Location.PK.Find(vendorLocationMaint, vendor.BAccountID, vendor.LocationID);
			vendorLocationMaint.Location.Current = location;
			var vendorParams = new GetVendorParams();
			vendorParams.ExternalVendorId = vendor.ExternalVendorID;

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				vendorParams.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).GetVendorDetailsAsync(vendorParams);
			}, externalPaymentProcessor);

			if(vendor.NetworkStatus != response?.NetworkStatus || vendor.PayByType != response?.PayByType)
				graphExt.UpdateExternalPaymentProcessorVendor(vendor, location, response);

			return response;
		}

		public override async Task<ExternalVendor> CreateVendorAsync(APExternalPaymentProcessor externalPaymentProcessor,
			CR.Location location, OrganizationUserData organizationUser)
		{
			var graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var organizationId = organizationUser.OrganizationId;

			var eppVendor = APPaymentProcessorVendor.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationId, location?.BAccountID, location?.LocationID);

			if (eppVendor != null)
				return new ExternalVendor() { Id = eppVendor.ExternalVendorID };

			var vendorLocationMaint = PXGraph.CreateInstance<VendorLocationMaint>();
			var graphExt = vendorLocationMaint.GetExtension<VendorLocationMaintEPPExt>();
			vendorLocationMaint.Location.Current = location;
			var request = BuildVendorRequest(vendorLocationMaint);

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				request.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).CreateVendorAsync(request);
			}, externalPaymentProcessor);

			graphExt.AddExternalPaymentProcessorVendor(eppOrganization, location, response);
			return response;
		}

		public override async Task<ExternalVendor> UpdateVendorAsync(APExternalPaymentProcessor externalPaymentProcessor,
			APPaymentProcessorVendor vendor, OrganizationUserData organizationUser)
		{
			if (vendor?.ExternalVendorID == null) { return null; }

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (extOrganization, extUser) = GetOrganizationAndUser(graph, organizationUser);
			string extUserId = extUser.ExternalUserID;
			string extOrganizationId = extOrganization.ExternalOrganizationID;

			VendorLocationMaint vendorLocationMaint = PXGraph.CreateInstance<VendorLocationMaint>();
			VendorLocationMaintEPPExt graphExt = vendorLocationMaint.GetExtension<VendorLocationMaintEPPExt>();
			CR.Location location = CR.Location.PK.Find(vendorLocationMaint, vendor.BAccountID, vendor.LocationID);
			vendorLocationMaint.Location.Current = location;
			VendorData vendorData = BuildVendorRequest(vendorLocationMaint, false);
			vendorData.ExternalVendorId = vendor.ExternalVendorID;

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, extOrganizationId, extUserId);
				vendorData.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).UpdateVendorAsync(vendorData);
			}, externalPaymentProcessor);

			if (vendor.NetworkStatus != response?.NetworkStatus || vendor.PayByType != response?.PayByType)
				graphExt.UpdateExternalPaymentProcessorVendor(vendor, location, response);

			return response;
		}
		#endregion

		#region Bills and Payments requests

		private async Task<string> CreateBillAsync(APExternalPaymentProcessor externalPaymentProcessor, BillData billData, string docType, string refNbr, int? organizationID, Guid? userID = null)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);

			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationID, userID);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;

			APInvoiceEntry invoiceEntry = PXGraph.CreateInstance<APInvoiceEntry>();
			APInvoiceEntryEPPExt graphExt = invoiceEntry.GetExtension<APInvoiceEntryEPPExt>();

			ExternalBill response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				billData.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).CreateBillAsync(billData);
			}, externalPaymentProcessor);

			graphExt.AddExternalPaymentProcessorBill(eppOrganization, response, docType, refNbr);
			return response.Id;
		}

		private async Task<string> CreateVendorCreditAsync(APExternalPaymentProcessor externalPaymentProcessor, BillData billData, string docType, string refNbr, int? organizationID, Guid? userID = null)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);

			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationID, userID);
			string eppUserID = eppUser.ExternalUserID;
			string eppOrganizationID = eppOrganization.ExternalOrganizationID;

			APInvoiceEntry invoiceEntry = PXGraph.CreateInstance<APInvoiceEntry>();
			APInvoiceEntryEPPExt graphExt = invoiceEntry.GetExtension<APInvoiceEntryEPPExt>();

			ExternalBill response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				billData.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).CreateVendorCreditAsync(billData);
			}, externalPaymentProcessor);

			graphExt.AddExternalPaymentProcessorBill(eppOrganization, response, docType, refNbr);
			return response.Id;
		}

		public override async Task<ExternalPayment> ProcessPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			var userId = organizationUser.UserId;

			if (!string.IsNullOrEmpty(payment.ExternalPaymentID))
			{
				return new ExternalPayment() { Id = payment.ExternalPaymentID };
			}

			if (payment.ExternalPaymentID != null)
				throw new PXException(Messages.PaymentAlreadyCreated);

			if (payment.ExternalPaymentStatus == PaymentStatus.Undefined)
				throw new PXException(Messages.PaymentInWrongStatus);

			if (!IsCurrencySupported(payment.CuryID))
				throw new PXException(Messages.ForeignCurrencyNotSupported);

			if (!IsAdjustmentsCurrencySupported(payment))
				throw new PXException(Messages.ForeignCurrencyNotSupported);

			if (organizationId == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();

			CR.Location location = CR.Location.PK.Find(apPaymentEntry, payment.VendorID, payment.VendorLocationID);

			await ProcessVendor(externalPaymentProcessor, organizationId, userId, apPaymentEntry, location);

			APPaymentProcessorVendor eppVendor = APPaymentProcessorVendor.PK.Find(apPaymentEntry, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationId, location?.BAccountID, location?.LocationID);

			await CreateBills(externalPaymentProcessor, payment, organizationId, userId, apPaymentEntry, eppVendor);

			var externalPayment = await CreatePaymentAsync(externalPaymentProcessor, payment, organizationId, userId);

			return externalPayment;
		}

		private async Task<ExternalPayment> CreatePaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, int? organizationID, Guid? userID)
		{
			DateTime processDate = GetValidProcessDate(payment);

			try
			{
				return await CreatePaymentWithProcessDateAsync(externalPaymentProcessor, payment, organizationID, userID, processDate);
			}
			catch (Exception ex)
			{
				if (ex is PaymentProcessorException paymentProcessorException
					&& paymentProcessorException.Reason == PaymentProcessorException.ExceptionReason.InvalidProcessDate)
				{
					return await GetProcessDateAndReCreatePaymentAsync(externalPaymentProcessor, payment, organizationID, userID);
				}
				throw;
			}
		}

		public async Task<ExternalPayment> CreatePaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment,
			int? organizationID, Guid? userID, DateTime processDate)
		{
			return await CreatePaymentWithProcessDateAsync(externalPaymentProcessor, payment, organizationID, userID, processDate);
		}

		public async Task<ExternalPayment> GetProcessDateAndReCreatePaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, int? organizationID, Guid? userID)
		{
			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			apPaymentEntry.Document.Current = payment;
			apPaymentEntry.Save.Press();

			DateTime processDate = payment.AdjDate.Value.Date;

			CR.Location location = CR.Location.PK.Find(apPaymentEntry, payment.VendorID, payment.VendorLocationID);
			APPaymentProcessorVendor eppVendor = APPaymentProcessorVendor.PK.Find(apPaymentEntry, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationID, location?.BAccountID, location?.LocationID);

			ExternalPaymentOptions response = await GetVendorPaymentOptionsAsync(externalPaymentProcessor, eppVendor, new OrganizationUserData { OrganizationId = organizationID, UserId = userID }, (decimal)payment.CuryOrigDocAmt);

			if (response?.FundingOptions?.Banks != null)
			{
				BankAcctOptions bank = response.FundingOptions.Banks.Where(b => b.Available == true).FirstOrDefault();
				if(bank?.ProcessDate != null && bank.ProcessDate > processDate)
					processDate = ((DateTime)bank.ProcessDate).Date;
			}

			return await CreatePaymentAsync(externalPaymentProcessor, payment, organizationID, userID, processDate);
		}

		private async Task<ExternalPayment> CreatePaymentWithProcessDateAsync(APExternalPaymentProcessor externalPaymentProcessor,
				APPayment payment, int? organizationID, Guid? userID, DateTime processDate)
		{
			if (!string.IsNullOrEmpty(payment.ExternalPaymentID))
			{
				return new ExternalPayment() { Id = payment.ExternalPaymentID };
			}

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationID, userID);
			var eppUserID = eppUser.ExternalUserID;
			var extOrganizationId = eppOrganization.ExternalOrganizationID;

			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			payment = apPaymentEntry.Document.Search<APPayment.refNbr>(payment.RefNbr, payment.DocType);
			apPaymentEntry.Document.Current = payment;

			apPaymentEntry.Save.Press();

			PaymentData paymentRequest = BuildPaymentRequest(apPaymentEntry, externalPaymentProcessor, payment, organizationID);
			paymentRequest.PaymentDate = processDate;

			if (paymentRequest.PaymentDetails.Count() == 0)
				return null;

			var paymentTran = graphExt.StartNewTransaction(externalPaymentProcessor, payment);
			paymentRequest.TransactionNumber = paymentTran.TransactionNumber;

			try
			{
				var externalPayment = await PerformApiCallWithRetry(async () =>
				{
					string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, extOrganizationId, eppUserID);
					paymentRequest.SessionId = sessionId;
					return await GetClient(externalPaymentProcessor).CreatePaymentAsync(paymentRequest);
				}, externalPaymentProcessor);

				paymentTran.TransactionState = PaymentTransactionState.Successful;
				graphExt.UpdatePaymentForCreatePayment(eppOrganization, payment, paymentTran, externalPayment);

				//Update payment date if payment is schedule in Bill.com with different date
				if (processDate.Date != payment.AdjDate.Value.Date)
				{
					apPaymentEntry.Document.Cache.RestoreCopy(payment, apPaymentEntry.Document.Current);
					graphExt.UpdatePaymentDate(payment, processDate);
				}

				return externalPayment;
			}
			catch (Exception ex)
			{
				// If the exception is FiscalPeriodInactiveException, rethrow it to be handled higher up the stack.
				if (ex is GL.FiscalPeriodInactiveException)
				{
					throw;
				}

				paymentTran.TransactionState = ex is WebException || ex.InnerException is WebException
				? PaymentTransactionState.Open
				: PaymentTransactionState.Error;

				paymentTran.ExternalComment = ex.Message.Truncate(Constants.TranDescLength512);
				graphExt.FinalizeUnsuccessfulTransaction(payment, paymentTran, ex.Message);

				throw ex;
			}
		}

		private DateTime GetValidProcessDate(APPayment payment)
		{
			DateTime adjDate = payment.AdjDate.Value.Date;
			DateTime processDate = PaymentProcessorHelper.GetNextAvailableProcessDate(adjDate).Date;

			return processDate > adjDate ? processDate : adjDate;
		}

		private async Task ProcessVendor(APExternalPaymentProcessor externalPaymentProcessor, int? organizationId, Guid? userId, PXGraph graph, CR.Location location)
		{
			APPaymentProcessorVendor eppVendor = APPaymentProcessorVendor.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationId, location?.BAccountID, location?.LocationID);

			var organizationUser = new OrganizationUserData();
			organizationUser.OrganizationId = organizationId;
			organizationUser.UserId = userId;

			if (eppVendor == null)
				await CreateVendorAsync(externalPaymentProcessor, location, organizationUser);
			else
			{
				var getExternalVendorResponse = await GetVendorDetailsAsync(externalPaymentProcessor, eppVendor, organizationUser);

				//read vendor record again, GetVendorDetailsAsync(), might updated the vendor record
				eppVendor = APPaymentProcessorVendor.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationId, location?.BAccountID, location?.LocationID);

				if (eppVendor.NetworkStatus.IsIn(PX.PaymentProcessor.BillCom.VendorNetworkStatus.NotConnected, PX.PaymentProcessor.BillCom.VendorNetworkStatus.Pending))
				{
					bool UpdateVendorAddress = eppVendor.IsRemittanceAddressChanged == true;
					bool UpdateVendorBankDetails = eppVendor.IsBankDetailsChanged == true;

					VendorLocationMaint vendorLocationMaint = PXGraph.CreateInstance<VendorLocationMaint>();
					vendorLocationMaint.Location.Current = location;
					VendorLocationMaintEPPExt graphExt = vendorLocationMaint.GetExtension<VendorLocationMaintEPPExt>();

					APExternalPaymentProcessorMaint eppGraph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
					var (eppOrganization, eppUser) = GetOrganizationAndUser(eppGraph, organizationId, userId);
					string eppUserID = eppUser.ExternalUserID;
					string eppOrganizationID = eppOrganization.ExternalOrganizationID;

					if (UpdateVendorBankDetails)
					{
						VendorData vendorData = BuildVendorRequest(vendorLocationMaint, true);
						vendorData.ExternalVendorId = eppVendor.ExternalVendorID;
						vendorData.SessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);

						if (getExternalVendorResponse.bankAccount is not null)
						{
							await GetClient(externalPaymentProcessor).DeleteVendorBankAccountAsync(vendorData);
						}
						var addBankAccount = await GetClient(externalPaymentProcessor).AddVendorBankDetailsAsync(vendorData);
						graphExt.MarkEppVendorBankDetailsUpdated(eppVendor);
					}

					await UpdateVendorAsync(externalPaymentProcessor, eppVendor, organizationUser);
					graphExt.MarkEppVendorAddressUpdated(eppVendor);
				}
			}
		}

		private async Task CreateBills(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, int? organizationID, Guid? userID,
			APPaymentEntry apPaymentEntry, APPaymentProcessorVendor eppVendor)
		{
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();

			List<APAdjust> apAdjusts = graphExt.GetPaymentAdjustments(payment);
			foreach (APAdjust res in apAdjusts)
			{
				await CreateAPBill(externalPaymentProcessor, organizationID, userID, apPaymentEntry, eppVendor, res);
			}

			if (payment.DocType == APDocType.Prepayment)
			{
				List<POAdjust> poAdjusts = graphExt.GetPOAdjustments(payment);
				foreach (POAdjust res in poAdjusts)
				{
					await CreatePOBill(externalPaymentProcessor, organizationID, userID, apPaymentEntry, eppVendor, res);
				}

				if (payment?.CuryUnappliedBal > 0m)
				{
					await CreatePrepaymentBill(externalPaymentProcessor, organizationID, userID, apPaymentEntry, eppVendor, payment);
				}
			}

			if (payment.DocType == APDocType.QuickCheck)
			{
				List<APTran> cashAdjusts = graphExt.GetCashPurchaseAdjustments(payment);
				foreach (APTran res in cashAdjusts)
				{
					await CreateCashPurchaseBill(externalPaymentProcessor, organizationID, userID, apPaymentEntry, eppVendor, res);
				}
			}
		}

		private async Task CreateAPBill(APExternalPaymentProcessor externalPaymentProcessor, int? organizationID, Guid? userID, APPaymentEntry apPaymentEntry, APPaymentProcessorVendor eppVendor, APAdjust res)
		{
			APInvoice bill = APInvoice.PK.Find(apPaymentEntry, res?.AdjdDocType, res?.AdjdRefNbr);
			APPaymentProcessorBill apBill = APPaymentProcessorBill.PK.Find(apPaymentEntry, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationID, bill?.DocType, bill?.RefNbr);
			if (apBill == null)
			{
				if (!IsCurrencySupported(bill.CuryID))
					throw new PXException(Messages.ForeignCurrencyNotSupported);

				BillData request = BuildAPBillRequest(bill, eppVendor);

				if (bill.DocType == APDocType.DebitAdj)
				{
					await CreateVendorCreditAsync(externalPaymentProcessor, request, bill?.DocType, bill?.RefNbr, organizationID, userID);
				}
				else
				{
					await CreateBillAsync(externalPaymentProcessor, request, bill?.DocType, bill?.RefNbr, organizationID, userID);
				}
			}
		}

		private async Task CreatePOBill(APExternalPaymentProcessor externalPaymentProcessor, int? organizationID, Guid? userID, APPaymentEntry apPaymentEntry, APPaymentProcessorVendor eppVendor, POAdjust res)
		{
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			POOrder order = POOrder.PK.Find(apPaymentEntry, res?.AdjdOrderType, res?.AdjdOrderNbr);
			APPaymentProcessorBill poBill = graphExt.GetExternalPaymentProcessorBill(externalPaymentProcessor, organizationID, order?.OrderType, order?.OrderNbr);

			if (poBill == null)
			{
				if (!IsCurrencySupported(order.CuryID))
					throw new PXException(Messages.ForeignCurrencyNotSupported);

				BillData request = BuildPOBillRequest(order, eppVendor);
				await CreateBillAsync(externalPaymentProcessor, request, order?.OrderType, order?.OrderNbr, organizationID, userID);
			}
		}

		private async Task CreatePrepaymentBill(APExternalPaymentProcessor externalPaymentProcessor, int? organizationID, Guid? userID, APPaymentEntry apPaymentEntry, APPaymentProcessorVendor eppVendor, APPayment res)
		{
			APPaymentProcessorBill ppBill = APPaymentProcessorBill.PK.Find(apPaymentEntry, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationID, res?.DocType, res?.RefNbr);
			if (ppBill == null)
			{
				if (!IsCurrencySupported(res.CuryID))
					throw new PXException(Messages.ForeignCurrencyNotSupported);

				BillData request = BuildPrepaymentBillRequest(res, eppVendor);
				await CreateBillAsync(externalPaymentProcessor, request, res?.DocType, res?.RefNbr, organizationID, userID);
			}
		}

		private async Task CreateCashPurchaseBill(APExternalPaymentProcessor externalPaymentProcessor, int? organizationID, Guid? userID, APPaymentEntry apPaymentEntry, APPaymentProcessorVendor eppVendor, APTran res)
		{
			APInvoice bill = APInvoice.PK.Find(apPaymentEntry, res?.TranType, res?.RefNbr);
			APPaymentProcessorBill apBill = APPaymentProcessorBill.PK.Find(apPaymentEntry, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationID, bill?.DocType, bill?.RefNbr);
			if (apBill == null)
			{
				if (!IsCurrencySupported(bill.CuryID))
					throw new PXException(Messages.ForeignCurrencyNotSupported);

				BillData request = BuildAPBillRequest(bill, eppVendor);
				await CreateBillAsync(externalPaymentProcessor, request, bill?.DocType, bill?.RefNbr, organizationID, userID);
			}
		}

		public override async Task<ExternalPayment> CancelPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser)
		{
			if (string.IsNullOrEmpty(payment.ExternalPaymentID))
			{
				return null;
			}

			bool cancelFailed = false;

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;

			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			apPaymentEntry.Document.Current = payment;
			PaymentData paymentData = new()
			{
				ExternalPaymentId = payment.ExternalPaymentID
			};

			ExternalPayment extPayment = null;

			try
			{
				extPayment = await PerformApiCallWithRetry(async () =>
				{
					string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
					paymentData.SessionId = sessionId;
					return await GetClient(externalPaymentProcessor).CancelPaymentAsync(paymentData);
				}, externalPaymentProcessor);

				graphExt.UpdatePaymentForCancelRequest(eppOrganization, payment, extPayment);
			}
			catch (PaymentProcessorException ex) when
				(ex.Reason == PaymentProcessorException.ExceptionReason.CancelFailed)
			{
				cancelFailed = true;
			}

			if (cancelFailed)
			{
				extPayment = await VoidPaymentAsync(externalPaymentProcessor, payment, organizationUser);
			}

			return extPayment;
		}

		public override async Task<ExternalPayment> VoidPaymentAsync(APExternalPaymentProcessor externalPaymentProcessor, APPayment payment, OrganizationUserData organizationUser)
		{
			var organizationId = organizationUser.OrganizationId;
			if (string.IsNullOrEmpty(payment.ExternalPaymentID))
			{
				return null;
			}

			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor, organizationId);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;

			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			apPaymentEntry.Document.Current = payment;
			apPaymentEntry.Save.Press();
			PaymentData paymentData = new ()
			{
				ExternalPaymentId = payment.ExternalPaymentID,
				Description = VoidPaymentReason
			};

			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				paymentData.SessionId = sessionId;
				return await GetClient(externalPaymentProcessor).VoidPaymentAsync(paymentData);
			}, externalPaymentProcessor);

			graphExt.UpdatePaymentForVoidRequest(eppOrganization, payment, response);

			return response;
		}

		public override async Task UpdatePaymentDetailsAsync(APExternalPaymentProcessor externalPaymentProcessor,
			APPayment payment, OrganizationUserData organizationUser)
		{
			APExternalPaymentProcessorMaint graph = GetAPExternalPaymentProcessorGraph(externalPaymentProcessor);
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;

			APPaymentEntry apPaymentEntry = PXGraph.CreateInstance<APPaymentEntry>();
			APPaymentEntryEPPExt graphExt = apPaymentEntry.GetExtension<APPaymentEntryEPPExt>();
			apPaymentEntry.Document.Current = payment;
			apPaymentEntry.Save.Press();

			GetPaymentParams getPaymentParams = new()
			{
				ExternalPaymentId = payment.ExternalPaymentID ?? payment.NoteID?.ToString("N")
			};
			var response = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(externalPaymentProcessor, eppOrganizationID, eppUserID);
				getPaymentParams.SessionId = sessionId;
				var externalPayment = !payment.ExternalPaymentID.IsNullOrEmpty()
					? await GetClient(externalPaymentProcessor).GetPaymentDetailsAsync(getPaymentParams)
					: (await GetClient(externalPaymentProcessor).GetPaymentsAsync(getPaymentParams)).FirstOrDefault();
				return externalPayment;
			}, externalPaymentProcessor);

			graphExt.UpdatePaymentForPaymentDetail(eppOrganization, payment, response);
		}

		#endregion

		#region Private methods
		private async Task<string> GetUserSessionIdAsync(APExternalPaymentProcessor externalPaymentProcessor, string externalOrganizationID, string externalUserID)
		{
			string sessionId;
			var getSessionParams = new GetSessionParams() { ExternalUserId = externalUserID,
				ExternalOrganizationId = externalOrganizationID };

			if (externalPaymentProcessor.UserSessionStore != null)
			{
				var sessionStore = externalPaymentProcessor.UserSessionStore.Value;
				Dictionary<string, string> sessionDict;
				if (sessionStore.UserSessionIdForOrganization == null)
				{
					sessionDict = new Dictionary<string, string>();
					sessionStore.UserSessionIdForOrganization = sessionDict;
				}
				else
				{
					sessionDict = sessionStore.UserSessionIdForOrganization;
				}

				if (sessionDict.ContainsKey(externalOrganizationID) && sessionDict[externalOrganizationID] != null)
				{
					sessionId = sessionDict[externalOrganizationID];
				}
				else
				{
					var externalSession = await GetClient(externalPaymentProcessor).GetSessionAsync(getSessionParams);
					sessionId = externalSession.SessionId;
					sessionDict.Add(externalOrganizationID, sessionId);
					externalPaymentProcessor.UserSessionStore = sessionStore;
					PaymentProcessorSessionHelper.SaveUserSessionStore(sessionStore);
				}
			}
			else
			{
				var externalSession = await GetClient(externalPaymentProcessor).GetSessionAsync(getSessionParams);
				sessionId = externalSession.SessionId;
			}

			return sessionId;
		}

		private string MakeUserExternalReferenceID(APPaymentProcessorUser eppUser) => eppUser.NoteID?.ToString("N");

		private (APPaymentProcessorOrganization eppOrganization, APPaymentProcessorUser eppUser) GetOrganizationAndUser(
			APExternalPaymentProcessorMaint graph, OrganizationUserData orgUserData)
		{
			return GetOrganizationAndUser(graph, orgUserData.OrganizationId, orgUserData.UserId);
		}

		/// <summary>
		/// Get external organization and user from the current context.
		/// </summary>
		/// <param name="graph">External Payment Processor Maint</param>
		/// <param name="organizationID">Internal Organization ID or null if use current</param>
		/// <param name="userID">Internal User ID or null if use current</param>
		/// <returns>A pair of External Processor user and organization</returns>
		/// <exception cref="PXException"></exception>
		private (APPaymentProcessorOrganization eppOrganization, APPaymentProcessorUser eppUser) GetOrganizationAndUser(
			APExternalPaymentProcessorMaint graph, int? organizationID = null, Guid? userID = null, bool validateExtUser = true)
		{
			var externalPaymentProcessor = graph.ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null)
				throw new PXException(Messages.ExternalPaymentProcessorDoesNotExist);

			var internalUserId = userID ?? _currentUserInformationProvider.GetUserId();
			if (internalUserId == null)
				throw new PXException(Messages.UserDoesNotExist);

			var internalOrganizationId = organizationID;
			if (internalOrganizationId == null)
			{
				int? branchID = PXAccess.GetBranchID();
				if (branchID == null)
					throw new PXException(Messages.OrganizationDoesNotExist);
				var branch = PXAccess.GetBranch(branchID);
				internalOrganizationId = branch?.Organization?.OrganizationID;
				if (internalOrganizationId == null)
					throw new PXException(Messages.OrganizationDoesNotExist);
			}

			var extUser = APPaymentProcessorUser.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, internalOrganizationId, internalUserId);
			var organization = Organization.PK.Find(graph, organizationID);

			if (extUser == null)
				throw new PXException(Messages.ExternalUserDoesNotExist, _currentUserInformationProvider.GetUserName(), organization?.OrganizationCD.Trim());

			if (validateExtUser == true && (extUser.ExternalUserID == null || extUser.Status != UserStatus.Onboarded))
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.UserNotOnboarded, _currentUserInformationProvider.GetUserName(), organization?.OrganizationCD.Trim()));
			}

			var eppOrganization = APPaymentProcessorOrganization.PK.Find(graph, externalPaymentProcessor?.ExternalPaymentProcessorID, internalOrganizationId);
			if (eppOrganization == null)
				throw new PXException(Messages.OrganizationDoesNotExist);

			return (eppOrganization, extUser);
		}

		private async Task RefreshFundingAccountsAsync(APExternalPaymentProcessorMaint graph, APExternalPaymentProcessor extPaymentProcessor, OrganizationUserData organizationUser)
		{
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var extUserID = eppUser.ExternalUserID;
			var extOrganizationID = eppOrganization.ExternalOrganizationID;

			var bankAccounsResponse = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(extPaymentProcessor, extOrganizationID, extUserID);
				return await GetClient(extPaymentProcessor).GetBankAccountsAsync(new GetBankAccountParams() { SessionId = sessionId });
			}, extPaymentProcessor);

			graph.RefreshBankAccounts(bankAccounsResponse, eppOrganization);
		}

		private async Task RefreshFundingAccountUsersAsync(APExternalPaymentProcessorMaint graph, APExternalPaymentProcessor extPaymentProcessor, OrganizationUserData organizationUser)
		{
			var (eppOrganization, eppUser) = GetOrganizationAndUser(graph, organizationUser);
			var eppUserID = eppUser.ExternalUserID;
			var eppOrganizationID = eppOrganization.ExternalOrganizationID;
			var bankAccountUserResponse = await PerformApiCallWithRetry(async () =>
			{
				string sessionId = await GetUserSessionIdAsync(extPaymentProcessor, eppOrganizationID, eppUserID);
				var bankAccountParams = new GetBankAccountParams();
				bankAccountParams.SessionId = sessionId;
				bankAccountParams.CurrentUser = false;
				return await GetClient(extPaymentProcessor).GetUserBankAccountsAsync(bankAccountParams);
			}, extPaymentProcessor);

			graph.RefreshBankAccountUsers(bankAccountUserResponse, eppOrganization);
		}

		private void ClearUserSessionStore(APExternalPaymentProcessor extPaymentProcessor)
		{
			//the structure is recreated with an empty user session ID so that when the method in action is restarted,
			//new ID can be obtained from the service
			extPaymentProcessor.UserSessionStore = new UserSessionStore();
		}

		private async Task<T> PerformApiCallWithRetry<T>(Func<Task<T>> action, APExternalPaymentProcessor extPaymentProcessor) where T : class
		{
			try
			{
				return await action();
			}
			catch (PaymentProcessorException ex) when
				(ex.Reason == PaymentProcessorException.ExceptionReason.SessionExpired)
			{
				var userSessionId = extPaymentProcessor.UserSessionStore?.UserSessionIdForOrganization;
				if (userSessionId != null)
				{
					ClearUserSessionStore(extPaymentProcessor);
					try
					{
						return await action();
					}
					catch (Exception newEx)
					{
						throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.ErrorAfterSessionUpdating, newEx.Message), ex);
					}
				}
				throw;
			}
			catch (Exception ex) when (ex is WebException || ex.InnerException is WebException)
			{
				var webEx = ex as WebException ?? ex.InnerException as WebException;
				var message = webEx?.Message ?? ex.Message;
				throw new WebException(message, webEx);
			}
		}

		private async Task<string> GetUserSessionIdForWidgetAsync(APExternalPaymentProcessor extPaymentProcessor, string extOrganizationId, string extUserId)
		{
			var sessionId = await GetUserSessionIdAsync(extPaymentProcessor, extOrganizationId, extUserId);
			var sessionParams = new GetSessionParams();
			sessionParams.SessionId = sessionId;
			sessionParams.ExternalOrganizationId = extOrganizationId;
			sessionParams.ExternalUserId = extUserId;

			try
			{
				var response = await GetClient(extPaymentProcessor).GetSessionDetailsAsync(sessionParams);
			}
			catch (PaymentProcessorException ex) when
				(ex.Reason == PaymentProcessorException.ExceptionReason.SessionExpired)
			{
				var externalSession = await GetClient(extPaymentProcessor).GetSessionAsync(sessionParams);
				sessionId = externalSession.SessionId;
			}

			return sessionId;
		}
		#endregion

		#region Convertors

		private OrganizationData BuildOrganizationRequest(OrganizationMaint organizationMaint)
		{
			var organization = organizationMaint.OrganizationView.Current;
			var bAccount = organizationMaint.BAccount.Current;
			var defContactAddress = organizationMaint.GetExtension<OrganizationMaint.DefContactAddressExt>();
			CR.Address address = defContactAddress.DefAddress.Select();
			CR.Contact contact = defContactAddress.DefContact.Select();

			var orgReqData = new OrganizationData
			{
				Name = organization.OrganizationName,
				Address = new AddressData {
					Line1 = address.AddressLine1,
					Line2 = address.AddressLine2,
					City = address.City,
					StateOrProvince = address.State,
					ZipOrPostalCode = address.PostalCode,
					Country = address.CountryID
				},
				Phone = contact.Phone1
			};
			
			return orgReqData;
		}

		private PaymentData BuildPaymentRequest(APPaymentEntry graph, APExternalPaymentProcessor ePP,
			APPayment payment, int? organizationID)
		{
			APPaymentEntryEPPExt graphExt = graph.GetExtension<APPaymentEntryEPPExt>();

			CR.Location location = CR.Location.PK.Find(graph, payment.VendorID, payment.VendorLocationID);
			CA.CashAccount cashAccount = CA.CashAccount.PK.Find(graph, payment.CashAccountID);
			GL.Branch branch = GL.Branch.PK.Find(graph, cashAccount?.BranchID);
			APPaymentProcessorVendor eppVendor = APPaymentProcessorVendor.PK.Find(graph, ePP?.ExternalPaymentProcessorID, organizationID, location?.BAccountID, location?.LocationID);
			APPaymentProcessorAccount extenalAccount = graph.FindImplementation<ExternalPaymentProcessorHelper<APPaymentEntry>>().GetExternalProcessorAccount(cashAccount, branch, ePP);

			PaymentData request = new PaymentData
			{
				VendorId = eppVendor?.ExternalVendorID,
				Description = payment.DocDesc,
				PaymentDate = (DateTime)payment.AdjDate,
				PaymentAmount = (decimal)payment.CuryOrigDocAmt,
				FundingAccount = new FundingAccountData
				{
					AccountType = BankAccount,
					AccountID = extenalAccount?.ExternalAccountID
				},
				PaymentProcessingOptions = new PaymentProcessingData
				{
					RequestPayFaster = false,
					CreateBill = false
				}
			};

			List<APAdjust> apAdjs = graphExt.GetPaymentAdjustments(payment);
			List<APAdjust> apAdjusts = apAdjs.OrderByDescending(p => p.CuryAdjgAmt).ToList();
			List<DebitAdjustmentDetail> drAdjDetails = new List<DebitAdjustmentDetail>();

			decimal totalDebitAdj = (decimal)apAdjusts.Where(d => d.AdjdDocType == APDocType.DebitAdj).Sum(p => p.CuryAdjgAmt);

			foreach (APAdjust res in apAdjusts)
			{
				APInvoice bill = APInvoice.PK.Find(graph, res?.AdjdDocType, res?.AdjdRefNbr);
				APPaymentProcessorBill apBill = APPaymentProcessorBill.PK.Find(graph, ePP?.ExternalPaymentProcessorID, organizationID, bill?.DocType, bill?.RefNbr);

				if (apBill != null)
				{
					if (bill.DocType != APDocType.DebitAdj)
					{
						AdjustmentDetail adjDetail = new AdjustmentDetail
						{
							Amount = (decimal)res.CuryAdjgAmt,
							BillID = apBill.ExternalBillID
						};
						request.PaymentDetails.Add(adjDetail);
					}
					else
					{
						DebitAdjustmentDetail crAdjDetail = new DebitAdjustmentDetail
						{
							Amount = (decimal)res.CuryAdjgAmt,
							BillID = apBill.ExternalBillID
						};
						drAdjDetails.Add(crAdjDetail);
					}
				}
			}

			if (drAdjDetails.Any() && request.PaymentDetails.Any())
			{
				if (request.PaymentDetails[0].Amount <= totalDebitAdj)
					throw new PXException(Messages.VendorCreditMoreThanBill, payment.RefNbr);

				request.PaymentDetails[0].CreditToApply = totalDebitAdj;
				request.PaymentDetails[0].DebitAdjDetails = drAdjDetails;
			}

			if (payment.DocType == APDocType.Prepayment)
			{
				List<POAdjust> poAdjusts = graphExt.GetPOAdjustments(payment);
				foreach (POAdjust res in poAdjusts)
				{
					POOrder order = POOrder.PK.Find(graph, res?.AdjdOrderType, res?.AdjdOrderNbr);
					APPaymentProcessorBill apBill = graphExt.GetExternalPaymentProcessorBill(ePP, organizationID, order?.OrderType, order?.OrderNbr);

					if (apBill != null)
					{
						AdjustmentDetail adjDetail = new AdjustmentDetail
						{
							Amount = (decimal)res.CuryAdjgAmt,
							BillID = apBill.ExternalBillID
						};
						request.PaymentDetails.Add(adjDetail);
					}
				}

				if (payment.CuryUnappliedBal != 0m)
				{
					APPaymentProcessorBill apBill = APPaymentProcessorBill.PK.Find(graph, ePP?.ExternalPaymentProcessorID, organizationID, payment?.DocType, payment?.RefNbr);
					AdjustmentDetail adjDetail = new AdjustmentDetail
					{
						Amount = (decimal)payment.CuryUnappliedBal,
						BillID = apBill.ExternalBillID
					};
					request.PaymentDetails.Add(adjDetail);
				}
			}

			if (payment.DocType == APDocType.QuickCheck)
			{
				List<APTran> cashAdjusts = graphExt.GetCashPurchaseAdjustments(payment);
				foreach (APTran res in cashAdjusts)
				{
					APInvoice bill = APInvoice.PK.Find(graph, res?.TranType, res?.RefNbr);
					APPaymentProcessorBill apBill = APPaymentProcessorBill.PK.Find(graph, ePP?.ExternalPaymentProcessorID, organizationID, bill?.DocType, bill?.RefNbr);

					if (apBill != null)
					{
						AdjustmentDetail adjDetail = new AdjustmentDetail
						{
							Amount = (decimal)res.LineAmt,
							BillID = apBill.ExternalBillID
						};
						request.PaymentDetails.Add(adjDetail);
					}
				}
			}

			return request;
		}

		private BillData BuildAPBillRequest(APInvoice invoice, APPaymentProcessorVendor eppVendor)
		{

			string invNumber = InvoiceNbr + invoice.RefNbr;
			invNumber = invoice?.InvoiceNbr != null ? invNumber + " / "+ ExtInvoiceNbr + invoice?.InvoiceNbr : invNumber;

			BillData request = new BillData
			{
				ExternalVendorID = eppVendor.ExternalVendorID,
				Description = invoice.DocDesc,
				DueDate = (DateTime)(invoice.DueDate ?? invoice.DocDate),
				invoiceDetail = new BillInvoiceDetail
				{
					InvoiceNumber = invNumber,
					InvoiceDate = (DateTime)invoice.DocDate
				}
			};

			List<BillLineDetail> lineDetails = new List<BillLineDetail>();
			BillLineDetail lineDetail = new()
			{
				Amount = (decimal)invoice.CuryOrigDocAmt,
				LineDesc = invoice.DocDesc
			};
			lineDetails.Add(lineDetail);

			request.BillLineDetails = lineDetails;
			return request;
		}

		private BillData BuildPOBillRequest(POOrder order, APPaymentProcessorVendor eppVendor)
		{
			string invNumber = PONbr + order.OrderNbr;
			invNumber = order?.VendorRefNbr != null ? invNumber + " / " + ExtPONbr + order?.VendorRefNbr : invNumber;

			BillData request = new BillData
			{
				ExternalVendorID = eppVendor.ExternalVendorID,
				Description = order?.OrderDesc,
				DueDate = (DateTime)(order?.ExpectedDate ?? order?.OrderDate),
				invoiceDetail = new BillInvoiceDetail
				{
					InvoiceNumber = invNumber,
					InvoiceDate = (DateTime)order?.OrderDate
				}
			};

			List<BillLineDetail> lineDetails = new List<BillLineDetail>();
			BillLineDetail lineDetail = new()
			{
				Amount = (decimal)order.CuryOrderTotal,
				LineDesc = order.OrderDesc
			};
			lineDetails.Add(lineDetail);

			request.BillLineDetails = lineDetails;
			return request;
		}

		private BillData BuildPrepaymentBillRequest(APPayment order, APPaymentProcessorVendor eppVendor)
		{
			BillData request = new BillData
			{
				ExternalVendorID = eppVendor.ExternalVendorID,
				Description = order?.DocDesc,
				DueDate = (DateTime)order?.AdjDate,
				invoiceDetail = new BillInvoiceDetail
				{
					InvoiceNumber = PrePayNbr + order.RefNbr,
					InvoiceDate = (DateTime)order?.AdjDate
				}
			};

			List<BillLineDetail> lineDetails = new List<BillLineDetail>();
			BillLineDetail lineDetail = new()
			{
				Amount = (decimal)order.CuryUnappliedBal,
				LineDesc = order.DocDesc
			};
			lineDetails.Add(lineDetail);

			request.BillLineDetails = lineDetails;
			return request;
		}

		private UserData BuildUserRequest(APPaymentProcessorUser extUser, Users user, string extOrganizationId)
		{
			var userData = new UserData();
			userData.Email = user.Email;
			userData.FirstName = user.FirstName;
			userData.LastName = user.LastName;
			userData.UserName = Guid.NewGuid().ToString();
			userData.ExternalReferenceId = MakeUserExternalReferenceID(extUser);
			userData.ExternalOrganizationId = extOrganizationId;
			return userData;
		}

		private UserData BuildUpdateUserRequest(APPaymentProcessorUser extUser, Users user, string extOrganizationId)
		{
			var userData = new UserData();
			userData.Email = user.Email;
			userData.FirstName = user.FirstName;
			userData.LastName = user.LastName;
			userData.ExternalUserId = extUser.ExternalUserID;
			userData.ExternalOrganizationId = extOrganizationId;
			return userData;
		}

		private VendorData BuildVendorRequest(VendorLocationMaint vendorLocMaint, bool addBankAccount = true)
		{
			CR.Location location = vendorLocMaint.Location.Current;
			CR.Address remiAddr = vendorLocMaint.RemitAddress.Select();
			CR.Contact remiCont = vendorLocMaint.RemitContact.Select();

			VendorR vendor = VendorR.PK.Find(vendorLocMaint, location.BAccountID);

			if (!IsCountrySupported(remiAddr?.CountryID))
			{
				throw new PXException(Messages.VendorNotBasedInUSA);
			}

			var vendorRequestData = new VendorData()
			{
				Name = vendor.AcctName,
				ShortName = vendor.AcctCD,
				Currency = vendor.CuryID,
				VendorAccountType = VendorAcctType,
				Address = new AddressData
				{
					Line1 = remiAddr?.AddressLine1,
					Line2 = remiAddr?.AddressLine2,
					City = remiAddr?.City,
					StateOrProvince = remiAddr?.State,
					ZipOrPostalCode = remiAddr?.PostalCode,
					Country = remiAddr?.CountryID
				},
				Email = remiCont?.EMail,
				Phone = remiCont?.Phone1
			};


			if (addBankAccount)
			{
				BankAccountData bankInfo = GetVendorPaymentDetails(vendorLocMaint, location);

				if (!string.IsNullOrEmpty(bankInfo.AccountNumber) && !string.IsNullOrEmpty(bankInfo.RoutingNumber))
				{
					vendorRequestData.Payment = new VendorPaymentData
					{
						BankAccount = bankInfo,
						PayeeName = vendor.AcctName,
						Email = remiCont?.EMail
					};
				}
			}

			return vendorRequestData;
		}

		private BankAccountData GetVendorPaymentDetails(VendorLocationMaint vendorLocMaint, CR.Location location)
		{
			var bankInfo = new BankAccountData { OwnerType = VendorAcctType };
			foreach (VendorPaymentMethodDetail it in vendorLocMaint.PaymentDetails.Select(location.BAccountID, location.LocationID, location.VPaymentMethodID))
			{
				switch (it.DetailID)
				{
					case "1":
						bankInfo.AccountNumber = it.DetailValue;
						break;
					case "2":
						bankInfo.NameOnAccount = it.DetailValue;
						break;
					case "3":
						bankInfo.RoutingNumber = it.DetailValue;
						break;
					case "5":
						if (it.DetailValue == ACHPlugInBase.TransactionCode.CheckingAccount)
							bankInfo.Type = CheckingAcct;
						else
							bankInfo.Type = SavingAcct;
						break;
				}
			}
			return bankInfo;
		}

		#endregion

	}
}

#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using PX.Api.Webhooks.DAC;
using PX.Api.Webhooks.Graph;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.Common;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CA;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;
using PX.SM;
using PX.Web.UI;

namespace PX.Objects.AP.PaymentProcessor
{
	public class APExternalPaymentProcessorMaint : PXGraph<APExternalPaymentProcessorMaint, APExternalPaymentProcessor>
	{
		public SelectFrom<APExternalPaymentProcessor>.View ExternalPaymentProcessor = null!;

		public SelectFrom<APExternalPaymentProcessor>
			.Where<APExternalPaymentProcessor.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>>
			.View CurrentExternalPaymentProcessor = null!;

		public SelectFrom<APPaymentProcessorOrganization>
			.InnerJoin<Organization>.On<Organization.organizationID.IsEqual<APPaymentProcessorOrganization.organizationID>>
			.LeftJoin<WebHook>.On<WebHook.webHookID.IsEqual<APPaymentProcessorOrganization.webhookID>>
			.Where<APPaymentProcessorOrganization.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>
			.And<MatchWithOrganization<Organization.organizationID>>>
			.View PaymentProcessorOrganizations = null!;

		public SelectFrom<APPaymentProcessorUser>
			.InnerJoin<Users>.On<Users.pKID.IsEqual<APPaymentProcessorUser.userID>>
			.Where<APPaymentProcessorUser.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>
				.And<APPaymentProcessorUser.organizationID.IsEqual<APPaymentProcessorOrganization.organizationID.FromCurrent>>>
			.View PaymentProcessorUsers = null!;

		public SelectFrom<APPaymentProcessorAccount>
			.Where<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>
				.And<APPaymentProcessorAccount.organizationID.IsEqual<APPaymentProcessorOrganization.organizationID.FromCurrent>>>
			.OrderBy<APPaymentProcessorAccount.externalAccountBank.Asc,
				APPaymentProcessorAccount.externalAccountType.Asc,
				APPaymentProcessorAccount.externalAccountName.Asc,
				APPaymentProcessorAccount.externalAccountRoutingNumber.Asc,
				APPaymentProcessorAccount.externalAccountNumber.Asc>
			.View PaymentProcessorAccounts = null!;

		public SelectFrom<APPaymentProcessorAccountUser>
			.LeftJoin<APPaymentProcessorAccount>
				.On<APPaymentProcessorAccountUser.externalAccountID.IsEqual<APPaymentProcessorAccount.externalAccountID>
					.And<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<APPaymentProcessorAccount.externalPaymentProcessorID>>>
			.LeftJoin<APPaymentProcessorUser>
				.On<APPaymentProcessorAccountUser.externalUserID.IsEqual<APPaymentProcessorUser.externalUserID>
					.And<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<APPaymentProcessorUser.externalPaymentProcessorID>>>
			.LeftJoin<Users>.On<Users.pKID.IsEqual<APPaymentProcessorUser.userID>>
			.Where<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>
				.And<APPaymentProcessorAccountUser.organizationID.IsEqual<APPaymentProcessorOrganization.organizationID.FromCurrent>
				.And<APPaymentProcessorAccount.status.IsIn<AccountStatus.pending, AccountStatus.active>>>>
			.OrderBy<Users.username.Asc,
				APPaymentProcessorAccount.externalAccountBank.Asc,
				APPaymentProcessorAccount.externalAccountType.Asc,
				APPaymentProcessorAccount.externalAccountNumber.Asc>
			.View PaymentProcessorAccountUsers = null!;

		public PXSelect<APPaymentProcessorVendor, Where<APPaymentProcessorVendor.externalPaymentProcessorID,
			Equal<Current<APExternalPaymentProcessor.externalPaymentProcessorID>>>> PaymentProcessorVendors = null!;

		public PXSelect<APPaymentProcessorBill, Where<APPaymentProcessorBill.externalPaymentProcessorID,
			Equal<Current<APExternalPaymentProcessor.externalPaymentProcessorID>>>> PaymentProcessorBills = null!;

		private const string EppWebHookHandler = "PX.DataSync.ExternalPaymentProcessor.EPPWebhookHandler";

		[InjectDependency]
		internal Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider { get; set; } = null!;

		[InjectDependency]
		internal ICurrentUserInformationProvider CurrentUserInformationProvider { get; set; } = null!;

		[PXSelector(typeof(Users.pKID), SubstituteKey = typeof(Users.fullName), DescriptionField = typeof(Users.fullName), CacheGlobal = true, DirtyRead = true)]
		[PXDBCreatedByID]
		[PXUIField(DisplayName = "Created By", Enabled = false, Visible = false)]
		protected virtual void _(Events.CacheAttached<APPaymentProcessorAccount.createdByID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Name", Enabled = false)]
		protected virtual void _(Events.CacheAttached<Users.displayName> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Webhook Activated")]
		protected virtual void _(Events.CacheAttached<WebHook.isActive> e) { }

		public APExternalPaymentProcessorMaint()
		{
			PaymentProcessorAccounts.Cache.AllowInsert = false;
			PaymentProcessorAccounts.Cache.AllowDelete = false;
			PaymentProcessorAccountUsers.Cache.AllowInsert = false;
			PaymentProcessorAccountUsers.Cache.AllowDelete = false;
		}

		public PXAction<APExternalPaymentProcessor> connectOrganization = null!;
		[PXUIField(DisplayName = "Onboard")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable ConnectOrganization(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var organizationDetail = PaymentProcessorOrganizations.Current;
			if (organizationDetail == null) return adapter.Get();

			Save.Press();

			var organization = Organization.PK.Find(this, organizationDetail.OrganizationID);
			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.OnboardOrganizationAsync(copy, organization).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> subscribeWebhook = null!;
		[PXUIField(DisplayName = "Create Webhook")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable SubscribeWebhook(PXAdapter adapter)
		{
			APExternalPaymentProcessor externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null)
			{
				return adapter.Get();
			}

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			APPaymentProcessorOrganization organizationDetail = PaymentProcessorOrganizations.Current;

			if (organizationDetail == null)
			{
				return adapter.Get();
			}

			APPaymentProcessorUser userDetail = APPaymentProcessorUser.PK.Find(this, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationDetail.OrganizationID, CurrentUserInformationProvider.GetUserId());
			if (userDetail == null)
			{
				return adapter.Get();
			}

			if (!IsSecureConnection())
			{
				throw new PXException(PXMessages.LocalizeNoPrefix(Messages.WebhooksWorksOnlyWithHTTPS));
			}

			Organization organization = Organization.PK.Find(this, organizationDetail.OrganizationID);
			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);

			WebHook webhook = CreateWebhook(externalPaymentProcessor.ExternalPaymentProcessorID, organization);
			OrganizationUserData? orgUserData = GetOrganizationUserData(organization.OrganizationID, userDetail.UserID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.SubscribeWebhookAsync(copy, webhook, orgUserData).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		protected virtual WebHook CreateWebhook(string externalPaymentProcessorID, Organization organization)
		{
			string webHookName = (externalPaymentProcessorID + "_" + organization.OrganizationCD).Trim();
			WebhookMaint webhookGraph = PXGraph.CreateInstance<WebhookMaint>();
			WebHook webhook = SelectFrom<WebHook>
				.Where<WebHook.name.IsEqual<@P.AsString>>
				.View.ReadOnly.Select(webhookGraph, webHookName).TopFirst;

			if (webhook == null)
			{
				webhook = new WebHook()
				{
					Name = webHookName,
					Handler = EppWebHookHandler,
					IsSystem = true,
					RequestLogLevel = LogLevel.All,
					RequestRetainCount = 1000,
					IsActive = true
				};
				webhook = webhookGraph.Webhook.Insert(webhook);
				webhookGraph.Save.Press();
			}

			webhookGraph.Webhook.Locate(webhook);
			webhookGraph.Webhook.GetValueExt<WebHook.url>(webhook);
			return webhook;
		}

		public PXAction<APExternalPaymentProcessor> unSubscribeWebhook = null!;
		[PXUIField(DisplayName = "Delete Webhook")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable UnSubscribeWebhook(PXAdapter adapter)
		{
			APExternalPaymentProcessor externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			APPaymentProcessorOrganization organizationDetail = PaymentProcessorOrganizations.Current;
			if (organizationDetail == null) return adapter.Get();

			if (organizationDetail.WebhookID == null) return adapter.Get();

			Save.Press();

			Organization organization = Organization.PK.Find(this, organizationDetail.OrganizationID);

			APPaymentProcessorUser userDetail = APPaymentProcessorUser.PK.Find(this, externalPaymentProcessor?.ExternalPaymentProcessorID, organizationDetail.OrganizationID, CurrentUserInformationProvider.GetUserId());
			if (userDetail == null) return adapter.Get();

			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);
			var orgUserData = GetOrganizationUserData(organization.OrganizationID, userDetail.UserID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.UnsubscribeWebhookAsync(copy, orgUserData).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		private static bool IsSecureConnection()
		{
			return
			   HttpContext.Current.Request.IsSecureConnection
			   || string.Equals(HttpContext.Current.Request.Headers["X-Forwarded-Proto"],
					"https",
					StringComparison.InvariantCultureIgnoreCase);
		}

		public PXAction<APExternalPaymentProcessor> syncConnectOrganization = null!;
		[PXUIField(DisplayName = "", Visible = false)]
		[PXButton]
		public virtual IEnumerable SyncConnectOrganization(PXAdapter adapter)
		{
			var responseStr = adapter.CommandArguments;
			var extPaymentProcessor = ExternalPaymentProcessor.Current;
			if (extPaymentProcessor == null) return adapter.Get();

			var manager = GetPaymentProcessorManager(extPaymentProcessor.Type);
			var copy = CopyPaymentProcessor(extPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);

			OnboardingResponse response = manager.ParseResponse<OnboardingResponse>(responseStr);

			WebHook webhook = null;
			OrganizationUserData? orgUserData = null;
			bool isHTTPSconnection = IsSecureConnection();
			if (!response.ClosedManually && isHTTPSconnection)
			{
				APPaymentProcessorOrganization? organizationDetail = PaymentProcessorOrganizations.Current;
				Organization organization = Organization.PK.Find(this, organizationDetail.OrganizationID);
				orgUserData = GetOrganizationUserData(organizationDetail.OrganizationID, CurrentUserInformationProvider.GetUserId());
				webhook = CreateWebhook(extPaymentProcessor.ExternalPaymentProcessorID, organization);
			}

			LongOperationManager.StartAsyncOperation(async cancellationToken =>
			{
				await manager.ProcessOnboardResponseAsync(responseStr, copy);

				if(!isHTTPSconnection)
					throw new PXOperationCompletedWithWarningException(PXMessages.LocalizeNoPrefix(Messages.WebhooksWorksOnlyWithHTTPS));

				if (webhook != null && !response.ClosedManually)
				{
					await manager.SubscribeWebhookAsync(extPaymentProcessor, webhook, orgUserData);
				}
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> onboardUser = null!;
		[PXUIField(DisplayName = "Onboard")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable OnboardUser(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			Save.Press();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var userDetail = PaymentProcessorUsers.Current;
			var userOrganization = PaymentProcessorOrganizations.Current;
			if (userDetail == null || userOrganization == null) return adapter.Get();

			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			var user = Users.PK.Find(this, userDetail.UserID);
			if (user?.State == UserStatus.Deactivated)
			{
				throw new PXException(Messages.DisableUserCannotOnboard);
			}


			var organization = Organization.PK.Find(this, userOrganization.OrganizationID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.CreateUserAsync(copy, organization, user).GetAwaiter().GetResult();
			});
			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> enableUser = null!;
		[PXUIField(DisplayName = "Activate")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable EnableUser(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			Save.Press();

			PaymentProcessorManager manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			APPaymentProcessorUser userDetail = PaymentProcessorUsers.Current;
			if (userDetail == null) return adapter.Get();

			var user = Users.PK.Find(this, userDetail.UserID);
			if (user?.State == UserStatus.Deactivated)
			{
				throw new PXException(Messages.UserIsNotActive);
			}

			var organization = Organization.PK.Find(this, userDetail.OrganizationID);
			var organizationUser = GetOrganizationUserData(userDetail.OrganizationID, userDetail.UserID);
			
			LongOperationManager.StartAsyncOperation(async cancellationToken =>
			{
				await manager.RestoreUserAsync(externalPaymentProcessor, organizationUser);

				await manager.UpdateUserAsync(externalPaymentProcessor, organization, user);
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> disableUser = null!;
		[PXUIField(DisplayName = "Deactivate")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable DisableUser(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			Save.Press();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var userDetail = PaymentProcessorUsers.Current;
			if (userDetail == null) return adapter.Get();

			var organizationUser = GetOrganizationUserData(userDetail.OrganizationID, userDetail.UserID); 

			PXLongOperation.StartOperation(this, () =>
			{
				manager.ArchiveUserAsync(externalPaymentProcessor, organizationUser).GetAwaiter().GetResult();
			});
			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> disableAccount = null!;
		[PXUIField(DisplayName = "Disable")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable DisableAccount(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			Save.Press();

			PaymentProcessorManager manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			APPaymentProcessorAccount account = PaymentProcessorAccounts.Current;
			if (account == null) return adapter.Get();

			var organization = Organization.PK.Find(this, account.OrganizationID);
			string localizedMsg = PXMessages.LocalizeFormatNoPrefix(
				Messages.DisableAccountConfirmation, organization.OrganizationCD);
			WebDialogResult res = ExternalPaymentProcessor.View.Ask(null,
				Messages.DisableAccountCaption,
				localizedMsg,
				MessageButtons.YesNo,
				new Dictionary<WebDialogResult, string>
				{
					{ WebDialogResult.Yes, Messages.Disable },
					{ WebDialogResult.No, ActionsMessages.Cancel }
				},
				MessageIcon.None);
			if (res != WebDialogResult.Yes)
			{
				return adapter.Get();
			}

			var organizationUser = GetOrganizationUserData(account.OrganizationID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.ArchiveBankAccountAsync(externalPaymentProcessor, account, organizationUser).GetAwaiter().GetResult(); ;
			});
			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> disableAccountUser = null!;
		[PXUIField(DisplayName = "Disable")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable DisableAccountUser(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();

			var externalOrganization = PaymentProcessorOrganizations.Current;
			if (externalOrganization == null) return adapter.Get();

			Save.Press();

			PaymentProcessorManager manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			APPaymentProcessorAccountUser accountUser = PaymentProcessorAccountUsers.Current;
			if (accountUser == null) return adapter.Get();

			APPaymentProcessorAccount account = PaymentProcessorAccounts.Current;
			if (account == null) return adapter.Get();

			var processorUser = GeUserByExtUserID(accountUser.ExternalUserID,
				externalPaymentProcessor.ExternalPaymentProcessorID,
				externalOrganization.OrganizationID);
			if (processorUser == null) return adapter.Get();

			var userName = Users.PK.Find(this, processorUser.UserID)?.DisplayName;
			string localizedMsg = PXMessages.LocalizeFormatNoPrefix(
				Messages.DisableAccountUserConfirmation, userName);

			WebDialogResult res = ExternalPaymentProcessor.View.Ask(null,
				Messages.DisableAccountUserCaption,
				localizedMsg,
				MessageButtons.YesNo,
				new Dictionary<WebDialogResult, string>
				{
					{ WebDialogResult.Yes, Messages.Disable },
					{ WebDialogResult.No, ActionsMessages.Cancel }
				},
				MessageIcon.None);
			if (res != WebDialogResult.Yes)
			{
				return adapter.Get();
			}

			var organizationUser = GetOrganizationUserData(account.OrganizationID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.ArchiveBankAccountUserAsync(externalPaymentProcessor, accountUser, organizationUser).GetAwaiter().GetResult(); ;
			});
			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> syncManageFundingAccounts = null!;
		[PXUIField(DisplayName = "", Visible = false)]
		[PXButton]
		public virtual IEnumerable SyncManageFundingAccounts(PXAdapter adapter)
		{
			var responseStr = adapter.CommandArguments;
			var extPaymentProcessor = ExternalPaymentProcessor.Current;
			if (extPaymentProcessor == null) return adapter.Get();

			var manager = GetPaymentProcessorManager(extPaymentProcessor.Type);
			var copy = CopyPaymentProcessor(extPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.ProcessFundingAccountsResponseAsync(responseStr, copy).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> refreshFundingAccounts = null!;
		[PXUIField(DisplayName = "Refresh Accounts")]
		[PXButton]
		public virtual IEnumerable RefreshFundingAccounts(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();
			var currentOrganization = PaymentProcessorOrganizations.Current;
			Save.Press();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);
			var organizationName = Organization.PK.Find(this, currentOrganization.OrganizationID)?.OrganizationName;
			var organizationUser = GetOrganizationUserData(currentOrganization.OrganizationID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.RefreshFundingAccountsAsync(copy, organizationUser).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> refreshFundingAccountUsers = null!;
		[PXUIField(DisplayName = "Refresh Accounts")]
		[PXButton]
		public virtual IEnumerable RefreshFundingAccountUsers(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();
			var currentOrganization = PaymentProcessorOrganizations.Current;
			Save.Press();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			var orgCopy = CopyOrganization(currentOrganization);
			PaymentProcessorSessionHelper.SetUserSessionStore(copy);
			var organizationName = Organization.PK.Find(this, currentOrganization.OrganizationID)?.OrganizationName;
			var organizationUser = GetOrganizationUserData(currentOrganization.OrganizationID);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.RefreshFundingAccountUsersAsync(copy, organizationUser).GetAwaiter().GetResult();
			});

			return adapter.Get();
		}

		public PXAction<APExternalPaymentProcessor> manageFundingAccounts = null!;
		[PXUIField(DisplayName = "Manage Accounts")]
		[PXButton]
		public virtual IEnumerable ManageFundingAccounts(PXAdapter adapter)
		{
			var externalPaymentProcessor = ExternalPaymentProcessor.Current;
			if (externalPaymentProcessor == null) return adapter.Get();
			var currentOrganization = PaymentProcessorOrganizations.Current;
			Save.Press();

			var manager = GetPaymentProcessorManager(externalPaymentProcessor.Type);
			var copy = CopyPaymentProcessor(externalPaymentProcessor);
			var userData = GetOrganizationUserData(currentOrganization.OrganizationID);

			PaymentProcessorSessionHelper.SetUserSessionStore(copy);

			LongOperationManager.StartAsyncOperation(cancellationToken =>
				manager.ManageFundingAccountsAsync(copy, userData)
			);

			return adapter.Get();
		}

		protected virtual void _(Events.FieldVerifying<APPaymentProcessorAccount.cashAccountID> e)
		{
			var currentAccount = (APPaymentProcessorAccount)e.Row;
			if (currentAccount == null) return;

			var newAccountID = (int?)e.NewValue;
			if (newAccountID == null)
			{
				PXUIFieldAttribute.SetWarning<APPaymentProcessorAccount.status>(e.Cache, currentAccount, null);
				return;
			}

			var cashAccount = CashAccount.PK.Find(this, newAccountID);

			if (!SupportedCurrencies.IsSupported(cashAccount.CuryID))
			{
				e.NewValue = cashAccount?.CashAccountCD;
				throw new PXSetPropertyException<APPaymentProcessorAccount.cashAccountID>(
					Messages.OnlyCurrencySupported);
			}

			APPaymentProcessorAccount mappedAccount = SelectFrom<APPaymentProcessorAccount>
				.Where<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID.FromCurrent>
					.And<APPaymentProcessorAccount.cashAccountID.IsEqual<@P.AsInt>>>
				.View.SelectWindowed(this, 0, 1, newAccountID);

			if (mappedAccount != null
				&& (mappedAccount.ExternalAccountID != currentAccount.ExternalAccountID
				|| mappedAccount.OrganizationID != currentAccount.OrganizationID))
			{
				var organization = Organization.PK.Find(this, currentAccount.OrganizationID);
				e.NewValue = cashAccount?.CashAccountCD;
				throw new PXSetPropertyException<APPaymentProcessorAccount.cashAccountID>(
					Messages.CashAccountAlreadyMapped, mappedAccount.ExternalAccountNumber, organization.OrganizationCD);
			}

			if (currentAccount.Status == AccountStatus.Pending)
			{
				string message = string.Format(Messages.CashAccountMappedToPendingAccount, cashAccount.CashAccountCD);
				PXUIFieldAttribute.SetWarning(e.Cache, currentAccount, nameof(APPaymentProcessorAccount.status), message);
			}
		}

		protected virtual void _(Events.RowSelected<APExternalPaymentProcessor> e)
		{
			var cache = e.Cache;
			var paymentProcessor = e.Row;
			if (paymentProcessor == null) return;

			var sandboxMode = paymentProcessor.IsProduction == false;

			PXUIFieldAttribute.SetWarning<APExternalPaymentProcessor.isProduction>(cache, paymentProcessor,
				sandboxMode ? Messages.ProcessorInSandboxMode : null);

			var isAnyOrganizationsWithExtId = GetOrganizationsWithExtId().Any();
			PXUIFieldAttribute.SetEnabled<APExternalPaymentProcessor.isProduction>(cache, paymentProcessor,
				!isAnyOrganizationsWithExtId);

			if (!PXAccess.FeatureInstalled<FeaturesSet.multiCompany>())
			{
				PaymentProcessorOrganizations.Cache.AllowInsert = false;
				PaymentProcessorOrganizations.Cache.AllowDelete = false;
			}
		}

		protected virtual void _(Events.RowPersisting<APExternalPaymentProcessor> e)
		{
			if (e.Row is not APExternalPaymentProcessor processor) return;

			if (!PXAccess.FeatureInstalled<FeaturesSet.multiCompany>()
				&& e.Operation.Command() != PXDBOperation.Delete)
			{
				int? orgID = PXAccess.GetParentOrganizationID(Accessinfo.BranchID);
				if (orgID == null) return;

				bool organizationDetail = PaymentProcessorOrganizations.Select()
					.RowCast<APPaymentProcessorOrganization>()
					.Where(i => i.OrganizationID == orgID).Any();

				if (organizationDetail == false)
				{
					APPaymentProcessorOrganization org = new()
					{
						OrganizationID = orgID,
						ExternalPaymentProcessorID = processor.ExternalPaymentProcessorID
					};
					PaymentProcessorOrganizations.Cache.Insert(org);
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<APExternalPaymentProcessor.isActive> e)
		{
			var newValue = (bool?)e.NewValue;
			if (newValue != true) return;

			var row = (APExternalPaymentProcessor)e.Row;
			if (row == null) return;

			if (row.Type == APExternalPaymentPocessorType.BillCom)
			{
				APExternalPaymentProcessor activePaymentProcessor = SelectFrom<APExternalPaymentProcessor>
					.Where<APExternalPaymentProcessor.isActive.IsEqual<True>
						.And<APExternalPaymentProcessor.type.IsEqual<@P.AsString>>>
					.View.SelectWindowed(this, 0, 1, row.Type);

				if (activePaymentProcessor != null
					&& activePaymentProcessor.ExternalPaymentProcessorID != row.ExternalPaymentProcessorID)
				{
					var displayValue = APExternalPaymentPocessorType.GetLabel(row.Type);
					throw new PXSetPropertyException<APExternalPaymentProcessor.isActive>(Messages.ExistsAnotherActiveEPP, displayValue);
				}
			}
		}

		protected virtual void _(Events.RowSelected<APPaymentProcessorOrganization> e)
		{
			var currentOrg = e.Row;
			if (currentOrg == null) return;

			bool isOnboarded = currentOrg.IsOnboarded == true;
			manageFundingAccounts.SetEnabled(isOnboarded);
			refreshFundingAccounts.SetEnabled(isOnboarded);
			refreshFundingAccountUsers.SetEnabled(isOnboarded);
			PaymentProcessorUsers.Cache.AllowInsert = isOnboarded;
			PXUIFieldAttribute.SetEnabled<APPaymentProcessorOrganization.organizationID>(e.Cache, currentOrg, (!isOnboarded && currentOrg.ExternalOrganizationID == null));
		}

		protected virtual void _(Events.RowSelected<APPaymentProcessorUser> e)
		{
			var currentUser = e.Row;
			if (currentUser == null) return;

			PXUIFieldAttribute.SetEnabled<APPaymentProcessorUser.userID>(e.Cache, currentUser,
				currentUser.Status == UserStatus.OnboardRequired);
		}

		protected virtual void _(Events.RowSelected<APPaymentProcessorAccount> e)
		{
			var cache = e.Cache;
			var currentAccount = e.Row;
			if (currentAccount == null) return;

			if (currentAccount.CashAccountID != null
				&& cache.GetStateExt<APPaymentProcessorAccount.status>(currentAccount) is PXFieldState cashAccountState
				&& cashAccountState.ErrorLevel < PXErrorLevel.Warning
				&& currentAccount.Status == AccountStatus.Pending)
			{
				var cashAccount = CashAccount.PK.Find(this, currentAccount.CashAccountID);
				string message = string.Format(Messages.CashAccountMappedToPendingAccount, cashAccount.CashAccountCD);
				PXUIFieldAttribute.SetWarning(cache, currentAccount, nameof(APPaymentProcessorAccount.status), message);
			}
		}

		protected virtual void _(Events.RowInserting<APPaymentProcessorOrganization> e)
		{
			var currentOrg = e.Row;
			if (currentOrg == null) return;

			Organization organization = Organization.PK.Find(this, currentOrg.OrganizationID);
			if (organization == null) return;

			Address organizationAddress = SelectFrom<Address>
					.InnerJoin<BAccount>
						.On<BAccount.bAccountID.IsEqual<Address.bAccountID>
							.And<BAccount.defAddressID.IsEqual<Address.addressID>>>
					.Where<
						Address.bAccountID.IsEqual<@P.AsInt>>.View.Select(this, organization.BAccountID);

			if (!SupportedCountries.IsSupported(organizationAddress.CountryID))
			{
				e.Cache.RaiseExceptionHandling<APPaymentProcessorOrganization.organizationID>(e.Row, organization.OrganizationCD,
						new PXException(Messages.CompanyDoesNotSupportCountry));
				e.Cancel = true;
			}

			foreach (APPaymentProcessorOrganization org in this.PaymentProcessorOrganizations.Select())
			{
				if (org.OrganizationID == currentOrg.OrganizationID)
				{
					e.Cache.RaiseExceptionHandling<APPaymentProcessorOrganization.organizationID>(e.Row, organization.OrganizationCD,
						new PXException(Messages.CompanyAlreadyAdded));
					e.Cancel = true;
				}
			}
		}

		protected virtual void _(Events.RowInserting<APPaymentProcessorUser> e)
		{
			var userDetail = e.Row;
			if (userDetail == null) return;

			Users user = Users.PK.Find(this, userDetail.UserID);
			APPaymentProcessorOrganization currentOrganization = this.PaymentProcessorOrganizations.Current;

			if (currentOrganization == null || OnboardingProcessScope.IsActive && OnboardingProcessScope.Parameters == currentOrganization.OrganizationID)
				return;

			if (currentOrganization.IsOnboarded != true)
			{
				e.Cache.RaiseExceptionHandling<APPaymentProcessorUser.userID>(e.Row, user.Username,
					new PXException(Messages.CannotAddUser));
				e.Cancel = true;
			}
			else
			{
				foreach (APPaymentProcessorUser existingUser in this.PaymentProcessorUsers.Select())
				{
					if (existingUser.UserID == userDetail.UserID)
					{
						e.Cache.RaiseExceptionHandling<APPaymentProcessorUser.userID>(e.Row, user.Username,
							new PXException(Messages.UserAlreadyAdded));
						e.Cancel = true;
					}
				}
			}
		}

		protected virtual void _(Events.RowDeleting<APPaymentProcessorUser> e)
		{
			var processorUser = e.Row;
			if (processorUser == null) return;

			if (processorUser.ExternalUserID != null && processorUser.Status != UserStatus.OnboardRequired)
			{
				throw new PXException(Messages.UserCannotBeDeleted);
			}
		}

		protected virtual void _(Events.RowDeleting<APPaymentProcessorOrganization> e)
		{
			var processorOrganization = e.Row;
			if (processorOrganization == null) return;

			if (processorOrganization.ExternalOrganizationID != null)
			{
				// Check if there are any not disabled accounts
				var account = SelectFrom<APPaymentProcessorAccount>
					.Where<APPaymentProcessorAccount.organizationID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<@P.AsString>>
					.And<APPaymentProcessorAccount.isActive.IsEqual<True>>>
					.View.SelectWindowed(this, 0, 1, processorOrganization.OrganizationID, processorOrganization.ExternalPaymentProcessorID);
				if (account?.Any() == true)
				{
					throw new PXException(Messages.CompanyAlreadyAdded);
				}

				// Check if there are any payments associated with this organization
				var payment = SelectFrom<APPayment>
					.Where<APPayment.externalOrganizationID.IsEqual<@P.AsString>>
					.View.SelectWindowed(this, 0, 1, processorOrganization.ExternalOrganizationID);
				if (payment?.Any() == true)
				{
					throw new PXException(Messages.CompanyAlreadyAdded);
				}
			}
		}

		internal virtual void RefreshProcessorOrganizationExternalId(Organization organization, ExternalOrganization extOrganization)
		{
			var organizationId = organization.OrganizationID;

			if (organizationId != null)
			{
				var organizationDetail = PaymentProcessorOrganizations.Select()
					.RowCast<APPaymentProcessorOrganization>()
					.Where(i => i.OrganizationID == organizationId)
					.FirstOrDefault();
				organizationDetail.ExternalOrganizationID = extOrganization.Id;
				PaymentProcessorOrganizations.Update(organizationDetail);
				Save.Press();
			}
		}

		public virtual void UpdateOrganizationUser(APPaymentProcessorUser paymentProcUser, ExternalUser extUser)
		{
			var organizationId = paymentProcUser.OrganizationID;
			if (organizationId == null) return;

			var userDetail = PaymentProcessorUsers.Select()
				.RowCast<APPaymentProcessorUser>()
				.Where(i => i.OrganizationID == organizationId && i.ExternalUserID == extUser.Id)
				.FirstOrDefault();

			if (userDetail != null)
			{
				userDetail.Status = extUser.Archived == true ? UserStatus.Deactivated : UserStatus.Onboarded;
				PaymentProcessorUsers.Update(userDetail);
				Save.Press();
			}
		}

		internal virtual void RefreshProcessorUserExternalId(APPaymentProcessorOrganization extOrganization, Users users, ExternalUser extUser)
		{
			var extUserId = extUser.Id;
			var paymentProc = ExternalPaymentProcessor.Current;
			var organizationId = extOrganization.OrganizationID;
			var userId = users.PKID;

			if (organizationId == null || userId == null) return;

			var userDetail = PaymentProcessorUsers.Select()
				.RowCast<APPaymentProcessorUser>()
				.Where(i => i.OrganizationID == organizationId && i.UserID == userId)
				.FirstOrDefault();

			if (userDetail == null && extUserId == null)
				return;

			if (userDetail == null)
			{
				var user = new APPaymentProcessorUser()
				{
					ExternalPaymentProcessorID = paymentProc.ExternalPaymentProcessorID,
					UserID = userId,
					ExternalUserID = extUserId,
					OrganizationID = organizationId,
					Status = extUserId == null
						? UserStatus.OnboardRequired
						: UserStatus.Onboarded
				};
				PaymentProcessorUsers.Insert(user);
			}
			else
			{
				userDetail.ExternalUserID = extUserId;
				userDetail.Status = extUserId == null
					? UserStatus.OnboardRequired
					: UserStatus.Onboarded;
				PaymentProcessorUsers.Update(userDetail);
			}
			Save.Press();
		}

		internal virtual void RefreshBankAccounts(IEnumerable<ExternalBankAccount> externalBankAccounts, APPaymentProcessorOrganization extOrganization)
		{
			var processor = ExternalPaymentProcessor.Current;
			if (processor?.ExternalPaymentProcessorID == null || extOrganization.OrganizationID == null)
				return;

			var organizationId = extOrganization.OrganizationID.Value;
			if (externalBankAccounts != null && externalBankAccounts.Count() > 0)
			{
				var storedAccounts = GetAccountsByOrganization(organizationId, processor.ExternalPaymentProcessorID);
		
				foreach (var externalBankAccount in externalBankAccounts)
				{
					var account = storedAccounts.FirstOrDefault(x => x.ExternalAccountID?.ToLower() == externalBankAccount.Id.ToLower() &&
					x.OrganizationID == organizationId);
					var isNew = account == null;
					account ??= new APPaymentProcessorAccount()
					{
						OrganizationID = organizationId,
						ExternalAccountID = externalBankAccount.Id,
					};
					account.Status = AccountStatus.GetStatusAsString(externalBankAccount.Status);
					account.ExternalAccountName = externalBankAccount.NameOnAccount;
					account.ExternalAccountNumber = externalBankAccount.AccountNumber;
					account.ExternalAccountRoutingNumber = externalBankAccount.RoutingNumber;
					account.ExternalAccountBank = externalBankAccount.BankName;
					account.ExternalAccountType = externalBankAccount.AccountType;
					account.IsActive = !externalBankAccount.Archived;

					if (isNew)
					{
						this.Caches[typeof(APPaymentProcessorAccount)].Insert(account);
					}
					else
					{
						this.Caches[typeof(APPaymentProcessorAccount)].Update(account);
					}
				}
			}
			Save.Press();
		}

		public virtual void UpdateBankAccount(APPaymentProcessorAccount extAccount, ExternalBankAccount extBankAcct)
		{
			var organizationId = extAccount.OrganizationID;
			if (organizationId == null) return;

			var accountDetail = PaymentProcessorAccounts.Select()
				.RowCast<APPaymentProcessorAccount>()
				.Where(i => i.OrganizationID == organizationId && i.ExternalAccountID == extBankAcct.Id)
				.FirstOrDefault();

			if (accountDetail != null)
			{
				accountDetail.Status = AccountStatus.GetStatusAsString(extBankAcct.Status);
				accountDetail.IsActive = !extBankAcct.Archived;
				PaymentProcessorAccounts.Update(accountDetail);
				Save.Press();
			}
		}

		public virtual void UpdateBankAccountUser(ExternalBankAccountUser extBankAcct)
		{
			var accountDetail = PaymentProcessorAccountUsers.Select()
				.RowCast<APPaymentProcessorAccountUser>()
				.Where(i => i.ExternalAccountID == extBankAcct.BankAccountId && i.ExternalID == extBankAcct.Id)
				.FirstOrDefault();

			if (accountDetail != null)
			{
				accountDetail.VerificationStatus = VerificationStatus.GetStatusAsString(extBankAcct.VerificationStatus);
				PaymentProcessorAccountUsers.Update(accountDetail);
				Save.Press();
			}
		}

		internal virtual void RefreshBankAccountUsers(IEnumerable<ExternalBankAccountUser> externalBankAccountUsers, APPaymentProcessorOrganization extOrganization)
		{
			if (extOrganization.OrganizationID == null)
				return;

			var organizationId = extOrganization.OrganizationID.Value;
			var processor = ExternalPaymentProcessor.Current;

			if (processor == null || processor.ExternalPaymentProcessorID == null)
				return;

			if (externalBankAccountUsers != null && externalBankAccountUsers.Count() > 0)
			{
				var storedAccountUsers = GetAccountUsersByOrganization(organizationId, processor.ExternalPaymentProcessorID);

				foreach (var externalBankAccountUser in externalBankAccountUsers)
				{
					var accountUser = storedAccountUsers.FirstOrDefault(x => x.ExternalID?.ToLower() == externalBankAccountUser.Id.ToLower());
					var isNew = accountUser == null;
					accountUser ??= new APPaymentProcessorAccountUser()
					{
						ExternalID = externalBankAccountUser.Id,
						OrganizationID = organizationId
					};
					accountUser.ExternalAccountID = externalBankAccountUser.BankAccountId;
					accountUser.ExternalUserID = externalBankAccountUser.UserId;
					accountUser.VerificationStatus = VerificationStatus.GetStatusAsString(externalBankAccountUser.VerificationStatus);

					if (isNew)
					{
						this.Caches[typeof(APPaymentProcessorAccountUser)].Insert(accountUser);
					}
					else
					{
						this.Caches[typeof(APPaymentProcessorAccountUser)].Update(accountUser);
					}
				}
			}
			Save.Press();
		}

		public virtual APPaymentProcessorUser AddPaymentProcessorUser(int organizationId, Guid userId)
		{
			var newUser = new APPaymentProcessorUser()
			{
				OrganizationID = organizationId,
				Status = UserStatus.OnboardRequired,
				UserID = userId
			};
			var result = PaymentProcessorUsers.Insert(newUser);
			Save.Press();
			return result;
		}

		internal virtual void UpdateOrganizationStatus(APPaymentProcessorOrganization organization, bool isOnboarded)
		{
			if (organization != null)
			{
				organization.IsOnboarded = isOnboarded;
				PaymentProcessorOrganizations.Update(organization);
				Save.Press();
			}
		}

		internal virtual void UpdateWebhookInfoForOrganization(APPaymentProcessorOrganization organization, WebHook webhook, ExternalWebhook externalWebhook)
		{
			organization.ExternalWebhookID = externalWebhook.Id;
			organization.WebhookID = webhook.WebHookID;
			organization.WebhookSecurityKey = externalWebhook.SecurityKey;
			PaymentProcessorOrganizations.Update(organization);
			Save.Press();
		}

		internal virtual void DeleteWebHookSubscription(APPaymentProcessorOrganization organization, ExternalWebhook externalWebhook)
		{
			Guid? webhookID = organization.WebhookID;

			WebhookMaint webhookGraph = PXGraph.CreateInstance<WebhookMaint>();

			WebHook subscription = SelectFrom<WebHook>
				.Where<WebHook.webHookID.IsEqual<@P.AsGuid>>
				.View.Select(this, webhookID).TopFirst;

			organization.ExternalWebhookID = null;
			organization.WebhookID = null;
			organization.WebhookSecurityKey = null;
			PaymentProcessorOrganizations.Update(organization);

			webhookGraph.Webhook.Delete(subscription);
			webhookGraph.Save.Press();

			Save.Press();
		}

		internal APPaymentProcessorOrganization? GetOrganizationByExtOrganizationId(string externalOrgId)
		{
			var organization = SelectFrom<APPaymentProcessorOrganization>
				.Where<APPaymentProcessorOrganization.externalOrganizationID.IsEqual<@P.AsString>>
				.View.Select(this, externalOrgId).FirstOrDefault();

			return organization;
		}

		internal APPaymentProcessorUser? GeUserByExtUserID(string? externalUserId,
			string? externalPaymentProcessorId, int? organizationId)
		{
			if (externalUserId == null || externalPaymentProcessorId == null || organizationId == null)
				return null;

			var user = SelectFrom<APPaymentProcessorUser>
				.Where<APPaymentProcessorUser.externalUserID.IsEqual<@P.AsString>
				.And<APPaymentProcessorUser.externalPaymentProcessorID.IsEqual<@P.AsString>>
				.And<APPaymentProcessorUser.organizationID.IsEqual<@P.AsInt>>>
				.View.Select(this, externalUserId, externalPaymentProcessorId, organizationId).FirstOrDefault();

			return user;
		}

		internal IEnumerable<APPaymentProcessorAccount> GetAccountsByOrganization(int organizationId, string externalPaymentProcessorId)
		{
			return SelectFrom<APPaymentProcessorAccount>.Where<APPaymentProcessorAccount.organizationID.IsEqual<@P.AsInt>
				.And<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<@P.AsString>>>
				.View.Select(this, organizationId, externalPaymentProcessorId).RowCast<APPaymentProcessorAccount>();
		}

		internal IEnumerable<APPaymentProcessorAccountUser> GetAccountUsersByOrganization(int organizationId, string externalPaymentProcessorId)
		{
			return SelectFrom<APPaymentProcessorAccountUser>.Where<APPaymentProcessorAccountUser.organizationID.IsEqual<@P.AsInt>
				.And<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<@P.AsString>>>
				.View.Select(this, organizationId, externalPaymentProcessorId).RowCast<APPaymentProcessorAccountUser>();
		}

		protected virtual PaymentProcessorManager GetPaymentProcessorManager(string type)
		{
			return PaymentProcessorManagerProvider(type);
		}

		private IEnumerable<APPaymentProcessorOrganization> GetOrganizationsWithExtId()
		{
			return PaymentProcessorOrganizations.Select().RowCast<APPaymentProcessorOrganization>()
				.Where(i => i.ExternalOrganizationID != null);
		}

		private APExternalPaymentProcessor CopyPaymentProcessor(APExternalPaymentProcessor processor)
		{
			return (APExternalPaymentProcessor)ExternalPaymentProcessor.Cache.CreateCopy(processor);
		}

		private APPaymentProcessorOrganization CopyOrganization(APPaymentProcessorOrganization organization)
		{
			return (APPaymentProcessorOrganization)PaymentProcessorOrganizations.Cache.CreateCopy(organization);
		}

		private OrganizationUserData GetOrganizationUserData(int? organizationId, Guid? userId)
		{
			return new OrganizationUserData() { OrganizationId = organizationId, UserId = userId };
		}

		private OrganizationUserData GetOrganizationUserData(int? organizationId)
		{
			return new OrganizationUserData() { OrganizationId = organizationId };
		}
	}
}

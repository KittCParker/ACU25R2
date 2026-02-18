#nullable enable
using System;
using System.Collections;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.Common;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CS;
using PX.SM;
using PX.Web.UI;
namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class MyProfileMaintEPPExt : PXGraphExtension<MyProfileMaint>
	{
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class MyProfileMaintExternalPaymentProcessorHelper : ExternalPaymentProcessorHelper<MyProfileMaint> { }

		[InjectDependency]
		internal Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider { get; set; } = null!;

		public SelectFrom<APPaymentProcessorAccount>
		.InnerJoin<APPaymentProcessorAccountUser>
			.On<APPaymentProcessorAccount.externalAccountID.IsEqual<APPaymentProcessorAccountUser.externalAccountID>
				.And<APPaymentProcessorAccount.organizationID.IsEqual<APPaymentProcessorAccountUser.organizationID>
				.And<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<APPaymentProcessorAccountUser.externalPaymentProcessorID>>>>
		.InnerJoin<APPaymentProcessorUser>
			.On<APPaymentProcessorAccountUser.externalUserID.IsEqual<APPaymentProcessorUser.externalUserID>
				.And<APPaymentProcessorAccountUser.organizationID.IsEqual<APPaymentProcessorUser.organizationID>>
				.And<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<APPaymentProcessorUser.externalPaymentProcessorID>>>
		.InnerJoin<APExternalPaymentProcessor>
			.On<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID>>
		.Where<APPaymentProcessorUser.userID.IsEqual<AccessInfo.userID.FromCurrent>
			.And<APPaymentProcessorAccount.status.IsIn<AccountStatus.active, AccountStatus.pending>
			.And<APPaymentProcessorAccountUser.verificationStatus.IsNotEqual<VerificationStatus.undefined>>>
			.And<APExternalPaymentProcessor.isActive.IsEqual<True>>>
		.OrderBy<APPaymentProcessorAccount.externalAccountBank.Asc,
			APPaymentProcessorAccount.externalAccountType.Asc>
		.View PaymentProcessorAccounts = null!;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		public PXAction<Users> manageFundingAccounts = null!;
		[PXUIField(DisplayName = "Verify")]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable ManageFundingAccounts(PXAdapter adapter)
		{
			IEnumerable ret = adapter.Get();

			APPaymentProcessorAccount extAccount = PaymentProcessorAccounts.Current;
			if (extAccount == null) return ret;

			(APExternalPaymentProcessor, APPaymentProcessorOrganization) result = Base.FindImplementation<MyProfileMaintExternalPaymentProcessorHelper>()
				.GetExternalProcessorWithOrganizationDetails(extAccount);
			APExternalPaymentProcessor extProcessor = result.Item1;
			APPaymentProcessorOrganization extOrganization = result.Item2;

			CheckFundingAccountUserNotVerified(extAccount, extProcessor);

			PaymentProcessorManager manager = PaymentProcessorManagerProvider(extProcessor.Type);

			PaymentProcessorSessionHelper.SetUserSessionStore(extProcessor);

			Base.LongOperationManager.StartAsyncOperation(cancellationToken =>
			{
				OrganizationUserData organizationUser = new OrganizationUserData() { OrganizationId = extOrganization.OrganizationID };
				return manager.FundingAccountUserVerificationAsync(extProcessor, organizationUser);
			});
			return ret;
		}

		protected virtual void CheckFundingAccountUserNotVerified(APPaymentProcessorAccount extAccount, APExternalPaymentProcessor extProcessor)
		{
			Users user = Base.UserProfile.Current;
			APPaymentProcessorUser orgUser = APPaymentProcessorUser.PK.Find(Base, extAccount.ExternalPaymentProcessorID!, extAccount.OrganizationID, user?.PKID);
			APPaymentProcessorAccountUser accountUser = Base.FindImplementation<MyProfileMaintExternalPaymentProcessorHelper>()
				.GetExternalProcessorAccountUser(extProcessor, extAccount?.ExternalAccountID, orgUser?.ExternalUserID);

			if (accountUser?.Status == AccountUserStatus.Verified)
			{
				throw new PXException(Messages.FundingAccountAlreadyVerified);
			}
		}

		[Obsolete("MyProfileMaintEPPExt.SyncManageFundingAccounts() is obsolete and will be removed in Acumatica 2026 R1. Use " + nameof(SyncUserVerification) + " instead.")]
		public PXAction<APExternalPaymentProcessor> syncManageFundingAccounts = null!;
		[PXUIField(DisplayName = "", Visible = false)]
		[PXButton]
		public virtual IEnumerable SyncManageFundingAccounts(PXAdapter adapter)
		{
			return SyncUserVerification(adapter);
		}

		public PXAction<APExternalPaymentProcessor> syncUserVerification = null!;
		[PXUIField(DisplayName = "", Visible = false)]
		[PXButton]
		public virtual IEnumerable SyncUserVerification(PXAdapter adapter)
		{
			string responseStr = adapter.CommandArguments;
			IEnumerable ret = adapter.Get();

			APPaymentProcessorAccount extAccount = PaymentProcessorAccounts.Current;
			if (extAccount == null) return ret;

			(APExternalPaymentProcessor, APPaymentProcessorOrganization) result = Base.FindImplementation<MyProfileMaintExternalPaymentProcessorHelper>()
				.GetExternalProcessorWithOrganizationDetails(extAccount);
			APExternalPaymentProcessor extProcessor = result.Item1;
			PaymentProcessorManager manager = PaymentProcessorManagerProvider(extProcessor.Type);

			PaymentProcessorSessionHelper.SetUserSessionStore(extProcessor);

			Base.LongOperationManager.StartAsyncOperation(Base.UID, async cancellationToken =>
			{
				await manager.ProcessUserVerificationResponseAsync(responseStr, extProcessor);
			});

			return adapter.Get();
		}

		public override void Initialize()
		{
			base.Initialize();
			PaymentProcessorAccounts.AllowUpdate = false;
		}

		protected virtual void _(Events.RowSelected<Users> e)
		{
			Users? row = e.Row;
			if (row == null) return;

			bool hasRows = PaymentProcessorAccounts.Select().Count > 0;

			manageFundingAccounts.SetEnabled(hasRows);
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Company", Visible = true)]
		protected virtual void _(Events.CacheAttached<APPaymentProcessorAccount.organizationID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Account Status", Visible = true)]
		protected virtual void _(Events.CacheAttached<APPaymentProcessorAccount.status> e) { }
	}
}

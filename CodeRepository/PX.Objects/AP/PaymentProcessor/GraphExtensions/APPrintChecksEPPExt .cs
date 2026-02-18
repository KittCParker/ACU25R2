#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.Common;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;
using PX.Web.UI;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class APPrintChecksEPPExt : PXGraphExtension<APPrintChecks>
	{
		[InjectDependency]
		internal Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider { get; set; } = null!;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		[InjectDependency]
		internal ICurrentUserInformationProvider CurrentUserInformationProvider { get; set; } = null!;

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class APPrintChecksExternalPaymentProcessorHelper : ExternalPaymentProcessorHelper<APPrintChecks> { }

		public SelectFrom<APExternalPaymentProcessor>
				.InnerJoin<PaymentMethod>
					.On<PaymentMethod.externalPaymentProcessorID.IsEqual<APExternalPaymentProcessor.externalPaymentProcessorID>>
				.Where<PaymentMethod.paymentMethodID.IsEqual<PrintChecksFilter.payTypeID.FromCurrent>>
				.View CurrentExternalPaymentProcessor = null!;

		public PXAction<PrintChecksFilter> verifyFundingAccounts = null!;
		[PXButton]
		[PXUIField(DisplayName = "Verify Funding Account")]
		public virtual IEnumerable VerifyFundingAccounts(PXAdapter adapter)
		{
			PrintChecksFilter filter = Base.Filter.Current;
			IEnumerable ret = adapter.Get();
			if (filter == null) return ret;

			int? cashAccountId = filter.PayAccountID;
			if (cashAccountId == null) return ret;

			PaymentMethod? paymentMethod = Base.paymenttype.SelectSingle();
			if (paymentMethod.ExternalPaymentProcessorID == null) return ret;

			string extProcessorId = paymentMethod.ExternalPaymentProcessorID;

			CashAccount cashAccount = CashAccount.PK.Find(Base, cashAccountId);

			Branch branch = Branch.PK.Find(Base, cashAccount.BranchID);
			if (branch.OrganizationID == null) return ret;

			(APExternalPaymentProcessor, APPaymentProcessorOrganization) result = Base
				.FindImplementation<ExternalPaymentProcessorHelper<APPrintChecks>>()
				.GetExternalProcessorWithOrganization(extProcessorId, branch.OrganizationID.Value);

			APExternalPaymentProcessor extProcessor = result.Item1;
			PaymentProcessorManager manager = PaymentProcessorManagerProvider(extProcessor.Type);

			PaymentProcessorSessionHelper.SetUserSessionStore(extProcessor);

			Base.LongOperationManager.StartAsyncOperation(cancellationToken =>
			{
				OrganizationUserData organizationUser = new OrganizationUserData() { OrganizationId = branch.OrganizationID };
				return manager.FundingAccountUserVerificationAsync(extProcessor, organizationUser);
			});
			return ret;
		}

		[Obsolete("APPrintChecksEPPExt.SyncManageFundingAccounts() is obsolete and will be removed in Acumatica 2026 R1. Use "+ nameof(SyncUserVerification) +" instead.")]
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
			PrintChecksFilter filter = Base.Filter.Current;
			IEnumerable ret = adapter.Get();
			if (filter == null) return ret;

			int? cashAccountId = filter.PayAccountID;
			if (cashAccountId == null) return ret;

			PaymentMethod? paymentMethod = Base.paymenttype.SelectSingle();
			if (paymentMethod.ExternalPaymentProcessorID == null) return ret;

			APExternalPaymentProcessor extProcessor = APExternalPaymentProcessor.PK
				.Find(Base, paymentMethod.ExternalPaymentProcessorID!);

			PaymentProcessorManager manager = PaymentProcessorManagerProvider(extProcessor.Type);

			PaymentProcessorSessionHelper.SetUserSessionStore(extProcessor);

			Base.LongOperationManager.StartAsyncOperation(Base.UID, async cancellationToken =>
			{
				await manager.ProcessUserVerificationResponseAsync(responseStr, extProcessor);
			});

			return adapter.Get();
		}

		public PXAction<PrintChecksFilter> syncShowMfa = null!;
		[PXUIField(DisplayName = "", Visible = false)]
		[PXButton]
		public virtual IEnumerable SyncShowMfa(PXAdapter adapter)
		{
			var filter = Base.Filter.Current;
			var responseStr = adapter.CommandArguments;
			var paymentMethod = Base.paymenttype.SelectSingle();
			var externalProcessor = APExternalPaymentProcessor.PK.Find(Base, paymentMethod?.ExternalPaymentProcessorID);

			var manager = GetPaymentProcessorManager(externalProcessor.Type);
			PaymentProcessorSessionHelper.SetUserSessionStore(externalProcessor);
			var mfaResult = manager.ProcessMfaResponse(responseStr, externalProcessor);
			filter.MfaResult = mfaResult;
			var action = Base.Actions[mfaResult.InitialAction];
			action.Press();

			return adapter.Get();
		}

		#region Events

		protected virtual void _(Events.RowSelected<PrintChecksFilter> e)
		{
			if (e.Row == null) return;
			if (Base.paymenttype.Current == null) return;

			PXCache cache = e.Cache;
			PrintChecksFilter? row = e.Row;
			if (row == null) return;

			PXUIFieldAttribute.SetVisible<APExternalPaymentProcessor.disclaimerMessage>(CurrentExternalPaymentProcessor.Cache, CurrentExternalPaymentProcessor.Current, Base.paymenttype.Current.PaymentType == PaymentMethodType.ExternalPaymentProcessor);
			PaymentMethod paymentMethod = Base.paymenttype.SelectSingle();
			if (paymentMethod.PaymentType == PaymentMethodType.ExternalPaymentProcessor
				&& paymentMethod.ExternalPaymentProcessorID != null)
			{
				APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, paymentMethod.ExternalPaymentProcessorID);

				var isSandbox = externalProcessor.IsProduction == false;
				cache.RaiseExceptionHandling(nameof(PrintChecksFilter.PayTypeID), row, null,
					isSandbox ? new PXSetPropertyException(row, Messages.ProcessorInSandboxMode, PXErrorLevel.Warning)
					: null);
			}
		}

		protected virtual void _(Events.FieldVerifying<PrintChecksFilter.payTypeID> e)
		{
			string? newValue = (string?)e.NewValue;
			PrintChecksFilter? row = e.Row as PrintChecksFilter;
			if (row == null) return;

			if (newValue != null)
			{
				PaymentMethod payMethod = PaymentMethod.PK.Find(Base, newValue);

				if (payMethod != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					if (externalProcessor.IsActive == false)
					{
						throw new PXSetPropertyException(row, PXMessages.LocalizeNoPrefix(Messages.DisabledPaymentProcessor), PXErrorLevel.Error);
					}
				}
			}
		}
		protected virtual void _(Events.FieldVerifying<PrintChecksFilter.payAccountID> e)
		{
			int? newValue = (int?)e.NewValue;
			PrintChecksFilter? row = e.Row as PrintChecksFilter;
			if (row == null) return;

			if (newValue != null)
			{
				string? msg = null;
				PaymentMethod payMethod = PaymentMethod.PK.Find(Base, row?.PayTypeID);

				if (row?.PayTypeID != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					CashAccount cashAccount = CashAccount.PK.Find(Base, newValue);

					Branch branch = Branch.PK.Find(Base, cashAccount?.BranchID);
					Organization organization = Organization.PK.Find(Base, branch?.OrganizationID);
					APPaymentProcessorAccount extenalAccount = Base.FindImplementation<ExternalPaymentProcessorHelper<APPrintChecks>>().GetExternalProcessorAccount(cashAccount, branch, externalProcessor);
					APPaymentProcessorUser orgUser = APPaymentProcessorUser.PK.Find(Base, externalProcessor?.ExternalPaymentProcessorID, branch?.OrganizationID, CurrentUserInformationProvider.GetUserId());
					APPaymentProcessorAccountUser accountUser = Base.FindImplementation<ExternalPaymentProcessorHelper<APPrintChecks>>().GetExternalProcessorAccountUser(externalProcessor, extenalAccount?.ExternalAccountID, orgUser?.ExternalUserID);
					string userName = CurrentUserInformationProvider.GetUserName();

					if (orgUser == null)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedOrgUser, organization?.OrganizationCD, userName);
					}
					else if (orgUser?.Status != UserStatus.Onboarded)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.UserNotOnBoardedForPayment, organization?.OrganizationCD, userName);
					}

					else if (extenalAccount == null)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedFundingAccount, cashAccount?.CashAccountCD);
					}
					else if (extenalAccount?.Status != AccountStatus.Active && extenalAccount?.Status != AccountStatus.Pending)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToDeletedAccount, cashAccount?.CashAccountCD);
					}
					else if (accountUser == null)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedFundingAccountUser, organization?.OrganizationCD, externalProcessor?.ExternalPaymentProcessorID);
					}

					if (!string.IsNullOrEmpty(msg))
					{
						e.NewValue = cashAccount?.CashAccountCD;
						throw new PXSetPropertyException(row, msg, PXErrorLevel.Error);
					}
				}
			}
		}

		protected virtual void _(Events.RowSelected<PrintChecksFilter> e, PXRowSelected baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			PrintChecksFilter? checkFilter = e.Row;
			if (checkFilter == null) return;

			bool errorOnCashAccount = !string.IsNullOrEmpty(PXUIFieldAttribute.GetErrorOnly<PrintChecksFilter.payAccountID>(e.Cache, checkFilter));
			if (errorOnCashAccount)
			{
				Base.APPaymentList.SetProcessEnabled(false);
				Base.APPaymentList.SetProcessAllEnabled(false);
			}

			PaymentMethod paymentMethod = Base.paymenttype.SelectSingle();
			bool fundingsAccountsVisible = PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
			bool fundingsAccountsEnabled = paymentMethod != null
				&& paymentMethod.PaymentType == PaymentMethodType.ExternalPaymentProcessor
				&& paymentMethod.ExternalPaymentProcessorID != null
				&& checkFilter.PayAccountID != null
				&& !errorOnCashAccount;

			if (fundingsAccountsVisible && fundingsAccountsEnabled)
			{
				fundingsAccountsEnabled = !IsAccountUserVerified(checkFilter, paymentMethod!);
			}

			verifyFundingAccounts.SetEnabled(fundingsAccountsEnabled);
			verifyFundingAccounts.SetVisible(fundingsAccountsVisible);
		}

		protected virtual bool IsAccountUserVerified(PrintChecksFilter checkFilter, PaymentMethod paymentMethod)
		{
			APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, paymentMethod?.ExternalPaymentProcessorID!);
			CashAccount cashAccount = CashAccount.PK.Find(Base, checkFilter.PayAccountID);
			Branch branch = Branch.PK.Find(Base, cashAccount?.BranchID);
			APPaymentProcessorAccount extenalAccount = Base.FindImplementation<ExternalPaymentProcessorHelper<APPrintChecks>>().GetExternalProcessorAccount(cashAccount, branch, externalProcessor);
			APPaymentProcessorUser orgUser = APPaymentProcessorUser.PK.Find(Base, externalProcessor.ExternalPaymentProcessorID!, branch?.OrganizationID, CurrentUserInformationProvider.GetUserId());
			APPaymentProcessorAccountUser accountUser = Base.FindImplementation<ExternalPaymentProcessorHelper<APPrintChecks>>().GetExternalProcessorAccountUser(externalProcessor, extenalAccount?.ExternalAccountID, orgUser?.ExternalUserID);

			return accountUser?.Status == AccountUserStatus.Verified;
		}

		#endregion

		#region Actions
		/// Overrides <seealso cref="APPrintChecks.SetPaymentProcessingDelegate"/>
		[PXOverride]
		[PXInternalUseOnly]
		public void SetPaymentProcessingDelegate(PrintChecksFilter filter, PaymentMethod paymentMethod, bool isImport,
			Action<PrintChecksFilter, PaymentMethod, bool> baseHandler)
		{
			if (paymentMethod is {PaymentType: PaymentMethodType.ExternalPaymentProcessor, ExternalPaymentProcessorID: not null})
			{
				Base.APPaymentList.SetAsyncProcessDelegate((list, cancellationToken) =>
				{
					APPrintChecks graph = PXGraph.CreateInstance<APPrintChecks>();
					graph.IsImport = isImport;
					return graph.FindImplementation<APPrintChecksEPPExt>().PrintPaymentsAsync(list, filter, paymentMethod);
				});
			}
			else
			{
				baseHandler.Invoke(filter, paymentMethod, isImport);
			}
		}

		private async Task PrintPaymentsAsync(List<APPayment> list, PrintChecksFilter filter, PaymentMethod paymentMethod)
		{
			var mfaResult = filter.MfaResult;

			filter.MfaResult = null;

			if (list.Count == 0) return;

			if (paymentMethod?.UseForAP == true)
			{
				APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, paymentMethod?.ExternalPaymentProcessorID);

				if (externalProcessor?.IsActive == false)
				{
					throw new PXException(Messages.DisabledPaymentProcessor);
				}

				if (mfaResult != null && paymentMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor
						&& paymentMethod?.ExternalPaymentProcessorID != null && externalProcessor?.IsActive == true)
				{
					SetSessionStoreFromMfaResult(externalProcessor, mfaResult);
					CashAccount cashAccount = CashAccount.PK.Find(Base, filter.PayAccountID);
					Branch branch = Branch.PK.Find(Base, cashAccount?.BranchID);

					APPaymentEntry graph = PXGraph.CreateInstance<APPaymentEntry>();
					APPaymentEntryEPPExt graphExt = graph.GetExtension<APPaymentEntryEPPExt>();

					foreach (APPayment pmt in list)
					{
						APPayment payment = pmt;
						PXProcessing<APPayment>.SetCurrentItem(payment);
						try
						{
							payment = graph.Document.Search<APPayment.refNbr>(payment.RefNbr, payment.DocType);

							if (payment != null)
							{
								await graphExt.ProcessPaymentInEPPAsync(externalProcessor, payment, branch?.OrganizationID);
								PXProcessing<APPayment>.SetProcessed();
							}
						}
						catch (Exception ex)
						{
							PXProcessing<APPayment>.SetError(ex.Message);
						}
					}
				}
			}
		}
		#endregion
		protected virtual PaymentProcessorManager GetPaymentProcessorManager(string type)
		{
			return PaymentProcessorManagerProvider(type);
		}

		private void SetSessionStoreFromMfaResult(APExternalPaymentProcessor extProcessor, MfaResponse mfaResponse)
		{
			extProcessor.UserSessionStore = new UserSessionStore() {
				UserSessionIdForOrganization = new Dictionary<string, string>() { { mfaResponse.OrganizationId, mfaResponse.SessionId } }
			};
		}
	}
}

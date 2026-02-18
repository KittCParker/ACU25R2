#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.Common;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.PaymentProcessor.Data;

using PaymentProcessorVerificationStatus = PX.PaymentProcessor.Data.VerificationStatus;

namespace PX.Objects.AP.PaymentProcessor
{
	public class APPaymentProcessingWithWidget :
		 PXFilteredProcessingJoin<APPayment, PrintChecksFilter,
			InnerJoin<Vendor, On<Vendor.bAccountID, Equal<APPayment.vendorID>>>,
			Where<boolTrue, Equal<boolTrue>>,
			OrderBy<Asc<Vendor.acctName, Asc<APPayment.refNbr>>>>
	{
		[InjectDependency]
		public Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider
		{
			get;
			set;
		} = null!;

		public APPaymentProcessingWithWidget(PXGraph graph) : base(graph)
		{
		}

		public APPaymentProcessingWithWidget(PXGraph graph, Delegate handler) : base(graph, handler)
		{
		}

		private const string ProcessAction = "Process";
		private const string ProcessAllAction = "ProcessAll";

		private async Task ShowWidgetAsync(APExternalPaymentProcessor extProcessor, Branch branch, string actionName)
		{
			var manager = PaymentProcessorManagerProvider(extProcessor.Type);
			var orgUser = new OrganizationUserData() { OrganizationId = branch.OrganizationID };
			await manager.ShowMfaAsync(extProcessor, orgUser, actionName);
		}

		private async Task<ExternalBankAccount> VerifyFundingAccountAsync(APExternalPaymentProcessor extProcessor, APPaymentProcessorAccount extenalAccount, Branch branch)
		{
			var manager = PaymentProcessorManagerProvider(extProcessor.Type);
			var organizationUser = new OrganizationUserData() { OrganizationId = branch.OrganizationID };
			return await manager.GetBankAccountDetailsAsync(extProcessor, extenalAccount, organizationUser);
		}

		private async Task<MfaResponse> GetMfaSessionDetailAsync(APExternalPaymentProcessor extProcessor, Branch branch)
		{
			var manager = PaymentProcessorManagerProvider(extProcessor.Type);
			var organizationUser = new OrganizationUserData() { OrganizationId = branch.OrganizationID };
			return await manager.GetSessionDetailsAsync(extProcessor, organizationUser);
		}

		private async Task VerifyFundingAccountUserAsync(APExternalPaymentProcessor extProcessor, Branch branch, APPaymentProcessorAccount extBankAccount)
		{
			var manager = PaymentProcessorManagerProvider(extProcessor.Type);
			var organizationUser = new OrganizationUserData() { OrganizationId = branch.OrganizationID };
			List<ExternalBankAccountUser> response = (await manager.GetUserBankAccountsAsync(extProcessor, extBankAccount, organizationUser)).ToList();
			ExternalBankAccountUser userStatus = response.FirstOrDefault();
			VerifyAccoutUserResponse(userStatus, extProcessor, branch);
		}

		protected virtual void VerifyAccoutUserResponse(ExternalBankAccountUser userStatus, APExternalPaymentProcessor externalProcessor, Branch branch)
		{
			GL.DAC.Organization organization = GL.DAC.Organization.PK.Find(_Graph, branch?.OrganizationID);
			if (userStatus == null)
			{
				throw new PXException(Messages.NotMappedFundingAccountUser, organization.OrganizationCD.Trim());
			}
			else if (userStatus.VerificationStatus == PaymentProcessorVerificationStatus.Undefined)
			{
				throw new PXException(Messages.DisableFundingAccountUser, organization?.OrganizationCD.Trim());
			}
			if (userStatus.VerificationStatus != PaymentProcessorVerificationStatus.Verified)
			{
				throw new PXException(Messages.NotVerifiedFundingAccountUser, organization?.OrganizationCD.Trim());
			}
		}

		protected virtual void VerifyBankAccoutRespnse(APExternalPaymentProcessor externalProcessor, CashAccount cashAccount, Branch branch, ExternalBankAccount response)
		{
			if (response == null || response?.Archived == true || response?.Verified != true)
			{
				throw new PXException(Messages.CashAccountMappedToDeletedAccount, cashAccount.CashAccountCD);
			}
		}

		[PXProcessButton]
		[PXUIField(DisplayName = ActionsMessages.Process, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		protected override IEnumerable Process(PXAdapter adapter)
		{
			var filter = _Filter.SelectSingle() as PrintChecksFilter;
			if (filter == null)
				return base.Process(adapter); 

			PaymentMethod paymentMethod = PaymentMethod.PK.Find(_Graph, filter.PayTypeID);
			if (paymentMethod == null || paymentMethod.ExternalPaymentProcessorID == null)
				return base.Process(adapter);

			APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(_Graph, paymentMethod.ExternalPaymentProcessorID);

			if (paymentMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor
					&& paymentMethod?.ExternalPaymentProcessorID != null)
			{
				PerformVerificationBeforeProcess(filter, externalProcessor, ProcessAction);
			}
			return base.Process(adapter);
		}

		[PXProcessButton]
		[PXUIField(DisplayName = ActionsMessages.ProcessAll, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		protected override IEnumerable ProcessAll(PXAdapter adapter)
		{
			var filter = _Filter.SelectSingle() as PrintChecksFilter;

			PaymentMethod paymentMethod = PaymentMethod.PK.Find(_Graph, filter.PayTypeID);
			APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(_Graph, paymentMethod?.ExternalPaymentProcessorID);

			if (paymentMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor
					&& paymentMethod?.ExternalPaymentProcessorID != null)
			{
				PerformVerificationBeforeProcess(filter, externalProcessor, ProcessAllAction);
			}

			return base.ProcessAll(adapter);
		}

		protected virtual void PerformVerificationBeforeProcess(PrintChecksFilter filter, APExternalPaymentProcessor externalProcessor, string actionName)
		{
			if (externalProcessor?.IsActive == false)
			{
				throw new PXException(Messages.DisabledPaymentProcessor);
			}

			CashAccount cashAccount = CashAccount.PK.Find(_Graph, filter.PayAccountID);
			Branch branch = Branch.PK.Find(_Graph, cashAccount?.BranchID);
			APPaymentProcessorAccount externalAccount = GetExternalProcessorAccount(cashAccount, branch, externalProcessor);

			if (externalAccount == null)
			{
				PXSetPropertyException exception = new PXSetPropertyException(filter, PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToDeletedAccount, cashAccount?.CashAccountCD), PXErrorLevel.Error);
				_Filter.Cache.RaiseExceptionHandling<PrintChecksFilter.payAccountID>(filter, cashAccount?.CashAccountCD, exception);
				throw exception;
			}

			if (branch != null && externalAccount != null)
			{
				if (filter.MfaResult == null)
				{
					PaymentProcessorSessionHelper.SetUserSessionStore(externalProcessor);

					filter.MfaResult = _Graph.LongOperationManager.Await(async _ =>
					{
						ExternalBankAccount response = await VerifyFundingAccountAsync(externalProcessor, externalAccount, branch);
						VerifyBankAccoutRespnse(externalProcessor, cashAccount, branch, response);
						await VerifyFundingAccountUserAsync(externalProcessor, branch, externalAccount);
						MfaResponse mfaStatus = await GetMfaSessionDetailAsync(externalProcessor, branch);

						if (mfaStatus?.Status != MfaStatus.Passed)
						{
							await ShowWidgetAsync(externalProcessor, branch, actionName);
							throw new InvalidOperationException("Previous method should have thrown an exception");
						}

						return mfaStatus;
					});

					DoNotCheckPrevOperation = true;
				}
				else
				{
					DoNotCheckPrevOperation = true;
				}
			}
		}
		protected virtual APPaymentProcessorAccount GetExternalProcessorAccount(CashAccount cashAccount, GL.Branch branch, APExternalPaymentProcessor externalProcessor)
		{
			return SelectFrom<APPaymentProcessorAccount>
				.Where<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorAccount.organizationID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorAccount.cashAccountID.IsEqual<@P.AsInt>>>>
				.View
				.Select(_Graph, externalProcessor?.ExternalPaymentProcessorID, branch?.OrganizationID, cashAccount?.CashAccountID);
		}
	}

	public class HelperGraph : PXGraph<HelperGraph>
	{
	}
}

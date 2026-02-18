#nullable enable
using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CA;
using PX.Objects.CS;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class APPayBillsEPPExt : PXGraphExtension<APPayBills>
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
		public class APPayBillsExternalPaymentProcessorHelper : ExternalPaymentProcessorHelper<APPayBills> { }

		protected virtual void _(Events.FieldVerifying<PayBillsFilter.payTypeID> e)
		{
			if (e.Row is not PayBillsFilter)
				return;

			string? newValue = (string?)e.NewValue;
			PayBillsFilter? row = e.Row as PayBillsFilter;
			if (row == null) return;

			if (newValue != null)
			{
				CA.PaymentMethod payMethod = CA.PaymentMethod.PK.Find(Base, newValue);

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
		protected virtual void _(Events.FieldVerifying<PayBillsFilter.payAccountID> e)
		{
			if (e.Row is not PayBillsFilter apInvoice)
				return;

			int? newValue = (int?)e.NewValue;
			PayBillsFilter? row = e.Row as PayBillsFilter;
			if (row == null) return;

			if (newValue != null)
			{
				string? msg = null;
				CA.PaymentMethod payMethod = CA.PaymentMethod.PK.Find(Base, row?.PayTypeID);

				if (row?.PayTypeID != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					CA.CashAccount cashAccount = CA.CashAccount.PK.Find(Base, newValue);

					GL.Branch branch = GL.Branch.PK.Find(Base, cashAccount?.BranchID);
					GL.DAC.Organization organization = GL.DAC.Organization.PK.Find(Base, branch?.OrganizationID);
					APPaymentProcessorAccount extenalAccount = Base.FindImplementation<ExternalPaymentProcessorHelper<APPayBills>>().GetExternalProcessorAccount(cashAccount, branch, externalProcessor);

					if (extenalAccount == null)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedFundingAccount, cashAccount?.CashAccountCD);
					}
					else if (extenalAccount?.Status == AccountStatus.Pending)
					{
						e.Cache.RaiseExceptionHandling<PayBillsFilter.payAccountID>(row, cashAccount?.CashAccountCD,
						new PXSetPropertyException(row, PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToPendingAccount, cashAccount?.CashAccountCD), PXErrorLevel.Warning));
					}
					else if (extenalAccount?.Status != AccountStatus.Active && extenalAccount?.Status != AccountStatus.Pending)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToDeletedAccount, cashAccount?.CashAccountCD);
					}

					if (!string.IsNullOrEmpty(msg))
					{
						e.NewValue = cashAccount?.CashAccountCD;
						throw new PXSetPropertyException(row, msg, PXErrorLevel.Error);
					}
				}
			}
		}

	}
}

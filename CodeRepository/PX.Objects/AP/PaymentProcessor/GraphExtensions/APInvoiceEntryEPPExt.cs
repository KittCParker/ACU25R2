#nullable enable
using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class APInvoiceEntryEPPExt : PXGraphExtension<APInvoiceEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		public PXSelect<APPaymentProcessorBill,
			Where<APPaymentProcessorBill.docType, Equal<Current<APRegister.docType>>,
				And<APPaymentProcessorBill.refNbr, Equal<Current<APRegister.refNbr>>>>> PaymentProcessorBills = null!;

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class APInvoiceEntryExternalPaymentProcessorHelper : ExternalPaymentProcessorHelper<APInvoiceEntry> { }

		protected virtual void _(Events.FieldVerifying<APInvoice.payTypeID> e)
		{
			if (e.Row is not APInvoice)
				return;

			string? newValue = (string?)e.NewValue;
			APInvoice? row = e.Row as APInvoice;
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
		protected virtual void _(Events.FieldVerifying<APInvoice.payAccountID> e)
		{
			if (e.Row is not APInvoice apInvoice)
				return;

			int? newValue = (int?)e.NewValue;
			APInvoice? row = e.Row as APInvoice;
			if (row == null) return;

			if (newValue != null)
			{
				string? msg = null;
				CA.PaymentMethod payMethod = CA.PaymentMethod.PK.Find(Base, row?.PayTypeID);

				if (row?.PayTypeID != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					CA.CashAccount cashAccount = CA.CashAccount.PK.Find(Base, newValue);

					if (externalProcessor?.IsActive == false)
					{
						msg = PXMessages.LocalizeNoPrefix(Messages.DisabledPaymentProcessor);
					}
					else
					{
						GL.Branch branch = GL.Branch.PK.Find(Base, cashAccount?.BranchID);
						GL.DAC.Organization organization = GL.DAC.Organization.PK.Find(Base, branch?.OrganizationID);
						APPaymentProcessorAccount extenalAccount = Base.FindImplementation<ExternalPaymentProcessorHelper<APInvoiceEntry>>().GetExternalProcessorAccount(cashAccount, branch, externalProcessor);

						if (extenalAccount == null)
						{
							msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedFundingAccount, cashAccount?.CashAccountCD);
						}
						else if (extenalAccount?.Status == AccountStatus.Pending)
						{
							e.Cache.RaiseExceptionHandling<APInvoice.payAccountID>(row, cashAccount?.CashAccountCD,
							new PXSetPropertyException(row, PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToPendingAccount, cashAccount?.CashAccountCD), PXErrorLevel.Warning));
						}
						else if (extenalAccount?.Status != AccountStatus.Active && extenalAccount?.Status != AccountStatus.Pending)
						{
							msg = PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToDeletedAccount, cashAccount?.CashAccountCD);
						}
					}

					if (!string.IsNullOrEmpty(msg))
					{
						e.NewValue = cashAccount?.CashAccountCD;
						throw new PXSetPropertyException(row, msg, PXErrorLevel.Error);
					}
				}
			}
		}

		public virtual void AddExternalPaymentProcessorBill(APPaymentProcessorOrganization extOrganization, ExternalBill response, string doctype, string refNbr)
		{
			int? organizationId = extOrganization.OrganizationID;
			string? processorId = extOrganization.ExternalPaymentProcessorID;

			APPaymentProcessorBill eppBill = new APPaymentProcessorBill
			{
				OrganizationID = organizationId,
				ExternalPaymentProcessorID = processorId,
				DocType = doctype,
				RefNbr = refNbr,
				ExternalBillID = response.Id,
			};

			PaymentProcessorBills.Insert(eppBill);
			Base.Save.Press();
		}
	}
}

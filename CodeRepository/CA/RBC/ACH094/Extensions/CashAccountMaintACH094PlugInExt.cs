using PX.Data;
using PX.Objects.CA;
using PX.RBCACH094PlugIn;

namespace PX.Objects.Localizations.CA.RBC.ACH094.Extensions
{
	public class CashAccountMaintACH094PlugInExt : PXGraphExtension<CashAccountMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<Objects.CS.FeaturesSet.canadianLocalization>();

		private bool IsRBCACHPlugIn(PaymentMethod paymentMethod) => paymentMethod?.APBatchExportPlugInTypeName == typeof(RBCACH094PlugIn.RBCACH094PlugIn).FullName;

		protected virtual void _(Events.RowUpdated<PaymentMethodAccount> e)
		{
			if (e.Row?.PaymentMethodID == null)
			{
				return;
			}

			if (PaymentMethodAccountHelper.CheckIfErrorExists<PaymentMethodAccount.paymentMethodID>(e.Cache, e.Row, PXErrorLevel.Error))
			{
				return;
			}

			PaymentMethod paymentMethod = PaymentMethod.PK.Find(Base, e.Row.PaymentMethodID);

			if (Base.CashAccount.Current?.CuryID != RBCDefaults.USD && IsRBCACHPlugIn(paymentMethod))
			{
				e.Cache.RaiseExceptionHandling<PaymentMethodAccount.paymentMethodID>(e.Row, e.Row.PaymentMethodID,
					new PXSetPropertyException<PaymentMethodAccount.paymentMethodID>(Messages.CA.OnlyCashAccountNominatedInUSDCanBeUsedWithRBCACH094, PXErrorLevel.RowError));
			}
		}

		public delegate void ValidatePaymentMethodAccountDelegate();

		/// Overrides <seealso cref="CashAccountMaint.ValidatePaymentMethodAccount"/>
		[PXOverride]
		public void ValidatePaymentMethodAccount(
			ValidatePaymentMethodAccountDelegate base_ValidatePaymentMethodAccount) // TODO: use generic delegate instead
		{
			base_ValidatePaymentMethodAccount();

			foreach (PXResult<PaymentMethodAccount, PaymentMethod> item in Base.Details.Select())
			{
				var paymentMethodAccount = (PaymentMethodAccount)item;
				var paymentMethod = (PaymentMethod)item;
				if (Base.CashAccount.Current?.CuryID != "USD" && IsRBCACHPlugIn(paymentMethod))
				{
					Base.Details.Cache.RaiseExceptionHandling<PaymentMethodAccount.paymentMethodID>(paymentMethodAccount, paymentMethodAccount.PaymentMethodID,
						new PXSetPropertyException<PaymentMethodAccount.paymentMethodID>(Messages.CA.OnlyCashAccountNominatedInUSDCanBeUsedWithRBCACH094, PXErrorLevel.RowError));

					throw new PXRowPersistingException(typeof(PaymentMethodAccount.paymentMethodID).Name, paymentMethodAccount.PaymentMethodID, Messages.CA.OnlyCashAccountNominatedInUSDCanBeUsedWithRBCACH094);
				}
			}
		}
	}
}

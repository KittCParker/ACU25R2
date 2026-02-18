using PX.Data;
using PX.Objects.CS;
using System;

namespace PX.Objects.TX
{
	public class SalesTaxMaintVATRecognitionOnPrepayments : PXGraphExtension<SalesTaxMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>()
				|| PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>();
		}

		/// Overrides <seealso cref="SalesTaxMaint.SetPendingGLAccountsUI(PXCache, Tax)"/>
		[Obsolete(Common.Messages.MethodIsObsoleteAndWillBeRemoved2025R1)] // TODO: PXOverride methods are not actually "public", you can remove them right away
		[PXOverride] // TODO: use full overriding (include base method)
		public void SetPendingGLAccountsUI(PXCache cache, Tax tax)
		{
		}

		[Obsolete(Common.Messages.MethodIsObsoleteAndWillBeRemoved2025R1)]
		public delegate void ResetPendingSalesTaxDelegate(PXCache cache, Tax newTax);

		/// Overrides <seealso cref="SalesTaxMaint.ResetPendingSalesTax(PXCache, Tax)"/>
		[Obsolete(Common.Messages.MethodIsObsoleteAndWillBeRemoved2025R1)] // TODO: PXOverride methods are not actually "public", you can remove them right away
		[PXOverride]
		public void ResetPendingSalesTax(PXCache cache, Tax newTax,
			ResetPendingSalesTaxDelegate base_ResetPendingSalesTax) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_ResetPendingSalesTax(cache, newTax);
		}

		/// Overrides <seealso cref="SalesTaxMaint.SetGLAccounts(PXCache, Tax)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void SetGLAccounts(PXCache cache, Tax tax)
		{
			SetOnAPARPrepaymentAccountsUI(cache, tax);
		}

		protected virtual void SetOnAPARPrepaymentAccountsUI(PXCache cache, Tax tax)
		{
			bool isVAT = tax.TaxType == CSTaxType.VAT;

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
			{
				cache.Adjust<PXUIFieldAttribute>(tax)
					 .For<Tax.onARPrepaymentTaxAcctID>(a => a.Visible = a.Enabled = isVAT)
					 .SameFor<Tax.onARPrepaymentTaxSubID>();
			}
			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
			{
				cache.Adjust<PXUIFieldAttribute>(tax)
					 .For<Tax.onAPPrepaymentTaxAcctID>(a => a.Visible = a.Enabled = isVAT)
					 .SameFor<Tax.onAPPrepaymentTaxSubID>();
			}
		}

		public virtual void Tax_TaxVendorID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			if (!(e.Row is Tax tax))
				return;

			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>())
			{
				sender.SetDefaultExt<Tax.onARPrepaymentTaxAcctID>(tax);
				sender.SetDefaultExt<Tax.onARPrepaymentTaxSubID>(tax);
			}
			if (PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>())
			{
				sender.SetDefaultExt<Tax.onAPPrepaymentTaxAcctID>(tax);
				sender.SetDefaultExt<Tax.onAPPrepaymentTaxSubID>(tax);
			}
		}
	}
}

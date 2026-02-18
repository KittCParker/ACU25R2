using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	public class APPaymentEntryExt : PXGraphExtension<APPaymentEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region

		protected virtual void APPayment_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			APPayment apPayment = (APPayment)e.Row;
			if (apPayment == null) return;

			bool isPPM = apPayment.DocType == APDocType.Prepayment;
			bool vendorT5018 = false;

			if (apPayment.VendorID.HasValue)
			{
				Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID,
					Equal<Required<Vendor.bAccountID>>>>.Select(Base, apPayment.VendorID);

				if (vendor == null) return;

				CanadianVendor canadianVendor = CanadianVendor.PK.Find(this.Base, vendor.BAccountID);
				if (canadianVendor == null) return;

				if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T5018)
				{
					vendorT5018 = true;
				}
			}

			bool appliedInFull = (decimal?)apPayment.CuryDocBal == 0 && (decimal?)(apPayment.CuryApplAmt ?? 0) != 0;

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base) && vendorT5018 && isPPM && !appliedInFull)
			{
				PXUIFieldAttribute.SetVisible<APPaymentExt.includeInT5018Report>(Base.Document.Cache, null, true);
				PXUIFieldAttribute.SetEnabled<APPaymentExt.includeInT5018Report>(Base.Document.Cache, null, true);
				if (Base.CurrentDocument.AllowUpdate == false)
				{
					Base.CurrentDocument.Cache.AllowUpdate = true;
					PXUIFieldAttribute.SetEnabled(Base.CurrentDocument.Cache, null, false);
					PXUIFieldAttribute.SetEnabled(Base.CurrentDocument.Cache, nameof(APPaymentExt.includeInT5018Report), true);
				}
			}
			else
			{
				PXUIFieldAttribute.SetVisible<APPaymentExt.includeInT5018Report>(Base.Document.Cache, null, false);
				PXUIFieldAttribute.SetEnabled<APPaymentExt.includeInT5018Report>(Base.Document.Cache, null, false);
			}
		}
		#endregion
	}
}

using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	public class APInvoiceEntryRetainageExt : PXGraphExtension<APInvoiceEntryRetainage, APInvoiceEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion
		/// Overrides <seealso cref="APInvoiceEntryRetainage.CopyExtensionValues(APTran, APTran)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void CopyExtensionValues(APTran detail, APTran tranNew)
		{
			APTranExt detailExt = detail.GetExtension<APTranExt>();
			APTranExt tranNewExt = tranNew.GetExtension<APTranExt>();

			if (detailExt != null)
				tranNewExt.T5018Service = detailExt.T5018Service;
		}
	}
}

using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	public class ARInvoiceEntryExt : PXGraphExtension<ARInvoiceEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion
	}
}

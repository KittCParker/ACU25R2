using PX.Data;
using PX.Objects.SO;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	public class SOOrderEntryExt : PXGraphExtension<SOOrderEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion
	}
}

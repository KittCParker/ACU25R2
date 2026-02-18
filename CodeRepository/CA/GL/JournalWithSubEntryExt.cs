using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.Localizations.CA
{
	public class JournalWithSubEntryExt : PXGraphExtension<JournalWithSubEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion
	}
}

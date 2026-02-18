using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.IN.GraphExtensions.INIssueEntryExt
{
	public class AddLotSerialPanelExt : INRegisterAddLotSerialPanelExtBase<INIssueEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();
	}
}

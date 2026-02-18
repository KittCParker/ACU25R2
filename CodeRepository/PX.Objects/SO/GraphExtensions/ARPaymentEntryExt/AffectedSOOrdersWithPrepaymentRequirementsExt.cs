using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.SO.GraphExtensions.ARPaymentEntryExt
{
	public class AffectedSOOrdersWithPrepaymentRequirementsExt : AffectedSOOrdersWithPrepaymentRequirementsBase<AffectedSOOrdersWithPrepaymentRequirementsExt, ARPaymentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}
	}
}

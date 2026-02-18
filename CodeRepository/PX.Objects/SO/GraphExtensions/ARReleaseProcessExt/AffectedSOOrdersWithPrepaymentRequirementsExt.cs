using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.SO.GraphExtensions.ARReleaseProcessExt
{
	public class AffectedSOOrdersWithPrepaymentRequirementsExt : AffectedSOOrdersWithPrepaymentRequirementsBase<AffectedSOOrdersWithPrepaymentRequirementsExt, ARReleaseProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}
	}
}

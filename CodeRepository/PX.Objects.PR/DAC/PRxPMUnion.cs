using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.PR
{
	/// <summary>
	/// Payroll Module's extension of the PMUnion DAC.
	/// </summary>
	[PXPrimaryGraph(typeof(PRUnionMaint))]
	public sealed class PRxPMUnion : PXCacheExtension<PMUnion>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}
	}
}

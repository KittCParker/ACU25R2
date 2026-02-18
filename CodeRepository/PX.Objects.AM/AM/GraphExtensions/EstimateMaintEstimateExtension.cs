#nullable enable
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
	public class EstimateMaintEstimateExtension : EstimateItemBaseExtension<EstimateMaint, AMEstimateItem>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();
	}

	public class EstimateOperMaintEstimateExtension : EstimateItemBaseExtension<EstimateOperMaint, AMEstimateItem>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();
	}

	public class EstimateCopyEstimateExtension : EstimateItemBaseExtension<EstimateCopy, AMEstimateItem>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();
	}
}

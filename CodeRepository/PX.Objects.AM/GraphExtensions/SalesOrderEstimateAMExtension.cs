#nullable enable
using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.AM.GraphExtensions
{
	public class SalesOrderEstimateAMExtension : EstimateItemBaseExtension<SOOrderEntry, SOOrder>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();
	}
}

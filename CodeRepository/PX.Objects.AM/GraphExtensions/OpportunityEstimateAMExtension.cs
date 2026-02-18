#nullable enable
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
	public class OpportunityEstimateAMExtension : EstimateItemBaseExtension<OpportunityMaint, CROpportunity>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();
	}
}

#nullable enable

using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.Shopify.Processors.ProductAvailability.GraphExtensions
{
	public class SPTemplateItemAvailabilityServiceGraphExtension : TemplateItemFetchAvailabilityServiceGraphExtension<SPAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.shopifyIntegration>();
	}
}

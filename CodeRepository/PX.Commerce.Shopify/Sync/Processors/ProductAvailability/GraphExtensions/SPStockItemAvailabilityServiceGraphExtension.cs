#nullable enable

using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.Shopify.Processors.ProductAvailability.GraphExtensions
{
	public class SPStockItemAvailabilityServiceGraphExtension : StockItemFetchAvailabilityServiceGraphExtension<SPAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.shopifyIntegration>();
	}
}

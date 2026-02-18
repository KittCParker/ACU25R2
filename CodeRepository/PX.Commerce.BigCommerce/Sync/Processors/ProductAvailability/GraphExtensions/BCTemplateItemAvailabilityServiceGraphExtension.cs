#nullable enable

using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.BigCommerce.Processors.ProductAvailability.GraphExtensions
{
	public class BCTemplateItemAvailabilityServiceGraphExtension : TemplateItemFetchAvailabilityServiceGraphExtension<BCAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bigCommerceIntegration>();
	}
}

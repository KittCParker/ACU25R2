using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PriceListParentGQL : BCAPIEntity
	{
		/// <summary>
		/// A price list adjustment.
		/// </summary>
		[JsonProperty("adjustment")]
		[GraphQLField("adjustment", GraphQLConstants.DataType.Object, typeof(PriceListAdjustmentGQL))]
		public PriceListAdjustmentGQL Adjustment { get; set; }

		/// <summary>
		/// The product variant associated with this price.
		/// </summary>
		[JsonProperty("settings")]
		[GraphQLField("settings", GraphQLConstants.DataType.Object, typeof(PriceListAdjustmentSettingsGQL))]
		public PriceListAdjustmentSettingsGQL Settings { get; set; }
	}
}

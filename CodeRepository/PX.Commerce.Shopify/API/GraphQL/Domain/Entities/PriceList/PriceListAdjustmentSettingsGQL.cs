using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PriceListAdjustmentSettingsGQL : BCAPIEntity
	{
		/// <summary>
		/// A price list adjustment.
		/// </summary>
		[JsonProperty("compareAtMode")]
		[GraphQLField("compareAtMode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string CompareAtMode { get; set; }
	}
}

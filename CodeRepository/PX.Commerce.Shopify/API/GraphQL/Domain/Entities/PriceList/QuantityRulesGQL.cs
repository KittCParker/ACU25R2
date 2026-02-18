#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class QuantityRulesGQL : BCAPIEntity
	{
		public class Arguments
		{
			[GraphQLArgument("originType", "QuantityRuleOriginType")]
			public abstract class OriginType { }
		}

		/// <summary>
		/// The increment must be lower than or equal to the minimum and the maximum, and both minimum and maximum must be divisible by this value.
		/// </summary>
		[JsonProperty("increment")]
		[GraphQLField("increment", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int Increment { get; set; }

		/// <summary>
		/// Whether the quantity rule fields match one increment, one minimum and no maximum.
		/// </summary>
		[JsonProperty("isDefault")]
		[GraphQLField("isDefault", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool IsDefault { get; set; }

		///// <summary>
		///// An optional value that defines the highest allowed quantity purchased by the customer. If defined, maximum must be lower than or equal to the minimum and must be a multiple of the increment.
		///// </summary>
		[JsonProperty("maximum")]
		[GraphQLField("maximum", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int? Maximum { get; set; }

		/// <summary>
		/// The value that defines the lowest allowed quantity purchased by the customer. The minimum must be a multiple of the quantity rule's increment.
		/// </summary>
		[JsonProperty("minimum")]
		[GraphQLField("minimum", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int? Minimum { get; set; }

		/// <summary>
		/// Whether the values of the quantity rule were explicitly set.
		/// </summary>
		[JsonProperty("originType")]
		[GraphQLField("originType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string OriginType { get; set; }

		/// <summary>
		/// The product variant for which the quantity rule is applied.
		/// </summary>
		[JsonProperty("productVariant")]
		[GraphQLField("productVariant", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
		public ProductVariantGQL ProductVariant { get; set; }
	}
}

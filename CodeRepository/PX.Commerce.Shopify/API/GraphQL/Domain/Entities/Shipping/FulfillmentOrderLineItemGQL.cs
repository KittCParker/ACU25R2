using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Associates an order line item with quantities requiring fulfillment from the respective fulfillment order.
	/// </summary>
	[GraphQLObject(NodeName = "fulfillmentOrderLineItem", ConnectionName = "fulfillmentOrderLineItems")]
	public class FulfillmentOrderLineItemGQL: BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

		/// <summary>
		/// The ID of the inventory item.
		/// </summary>
		[JsonProperty("inventoryItemId")]
		[GraphQLField("inventoryItemId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string InventoryItemId { get; set; }

		/// <summary>
		/// The associated order line item.
		/// </summary>
		[JsonProperty("lineItem")]
		[GraphQLField("lineItem", GraphQLConstants.DataType.Object, typeof(BaseOrderLineItemGQL))]
		public BaseOrderLineItemGQL LineItem { get; set; }

		/// <summary>
		/// The title of the product.
		/// </summary>
		[JsonProperty("productTitle")]
		[GraphQLField("productTitle", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string ProductTitle { get; set; }

		/// <summary>
		/// The number of units remaining to be fulfilled.
		/// </summary>
		[JsonProperty("remainingQuantity")]
		[GraphQLField("remainingQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int RemainingQuantity { get; set; }

		/// <summary>
		/// Whether physical shipping is required for the variant.
		/// </summary>
		[JsonProperty("requiresShipping")]
		[GraphQLField("requiresShipping", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool RequiresShipping { get; set; }

		/// <summary>
		/// The variant SKU number.
		/// </summary>
		[JsonProperty("sku")]
		[GraphQLField("sku", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Sku { get; set; }

		/// <summary>
		/// The total number of units to be fulfilled.
		/// </summary>
		[JsonProperty("totalQuantity")]
		[GraphQLField("totalQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int TotalQuantity { get; set; }

		/// <summary>
		/// The name of the variant.
		/// </summary>
		[JsonProperty("variantTitle")]
		[GraphQLField("variantTitle", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string VariantTitle { get; set; }
	}
}

#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory item.
/// </summary>
[GraphQLObject(NodeName = "inventoryItem", ConnectionName = "inventoryItems")]
public class InventoryItemGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the ISO 3166-1 alpha-2 country code of where the item originated from.
	/// </summary>
	/// <value>The ISO 3166-1 alpha-2 country code of where the item originated from.</value>
	[JsonProperty("countryCodeOfOrigin")]
	[GraphQLField("countryCodeOfOrigin", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CountryCodeOfOrigin { get; set; }

	/// <summary>
	/// Gets or sets the harmonized system code of the inventory item.
	/// </summary>
	/// <value>The harmonized system code of the inventory item.</value>
	[JsonProperty("harmonizedSystemCode")]
	[GraphQLField("harmonizedSystemCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? HarmonizedSystemCode { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the inventory item requires shipping.
	/// </summary>
	/// <value>True if the inventory item requires shipping; otherwise - false.</value>
	[JsonProperty("requiresShipping")]
	[GraphQLField("requiresShipping", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? IsRequireShipping { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether inventory levels are tracked for the item.
	/// </summary>
	/// <value>True if inventory levels are tracked for the item; otherwise - false.</value>
	[JsonProperty("tracked")]
	[GraphQLField("tracked", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IsTracked { get; set; }

	/// <summary>
	/// Gets or sets the packaging dimensions of the inventory item.
	/// </summary>
	/// <value>The packaging dimensions of the inventory item.</value>
	[JsonProperty("measurement")]
	[GraphQLField("measurement", GraphQLConstants.DataType.Object, typeof(InventoryItemMeasurementGQL))]
	public InventoryItemMeasurementGQL? Measurement { get; set; } = new();

	/// <summary>
	/// Gets or sets the ISO 3166-2 alpha-2 province code of where the item originated from.
	/// </summary>
	/// <value>The ISO 3166-2 alpha-2 province code of where the item originated from.</value>
	[JsonProperty("provinceCodeOfOrigin")]
	[GraphQLField("provinceCodeOfOrigin", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? ProvinceCodeOfOrigin { get; set; }

	/// <summary>
	/// Gets or sets the inventory item SKU.
	/// </summary>
	/// <value>The inventory item SKU.</value>
	/// <remarks>The field is for export purpose. For query please use <see cref="ProductVariantGQL.Sku"/>. Case-sensitive string.</remarks>
	[JsonProperty("sku")]
	[GraphQLField("sku", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Sku { get; set; }

	/// <summary>
	/// Unit cost associated with the inventory item. Note: the user must have "View product costs" permission granted in order to access this field once product granular permissions are enabled.
	/// </summary>
	/// <value>Unit cost associated with the inventory item.</value>
	/// <remarks> Case-sensitive string.</remarks>
	[JsonProperty("unitCost")]
	[GraphQLField("unitCost", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money? UnitCost { get; set; }

	/// <summary>
	/// Gets or sets the date and time when the inventory item was last updated.
	/// </summary>
	/// <value>The date and time when the inventory item was last updated.</value>
	[JsonProperty("updatedAt")]
	[GraphQLField("updatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
	public DateTime? UpdatedAt { get; set; }

	/// <summary>
	/// Gets or sets the variant that owns this inventory item.
	/// </summary>
	/// <value>The variant that owns this inventory item.</value>
	[JsonProperty("variant")]
	[GraphQLField("variant", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
	public ProductVariantGQL? Variant { get; set; }
}

#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for inventory set quantities.
/// </summary>
public class InventorySetQuantitiesInput
{
	/// <summary>
	/// Gets or sets the value that defines if the the compare quantity check in the quantities field should be skipped.
	/// </summary>
	/// <value>True if the compare quantity check in the quantities field should be skipped; otherwise - false.</value>
	[JsonProperty("ignoreCompareQuantity", NullValueHandling = NullValueHandling.Ignore)]
	public bool? IgnoreCompareQuantity { get; set; } = true;

	/// <summary>
	/// Gets or sets the name of quantities to be changed.
	/// </summary>
	/// <value>The name of quantities to be changed.</value>
	/// <remarks>The only accepted values are: available or on_hand.</remarks>
	[JsonProperty("name", Required = Required.Always)]
	public string? Name { get; set; } = InventoryChangeTypeName.Available;

	/// <summary>
	/// Gets or sets the values to which each quantities will be set.
	/// </summary>
	/// <value>The values to which each quantities will be set.</value>
	[JsonProperty("quantities", Required = Required.Always)]
	public IEnumerable<InventoryQuantityInput>? Quantities { get; set; } = [];

	/// <summary>
	/// Gets or sets the reason for the quantity changes.
	/// </summary>
	/// <value>The reason for the quantity changes.</value>
	/// <remarks>The value must be one of the possible reasons.
	/// https://shopify.dev/docs/apps/build/orders-fulfillment/inventory-management-apps/manage-quantities-states#set-inventory-quantities-on-hand</remarks>
	[JsonProperty("reason", Required = Required.Always)]
	public string? Reason { get; set; } = InventorySetQuantitiesReason.Correction;

	/// <summary>
	/// Gets or sets the freeform URI that represents why the inventory change happened.
	/// </summary>
	/// <value>The freeform URI that represents why the inventory change happened.</value>
	[JsonProperty("referenceDocumentUri", NullValueHandling = NullValueHandling.Ignore)]
	public string? ReferenceDocumentUri { get; set; }
}

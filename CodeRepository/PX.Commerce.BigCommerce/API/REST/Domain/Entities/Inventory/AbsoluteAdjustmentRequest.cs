#nullable enable

using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json;

namespace PX.Commerce.BigCommerce.API.REST.Inventory;

/// <summary>
/// Update item for a model for https://developer.bigcommerce.com/docs/rest-management/inventory/adjustments#absolute-adjustment
/// </summary>
public abstract class AbsoluteAdjustmentItem
{
	private AbsoluteAdjustmentItem(int locationId, int quantity)
	{
		LocationId = locationId;
		Quantity = quantity;
	}

	/// <summary>
	/// ID of location. This is empty in the case of the default allotment.
	/// </summary>
	[JsonProperty("location_id")]
	public int LocationId { get; set; }

	/// <summary>
	/// Amount of items that will be moved.
	/// </summary>
	[JsonProperty("quantity", DefaultValueHandling = DefaultValueHandling.Include)]
	public int Quantity { get; set; }

	public static AbsoluteAdjustmentItem FromSku(string sku, int locationId, int quantity)
		=> new WithSku(sku, locationId, quantity);

	public static AbsoluteAdjustmentItem FromVariant(int variantId, int locationId, int quantity)
		=> new WithVariantId(variantId, locationId, quantity);

	public static AbsoluteAdjustmentItem FromProduct(int productId, int locationId, int quantity)
		=> new WithProductId(productId, locationId, quantity);

	/// <summary>
	/// Get a key for unique identification of target adjustment.
	/// </summary>
	/// <returns>String to identify the target product and warehouse combination.</returns>
	public abstract string GetGroupingKey();

	[DebuggerDisplay("Sku = {Sku}, LocationId = {LocationId}, Quantity = {Quantity}")]
	public class WithSku : AbsoluteAdjustmentItem
	{
		internal WithSku(string sku, int locationId, int quantity) : base(locationId, quantity)
		{
			Sku = sku;
		}

		/// <summary>
		/// "Stock keeping unit" identifier of an item.
		/// </summary>
		[JsonProperty("sku")]
		public string Sku { get; set; }

		public override string GetGroupingKey() => $"sku:{Sku};loc:{LocationId}";
	}

	[DebuggerDisplay("VariantId = {VariantId}, LocationId = {LocationId}, Quantity = {Quantity}")]
	public class WithVariantId : AbsoluteAdjustmentItem
	{
		internal WithVariantId(int variantId, int locationId, int quantity) : base(locationId, quantity)
		{
			VariantId = variantId;
		}

		/// <summary>
		/// variant_id identifier of item.
		/// </summary>
		[JsonProperty("variant_id")]
		public int VariantId { get; set; }

		public override string GetGroupingKey() => $"vid:{VariantId};loc:{LocationId}";
	}

	[DebuggerDisplay("ProductId = {ProductId}, LocationId = {LocationId}, Quantity = {Quantity}")]
	public class WithProductId : AbsoluteAdjustmentItem
	{
		internal WithProductId(int productId, int locationId, int quantity) : base(locationId, quantity)
		{
			ProductId = productId;
		}

		/// <summary>
		/// product_id identifier of item.
		/// </summary>
		[JsonProperty("product_id")]
		public int ProductId { get; set; }

		public override string GetGroupingKey() => $"pid:{ProductId};loc:{LocationId}";
	}
}

/// <summary>
/// Request model for https://developer.bigcommerce.com/docs/rest-management/inventory/adjustments#absolute-adjustment
/// </summary>
public class AbsoluteAdjustmentRequest
{
	/// <summary>
	/// Reason for the adjustment operation.
	/// </summary>
	[JsonProperty("reason")]
	public string Reason { get; set; }

	/// <summary>
	/// One of the sku, product_id, or variant_id is required to identify the item.
	/// </summary>
	[JsonProperty("items")]
	public List<AbsoluteAdjustmentItem> Items { get; set; }
}

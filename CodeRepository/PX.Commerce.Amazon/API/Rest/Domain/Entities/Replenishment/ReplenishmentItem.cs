#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Information associated with a single SKU in the seller's catalog.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ReplenishmentItem : BCAPIEntity
{
	/// <summary>
	/// The Amazon Standard Identification Number (ASIN) of the item.
	/// </summary>
	[JsonProperty("asin")]
	[CommerceDescription(AmazonCaptions.ASIN, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Asin { get; set; }

	/// <summary>
	/// A unique identifier assigned by Amazon to products stored in and fulfilled from an Amazon fulfillment center.
	/// </summary>
	[JsonProperty("fnsku")]
	[CommerceDescription(AmazonCaptions.FnSku, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Fnsku { get; set; }

	/// <summary>
	/// The merchant defined SKU ID.
	/// </summary>
	[JsonProperty("msku")]
	[CommerceDescription(AmazonCaptions.SellerSKU, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[IncludeInHash]
	public string? Msku { get; set; }

	/// <summary>
	/// The number of the specified MSKU.
	/// </summary>
	[JsonProperty("quantity")]
	[CommerceDescription(AmazonCaptions.Quantity, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	[IncludeInHash]
	public int Quantity { get; set; }

	/// <summary>
	///The expiration date of the MSKU in ISO 8601 YYYY-MM-DD format.
	/// </summary>
	[JsonProperty("expiration")]
	public string? Expiration { get; set; }

	/// <summary>
	/// Specifies who will label the items. Options include AMAZON, SELLER, and NONE.
	/// </summary>
	[JsonProperty("labelOwner")]
	[CommerceDescription(AmazonCaptions.LabelOwner, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? LabelOwner { get; set; }

	/// <summary>
	/// The manufacturing lot code.
	/// </summary>
	[JsonProperty("manufacturingLotCode")]
	public int ManufacturingLotCode { get; set; }

	/// <inheritdoc/>
	public override string CalculateHash() => CalculateHashOptional(nameof(Msku), nameof(Quantity));
}

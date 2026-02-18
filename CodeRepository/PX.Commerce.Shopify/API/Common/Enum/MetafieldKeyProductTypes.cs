#nullable enable

namespace PX.Commerce.Shopify.API;

/// <summary>
/// Represents the types of products to be used as metafields keys in Shopify.
/// </summary>
public enum MetafieldKeyProductTypes
{
	/// <summary>
	/// A physical product that requires shipping.
	/// </summary>
	physical,

	/// <summary>
	/// A digital product that can be downloaded or accessed online.
	/// </summary>
	digital
}

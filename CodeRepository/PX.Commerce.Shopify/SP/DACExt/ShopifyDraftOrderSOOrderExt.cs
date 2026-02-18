#nullable enable

using PX.Commerce.Core;
using PX.Data;
using PX.Objects.SO;

namespace PX.Commerce.Shopify.SP.DACExt;

/// <summary>
/// Shopify Sales Order Extension for draft Orders
/// </summary>
public sealed class ShopifyDraftOrderSOOrderExt : PXCacheExtension<SOOrder>
{
	/// <summary>
	/// Active if shopify connector is active
	/// </summary>
	/// <returns></returns>
	public static bool IsActive() { return CommerceFeaturesHelper.ShopifyConnector; }

	#region ExternalQuoteStatus
	/// <summary>
	/// Indicates External draft order status
	/// </summary>
	[PXDBString(20, IsUnicode = true)]
	[PXUIField(DisplayName = "External Quote Status", Visible = false, IsReadOnly = true)]
	public string? ExternalQuoteStatus { get; set; }
	/// <inheritdoc cref="ExternalQuoteStatus"/>
	public abstract class externalQuoteStatus : PX.Data.BQL.BqlString.Field<externalQuoteStatus> { }
	#endregion

	#region ExternalQuoteNbr
	/// <summary>
	/// Indicates External draft order number
	/// </summary>
	[PXDBString(20, IsUnicode = true)]
	[PXUIField(DisplayName = "External Quote Nbr.", Visible = false, IsReadOnly = true)]
	public string? ExternalQuoteNbr { get; set; }
	/// <inheritdoc cref="ExternalQuoteNbr"/>
	public abstract class externalQuoteNbr : PX.Data.BQL.BqlString.Field<externalQuoteNbr> { }
	#endregion
}

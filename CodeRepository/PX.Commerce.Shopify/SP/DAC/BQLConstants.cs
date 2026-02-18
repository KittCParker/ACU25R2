#nullable enable

using PX.Data.BQL;

namespace PX.Commerce.Shopify;

#region Sales Quotes
/// <summary>
/// A constant for the order type QT.
/// </summary>
public class OrderQTType : BqlString.Constant<OrderQTType>
{
	/// <summary>
	/// The order Type QT
	/// </summary>
	public const string OrderQuoteType = "QT";
	/// <summary>
	/// Constructs the BQL constant.
	/// </summary>
	public OrderQTType() : base(OrderQuoteType) { }
}
#endregion

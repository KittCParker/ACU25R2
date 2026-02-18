#nullable enable

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Represents the order-related financial event external entity.
/// </summary>
public class OrderFinancialEvent : FinancialEvent
{
	/// <summary>
	/// Gets or sets the item charge amount.
	/// </summary>
	public decimal? ItemCharge { get; set; }

	/// <summary>
	/// Gets or sets the shipping charge amount.
	/// </summary>
	public decimal? ShippingCharge { get; set; }

	/// <summary>
	/// Gets or sets the shipping tax amount.
	/// </summary>
	public decimal? ShippingTax { get; set; }

	/// <summary>
	/// Gets or sets the item fee amount.
	/// </summary>
	public decimal? ItemFee { get; set; }

	/// <summary>
	/// Gets or sets the tax withheld amount.
	/// </summary>
	public decimal? TaxWithheld { get; set; }

	/// <summary>
	/// Gets or sets the promotions amount.
	/// </summary>
	public decimal? Promotions { get; set; }

	/// <inheritdoc/>
	public override decimal EventAmount => (ItemCharge + ShippingCharge + ShippingTax + ItemFee + TaxWithheld + Promotions) ?? decimal.Zero;

	/// <inheritdoc/>
	public override FinancialEventType EventType => FinancialEventType.OrderEvent;
}

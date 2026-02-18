#nullable enable

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Represents the refund-related financial event external entity.
/// </summary>
public class RefundFinancialEvent : FinancialEvent
{
	/// <summary>
	/// Gets or sets the item charge adjustment amount.
	/// </summary>
	public decimal? ItemChargeAdjustment { get; set; }

	/// <summary>
	/// Gets or sets the item fee adjustment amount.
	/// </summary>
	public decimal? ItemFeeAdjustment { get; set; }

	/// <summary>
	/// Gets or sets the item tax withheld amount.
	/// </summary>
	public decimal? ItemTaxWithheld { get; set; }

	/// <summary>
	/// Gets or sets the promotional adjustment amount.
	/// </summary>
	public decimal? PromotionalAdjustment { get; set; }

	/// <inheritdoc/>
	public override decimal EventAmount => (ItemChargeAdjustment + ItemFeeAdjustment + ItemTaxWithheld + PromotionalAdjustment) ?? decimal.Zero;

	/// <inheritdoc/>
	public override FinancialEventType EventType => FinancialEventType.RefundEvent;
}

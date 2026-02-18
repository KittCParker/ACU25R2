#nullable enable
namespace PX.Commerce.Objects;

/// <summary>
/// Represents a DTO object for fee charge information.
/// </summary>
internal class FeeCharge
{
	/// <summary>
	/// Gets or sets the entry type id that belongs to this fee charge.
	/// </summary>
	public string EntryTypeID { get; init; } = string.Empty;

	/// <summary>
	/// Gets or sets the fee charge amount.
	/// </summary>
	public decimal Amount { get; init; }

	/// <summary>
	/// Gets or sets the fee charge description.
	/// </summary>
	public string FeeDescription { get; init; } = string.Empty;

	/// <summary>
	/// Gets or sets a value that defines if the fee type is active.
	/// </summary>
	public bool IsFeeTypeActive { get; set; }
}

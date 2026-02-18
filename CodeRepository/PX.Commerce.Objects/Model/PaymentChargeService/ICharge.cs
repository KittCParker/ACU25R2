#nullable enable
namespace PX.Commerce.Objects;

/// <summary>
/// Defines an interface to have an access to charge data.
/// </summary>
public interface ICharge
{
	/// <summary>
	/// Gets the charged amount.
	/// </summary>
	public decimal ChargedAmount { get; }

	/// <summary>
	/// Gets the charge description.
	/// </summary>
	public string ChargeDescription { get; }
}

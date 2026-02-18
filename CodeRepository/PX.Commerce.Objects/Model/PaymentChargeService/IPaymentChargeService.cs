#nullable enable
namespace PX.Commerce.Objects;

/// <summary>
/// Defines an interface to populate payment charges.
/// </summary>
public interface IPaymentChargeService<TParameter, TExternal>
	where TParameter : IChargeServiceParameters<TExternal>
{
	/// <summary>
	/// Populates a payment with payment charges.
	/// </summary>
	/// <param name="parameters">The parameters required to populate payment charges.</param>
	void PopulatePaymentCharges(TParameter parameters);
}

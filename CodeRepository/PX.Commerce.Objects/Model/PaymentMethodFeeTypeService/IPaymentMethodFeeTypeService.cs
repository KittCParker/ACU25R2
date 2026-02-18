#nullable enable
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Objects;

/// <summary>
/// Defines an interface to handle payment method fee types.
/// </summary>
public interface IPaymentMethodFeeTypeService
{
	/// <summary>
	/// Adds the specified <paramref name="feeDescriptions"/> as <see cref="BCFeeMapping"/> if they are missed.
	/// </summary>
	/// <param name="feeDescriptions">The list of fee types to be added.</param>
	/// <param name="paymentMethod">The payment method the fee types should belong to.</param>
	/// <exception cref="PXArgumentException">The exception is thrown if the argument is null.</exception>
	void AddMissedFeeTypes(IEnumerable<string> feeDescriptions, BCPaymentMethods paymentMethod);

	/// <summary>
	/// Gets the stored <see cref="BCFeeMapping"/> for the specified <paramref name="feeDescription"/>.
	/// </summary>
	/// <param name="feeDescription">The fee description to look for the fee mapping.</param>
	/// <param name="bCPaymentMethod">The payment method the fee type belongs to.</param>
	/// <returns>The fee mapping for the particular fee description.</returns>
	/// <exception cref="PXArgumentException">The exception is thrown if the argument is null or empty or if the mapping does not exist.</exception>
	BCFeeMapping GetStoredFeeMapping(string feeDescription, BCPaymentMethods bCPaymentMethod);
}

#nullable enable
using PX.Commerce.Core.API;

namespace PX.Commerce.Objects.Model;

/// <inheritdoc/>
public record ChargeServiceParameters<T> : IChargeServiceParameters<T>
{
	/// <summary>
	/// Gets the fee charge container.
	/// </summary>
	public required T FeeChargeContainer { get; init; }

	/// <summary>
	/// Gets the DTO that stores the payment.
	/// </summary>
	public required IPaymentChargeHolder PaymentHolder { get; init; }

	/// <summary>
	/// Gets the payment method mapping.
	/// </summary>
	public required BCPaymentMethods PaymentMethodMapping { get; init; }

	/// <summary>
	/// Gets the value that defines if the instance is valid.
	/// </summary>
	public bool IsValid => FeeChargeContainer is not null
		&& PaymentHolder is not null
		&& PaymentMethodMapping is not null;
}

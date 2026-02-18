#nullable enable

namespace PX.Commerce.Objects.BC.Descriptor.Slots;

/// <summary>
/// A record that represents a fee mapping cache key.
/// </summary>
/// <param name="EventFeeDescription">The event fee description.</param>
/// <param name="PaymentMethodMappingId">The payment method mapping id.</param>
public record FeeMappingCacheKey(string EventFeeDescription, int PaymentMethodMappingId);

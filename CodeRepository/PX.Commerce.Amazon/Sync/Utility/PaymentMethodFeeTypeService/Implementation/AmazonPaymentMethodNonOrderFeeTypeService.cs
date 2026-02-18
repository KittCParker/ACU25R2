#nullable enable
using PX.Commerce.Objects;
using PX.Data;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to handle amazon non-order-related fee types.
/// </summary>
public class AmazonPaymentMethodNonOrderFeeTypeService : AmazonPaymentMethodFeeTypeServiceBase, IAmazonPaymentMethodNonOrderFeeTypeService
{
	/// <inheritdoc/>
	protected override string FeeType => Constants.FeeType.NonOrderRelated;

	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonPaymentMethodNonOrderFeeTypeService"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	public AmazonPaymentMethodNonOrderFeeTypeService(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}
}

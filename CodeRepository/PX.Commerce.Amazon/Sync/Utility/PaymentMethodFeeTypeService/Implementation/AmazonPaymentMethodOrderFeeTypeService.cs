#nullable enable
using PX.Commerce.Objects;
using PX.Data;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to handle amazon order-related fee types.
/// </summary>
public class AmazonPaymentMethodOrderFeeTypeService : AmazonPaymentMethodFeeTypeServiceBase, IAmazonPaymentMethodOrderFeeTypeService
{
	/// <inheritdoc/>
	protected override string FeeType => Constants.FeeType.OrderRelated;

	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonPaymentMethodOrderFeeTypeService"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	public AmazonPaymentMethodOrderFeeTypeService(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache) 
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}
}

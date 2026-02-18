#nullable enable
using PX.Commerce.Objects;
using PX.Data;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to handle amazon refund fee types.
/// </summary>
public class AmazonPaymentMethodRefundFeeTypeService : AmazonPaymentMethodFeeTypeServiceBase, IAmazonPaymentMethodRefundFeeTypeService
{
	///<inheritdoc/>
	protected override string FeeType => Constants.FeeType.RefundRelated;

	///<inheritdoc/>
	/// <summary>
	/// Initializes a new instance of the <see cref="AmazonPaymentMethodRefundFeeTypeService"/>.
	/// </summary>
	/// <param name="bindingId">The binding id that defines the store.</param>
	/// <param name="bcFeeMappingGraphCache">The graph cache that stores the <see cref="BCFeeMapping"/> records.</param>
	public AmazonPaymentMethodRefundFeeTypeService(int bindingId, PXCache<BCFeeMapping> bcFeeMappingGraphCache)
		: base(bindingId, bcFeeMappingGraphCache)
	{
	}
}

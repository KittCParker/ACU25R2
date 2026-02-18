using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Data;

namespace PX.Commerce.Amazon;

public abstract class AmazonRefundBaseProcessorValidation<TRefundProcessor, TMappedRefund, TOrderReturnData> : BCBaseValidator, ISettingsValidator
	where TRefundProcessor : AmazonRefundBaseProcessor<AmazonRefundBucketBase<TMappedRefund, TOrderReturnData>, TMappedRefund, TOrderReturnData>
	where TMappedRefund : MappedRefundBase<TOrderReturnData>, new()
	where TOrderReturnData : OrderReturnData, new()
{
	public int Priority { get { return 0; } }

	public virtual void Validate(IProcessor iproc)
	{
		Validate<TRefundProcessor>(iproc, (processor) =>
		{
			BCBindingAmazon bindingAmazon = processor.GetBindingExt<BCBindingAmazon>();

			if (bindingAmazon.ReturnChargeItem is null)
				throw new PXException(GetChargeItemErrorMessage());
		});
	}

	public abstract string GetChargeItemErrorMessage();
}

public class AmazonFBARefundValidation : AmazonRefundBaseProcessorValidation<AmazonFBARefundProcessor, MappedAmazonRefund, AmazonOrderReturnData>
{
	public override string GetChargeItemErrorMessage() =>
		AmazonMessages.ReturnChargeItemMustBeSpecifiedForMarketplaceFulfilledRefund;
}

public class AmazonFBMRefundValidation : AmazonRefundBaseProcessorValidation<AmazonFBMRefundProcessor, MappedSellerRefund, SellerOrderReturnData>
{
	public override string GetChargeItemErrorMessage() =>
		AmazonMessages.ReturnChargeItemMustBeSpecifiedForSellerFulfilledRefund;
}

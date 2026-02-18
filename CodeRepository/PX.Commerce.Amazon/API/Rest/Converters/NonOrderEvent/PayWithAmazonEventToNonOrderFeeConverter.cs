using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class PayWithAmazonEventToNonOrderFeeConverter : IConverter<PayWithAmazonEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		public PayWithAmazonEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter) =>
			this.feeComponentConverter = feeComponentConverter;

		public IEnumerable<NonOrderFee> Convert(PayWithAmazonEvent payWithAmazonEvent)
		{
			if (payWithAmazonEvent is null)
				throw new PXArgumentException(nameof(payWithAmazonEvent), ErrorMessages.ArgumentNullException);

			if (!payWithAmazonEvent.IsValid)
				yield break;

			foreach (FeeComponent feeComponent in payWithAmazonEvent.FeeList.Where(feeComponent => feeComponent.IsValid))
				yield return this.feeComponentConverter.Convert(feeComponent);
		}
	}
}

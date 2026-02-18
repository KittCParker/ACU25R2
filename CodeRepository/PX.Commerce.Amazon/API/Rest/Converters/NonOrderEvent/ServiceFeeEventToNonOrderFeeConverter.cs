using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ServiceFeeEventToNonOrderFeeConverter : IConverter<ServiceFeeEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		public ServiceFeeEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter) =>
			this.feeComponentConverter = feeComponentConverter;

		public IEnumerable<NonOrderFee> Convert(ServiceFeeEvent serviceFeeEvent)
		{
			if (serviceFeeEvent is null)
				throw new PXArgumentException(nameof(serviceFeeEvent), ErrorMessages.ArgumentNullException);

			if (!serviceFeeEvent.IsValid)
				yield break;

			foreach (FeeComponent feeComponent in serviceFeeEvent.FeeList.Where(feeComponent => feeComponent.IsValid))
				yield return this.feeComponentConverter.Convert(feeComponent);
		}
	}
}

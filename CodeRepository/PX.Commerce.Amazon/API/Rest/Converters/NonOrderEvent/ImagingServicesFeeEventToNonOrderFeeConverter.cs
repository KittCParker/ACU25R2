using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class ImagingServicesFeeEventToNonOrderFeeConverter : IConverter<ImagingServicesFeeEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		public ImagingServicesFeeEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter) =>
			this.feeComponentConverter = feeComponentConverter;

		public IEnumerable<NonOrderFee> Convert(ImagingServicesFeeEvent imagingServicesFeeEvent)
		{
			if (imagingServicesFeeEvent is null)
				throw new PXArgumentException(nameof(imagingServicesFeeEvent), ErrorMessages.ArgumentNullException);

			if (!imagingServicesFeeEvent.IsValid)
				yield break;

			foreach (FeeComponent feeComponent in imagingServicesFeeEvent.FeeList.Where(feeComponent => feeComponent.IsValid))
				yield return this.feeComponentConverter.Convert(feeComponent);
		}
	}
}

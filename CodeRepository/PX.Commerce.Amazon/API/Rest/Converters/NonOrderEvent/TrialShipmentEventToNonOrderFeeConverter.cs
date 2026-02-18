using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class TrialShipmentEventToNonOrderFeeConverter : IConverter<TrialShipmentEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		public TrialShipmentEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter) =>
			this.feeComponentConverter = feeComponentConverter;

		public IEnumerable<NonOrderFee> Convert(TrialShipmentEvent trialShipmentEvent)
		{
			if (trialShipmentEvent is null)
				throw new PXArgumentException(nameof(trialShipmentEvent), ErrorMessages.ArgumentNullException);

			if (!trialShipmentEvent.IsValid)
				yield break;

			foreach (FeeComponent feeComponent in trialShipmentEvent.FeeList.Where(feeComponent => feeComponent.IsValid))
				yield return this.feeComponentConverter.Convert(feeComponent);
		}
	}
}

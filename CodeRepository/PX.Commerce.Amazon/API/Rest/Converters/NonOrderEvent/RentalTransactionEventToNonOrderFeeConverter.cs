using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class RentalTransactionEventToNonOrderFeeConverter : IConverter<RentalTransactionEvent, IEnumerable<NonOrderFee>>
	{
		private readonly IConverter<FeeComponent, NonOrderFee> feeComponentConverter;

		private readonly IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter;

		public RentalTransactionEventToNonOrderFeeConverter(IConverter<FeeComponent, NonOrderFee> feeComponentConverter, IConverter<ChargeComponent, NonOrderFee> chargeComponentConverter)
		{
			this.feeComponentConverter = feeComponentConverter;
			this.chargeComponentConverter = chargeComponentConverter;
		}

		public IEnumerable<NonOrderFee> Convert(RentalTransactionEvent rentalTransactionEvent)
		{
			if (rentalTransactionEvent is null)
				throw new PXArgumentException(nameof(rentalTransactionEvent), ErrorMessages.ArgumentNullException);

			if (rentalTransactionEvent.RentalFeeList != null)
			{
				foreach (FeeComponent feeComponent in rentalTransactionEvent.RentalFeeList.Where(feeComponent => feeComponent.IsValid))
					yield return this.feeComponentConverter.Convert(feeComponent);
			}

			if (rentalTransactionEvent.RentalChargeList != null)
			{
				foreach (ChargeComponent chargeComponent in rentalTransactionEvent.RentalChargeList.Where(chargeComponent => chargeComponent.IsValid))
					yield return this.chargeComponentConverter.Convert(chargeComponent);
			}
		}
	}
}

using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class SAFETReimbursementEventToNonOrderFeeConverter : IConverter<SAFETReimbursementEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(SAFETReimbursementEvent safetReimbursementEvent)
		{
			if (safetReimbursementEvent is null)
				throw new PXArgumentException(nameof(safetReimbursementEvent), ErrorMessages.ArgumentNullException);

			if (!safetReimbursementEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(safetReimbursementEvent.ReimbursedAmount.CurrencyAmount),
				FeeDescription = safetReimbursementEvent.SAFETClaimId.ToString(),
				PostedDate = safetReimbursementEvent.PostedDate,
				CurrencyCode = safetReimbursementEvent.ReimbursedAmount.CurrencyCode
			};
		}
	}
}

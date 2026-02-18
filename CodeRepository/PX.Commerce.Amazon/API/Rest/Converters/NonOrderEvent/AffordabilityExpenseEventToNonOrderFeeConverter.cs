using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Data;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Converters
{
	public class AffordabilityExpenseEventToNonOrderFeeConverter : IConverter<AffordabilityExpenseEvent, IEnumerable<NonOrderFee>>
	{
		public IEnumerable<NonOrderFee> Convert(AffordabilityExpenseEvent affordabilityExpenseEvent)
		{
			if (affordabilityExpenseEvent is null)
				throw new PXArgumentException(nameof(affordabilityExpenseEvent), ErrorMessages.ArgumentNullException);

			if (!affordabilityExpenseEvent.IsValid)
				yield break;

			yield return new NonOrderFee
			{
				Amount = System.Convert.ToDecimal(affordabilityExpenseEvent.TotalExpense.CurrencyAmount),
				FeeDescription = affordabilityExpenseEvent.TransactionType,
				PostedDate = affordabilityExpenseEvent.PostedDate,
				CurrencyCode = affordabilityExpenseEvent.TotalExpense.CurrencyCode
			};
		}
	}
}

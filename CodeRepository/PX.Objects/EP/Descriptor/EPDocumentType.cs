using System.Collections.Generic;
using PX.Objects.Common;

namespace PX.Objects.EP.Descriptor
{
	public class EPDocumentType
	{
		public IEnumerable<ValueLabelPair> ValueLabelList = new ValueLabelList
		{
			{ EPExpenseClaimDetails.DocType, Messages.ExpenseReceipt}
		};
	}
}

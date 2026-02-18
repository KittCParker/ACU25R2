using PX.Objects.EP;
using PX.Objects.GL;

namespace PX.Objects.CA
{
	public class CABankTransactionsHelper
	{
		public static bool IsMatchedToExpenseReceipt(CABankTranMatch match)
		{
			return match != null && match.DocModule == BatchModule.EP && match.DocType == EPExpenseClaimDetails.DocType;
		}

		public static bool IsMatchedToInvoice(CABankTran tran, CABankTranMatch match)
		{
			return !(match != null && (match.CATranID != null
									   || (match.DocType == CATranType.CABatch && match.DocModule == GL.BatchModule.AP)
									   || IsMatchedToExpenseReceipt(match)));
		}
	}
}

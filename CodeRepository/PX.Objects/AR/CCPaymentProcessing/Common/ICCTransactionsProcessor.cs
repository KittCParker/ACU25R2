using PX.Objects.AR.CCPaymentProcessing.Interfaces;
using PX.Objects.Extensions.PaymentTransaction;

namespace PX.Objects.AR.CCPaymentProcessing.Common
{
	public interface ICCTransactionsProcessor
	{
		void ProcessAuthorize(ICCPayment doc, IExternalTransaction tran);
		void ProcessIncreaseAuthorizedAmount(ICCPayment doc, IExternalTransaction tran);
		void ProcessAuthorizeCapture(ICCPayment doc, IExternalTransaction tran);
		void ProcessPriorAuthorizedCapture(ICCPayment doc, IExternalTransaction tran);
		void ProcessVoid(ICCPayment doc, IExternalTransaction tran);
		void ProcessVoidOrCredit(ICCPayment doc, IExternalTransaction tran);
		void ProcessCredit(ICCPayment doc, IExternalTransaction tran);
		void ProcessCaptureOnly(ICCPayment doc, IExternalTransaction tran);
		/// <summary>
		/// Update Level 3 data for transaction.
		/// </summary>
		/// <param name="doc">Document for processing.</param>
		/// <param name="tran">External transaction with Level 3 Data.</param>
		/// <returns></returns>
		void UpdateLevel3Data(Payment doc, IExternalTransaction tran);
	}
}

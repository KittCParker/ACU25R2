using PX.Objects.Extensions.PaymentTransaction;

namespace PX.Objects.AR.CCPaymentProcessing.Common
{
	public interface ICCPaymentProcessor
	{
		TranOperationResult Authorize(ICCPayment payment, bool aCapture);
		TranOperationResult IncreaseAuthorizedAmount(ICCPayment payment, int? transactionId);
		TranOperationResult Capture(ICCPayment payment, int? transactionId);
		TranOperationResult CaptureOnly(ICCPayment payment, string aAuthorizationNbr);
		TranOperationResult Credit(ICCPayment payment, string aExtRefTranNbr, string procCetnerId);
		TranOperationResult Credit(ICCPayment payment, int? transactionId);
		TranOperationResult Void(ICCPayment payment, int? transactionId);
		TranOperationResult VoidOrCredit(ICCPayment payment, int? transactionId);
		/// <summary>
		/// Update Level 3 data for transaction.
		/// </summary>
		/// <param name="payment">Document for processing.</param>
		/// <param name="transactionId">Transaction ID.</param>
		/// <returns></returns>
		TranOperationResult UpdateLevel3Data(Payment payment, int? transactionId);
	}
}

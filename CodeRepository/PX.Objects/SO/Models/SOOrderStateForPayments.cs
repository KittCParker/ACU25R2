namespace PX.Objects.SO
{
	public class SOOrderStateForPayments
	{
		public bool PaymentsAllowed;
		public bool CreatePaymentEnabled;
		public bool Inserted;
		public bool DocStatusAllowsPayment;
		public bool IsMixedOrder;
		public bool PaymentsAllowedByAmount;
		public bool RefundsAllowed;
		public bool RefundsAllowedByAmount;
		public bool CreateRefundEnabled;
		public string PaymentType;
		public bool ImportPaymentEnabled;
		public bool IsReqPrepaymentVisible;
		public bool ChildExists;
		public bool IsPrepaymentReqEnabled;
		public bool IsOverridePrepaymentEnabled;
		public bool IsIncreaseAuthorizedAmountEnabled;
	}
}

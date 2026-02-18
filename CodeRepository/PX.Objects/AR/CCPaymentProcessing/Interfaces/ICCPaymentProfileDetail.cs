namespace PX.Objects.AR.CCPaymentProcessing.Interfaces
{
	public interface ICCPaymentProfileDetail
	{
		int? PMInstanceID { get; set; }
		string PaymentMethodID { get; set; }
		string DetailID { get; set; }
		string Value { get; set; }
	}
}

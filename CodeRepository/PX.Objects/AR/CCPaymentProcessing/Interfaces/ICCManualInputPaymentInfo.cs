namespace PX.Objects.AR.CCPaymentProcessing.Interfaces
{
	public interface ICCManualInputPaymentInfo
	{
		string PCTranNumber
		{
			get; set;
		}

		string AuthNumber
		{
			get; set;
		}
	}
}

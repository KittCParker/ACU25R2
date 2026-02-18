using PX.CCProcessingBase.Interfaces.V2;

namespace PX.Objects.AR.CCPaymentProcessing.Wrappers
{
	public interface IBaseProfileProcessingWrapper
	{
		string CreateCustomerProfile();
		void DeleteCustomerProfile();
		string CreatePaymentProfile();
		CreditCardData GetPaymentProfile();
		CustomerData GetCustomerProfile(string customerProfileId);
		void DeletePaymentProfile();
	}
}

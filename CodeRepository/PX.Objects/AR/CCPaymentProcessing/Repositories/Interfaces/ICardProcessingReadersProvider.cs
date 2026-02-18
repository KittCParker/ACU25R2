using System.Collections.Generic;

using PX.CCProcessingBase;
using PX.Objects.AR.CCPaymentProcessing.Common;
namespace PX.Objects.AR.CCPaymentProcessing.Repositories
{
	public interface ICardProcessingReadersProvider
	{
		ICreditCardDataReader GetCardDataReader();
		IEnumerable<ICreditCardDataReader> GetCustomerCardsDataReaders();
		ICustomerDataReader GetCustomerDataReader();
		IDocDetailsDataReader GetDocDetailsDataReader();
		IProcessingCenterSettingsStorage GetProcessingCenterSettingsStorage();
		String2DateConverterFunc GetExpirationDateConverter();
		IPaymentMethodDataReader GetPaymentMethodDataReader();
	}
}

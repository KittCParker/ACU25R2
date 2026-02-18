using PX.Objects.AR.CCPaymentProcessing.Repositories;

namespace PX.Objects.AR.CCPaymentProcessing.Wrappers
{
	public interface ISetCardProcessingReadersProvider 
	{
		void SetProvider(ICardProcessingReadersProvider provider);
	}
}
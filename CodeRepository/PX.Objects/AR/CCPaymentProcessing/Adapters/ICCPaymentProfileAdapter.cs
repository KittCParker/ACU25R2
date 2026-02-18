using PX.Objects.AR.CCPaymentProcessing.Interfaces;
using PX.Data;
namespace PX.Objects.AR.CCPaymentProcessing
{
	public interface ICCPaymentProfileAdapter
	{
		ICCPaymentProfile Current { get; }
		PXCache Cache { get; }
	}
}

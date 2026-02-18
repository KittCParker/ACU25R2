using PX.Objects.AR;
using PX.Objects.CM;

namespace PX.Objects.CA
{
	public interface IAddARTransaction
	{
		ARPayment InitializeARPayment(ARPaymentEntry graph, ICADocSource parameters, CurrencyInfo aCuryInfo, bool aOnHold);
		void InitializeCurrencyInfo(ARPaymentEntry graph, ICADocSource parameters, CurrencyInfo aCuryInfo, ARPayment doc);
		decimal InitializeARAdjustment(ARPaymentEntry graph, ARAdjust adjustment, decimal curyAppliedAmt);
	}
}

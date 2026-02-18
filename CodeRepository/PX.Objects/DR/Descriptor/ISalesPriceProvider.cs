using PX.Objects.CM;
using PX.Objects.CR;
using PX.Objects.AR;

namespace PX.Objects.DR
{
	public interface ISalesPriceProvider
	{
		void SetFairValueSalesPrice(DRScheduleDetail scheduleDetail, ARTran artran, Location location, CurrencyInfo currencyInfo);

		decimal GetQuantityInBaseUOMs(ARTran tran);
	}
}

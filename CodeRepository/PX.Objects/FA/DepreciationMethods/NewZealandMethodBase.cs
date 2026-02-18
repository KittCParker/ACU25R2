using PX.Objects.GL;

namespace PX.Objects.FA.DepreciationMethods
{
	public abstract class NewZealandMethodBase : DepreciationMethodBase
	{
		protected virtual decimal GetDaysHeldInPeriod(FABookPeriod fABookPeriod, IYearSetup yearSetup)
		{

			if (fABookPeriod.StartDate.Value.DayOfYear == 32 && yearSetup.PeriodType == FinPeriodType.Month)
			{
				return 28;
			}

			return (decimal)(fABookPeriod.EndDate.Value - fABookPeriod.StartDate.Value).TotalDays;
		}
	}
}

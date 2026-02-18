using System;

namespace PX.Objects.PR.AUF
{
	public class EliRecord : CalculationItem
	{
		public EliRecord(DateTime checkDate, int pimID, string state, DateTime? periodStart, DateTime? periodEnd) :
			base(AufRecordType.Eli, checkDate, pimID, state, periodStart, periodEnd) { }

		public EliRecord(DateTime checkDate, int pimID, string state, DateTime? periodStart, DateTime? periodEnd, bool? paymentPeriodAlreadyExist) :
			base(AufRecordType.Eli, checkDate, pimID, state, periodStart, periodEnd, paymentPeriodAlreadyExist)
		{ }

		public override string ToString()
		{
			object[] lineData =
			{
				State,
				CheckDate,
				PimID,
				TotalWagesAndTips,
				TaxableWagesAndTips,
				TaxableTips,
				WithholdingAmount,
				Hours,
				Days,
				Weeks,
				PeriodStart,
				PeriodEnd
			};

			return FormatLine(lineData);
		}

		public bool IsResidentTax;
	}
}

using System;

namespace PX.Objects.PR.AUF
{
	public abstract class CalculationItem : AufRecord
	{
		protected CalculationItem(AufRecordType recordType, DateTime checkDate, int pimID, string state, DateTime? periodStart, DateTime? periodEnd) : base(recordType)
		{
			CheckDate = checkDate;
			PimID = pimID;
			State = state;
			TotalWagesAndTips = 0m;
			TaxableWagesAndTips = 0m;
			TaxableTips = 0m;
			WithholdingAmount = 0m;
			Hours = 0m;
			Days = (periodEnd - periodStart).Value.Days + 1;
			Weeks = ((decimal)((periodEnd - periodStart).Value.Days) + 1) / 7;
			PeriodStart = periodStart;
			PeriodEnd = periodEnd;
		}

		protected CalculationItem(AufRecordType recordType, DateTime checkDate, int pimID, string state, DateTime? periodStart, DateTime? periodEnd, bool? paymentPeriodAlreadyExist) : base(recordType)
		{
			CheckDate = checkDate;
			PimID = pimID;
			State = state;
			TotalWagesAndTips = 0m;
			TaxableWagesAndTips = 0m;
			TaxableTips = 0m;
			WithholdingAmount = 0m;
			Hours = 0m;
			Days = paymentPeriodAlreadyExist.Value ? 0m : (periodEnd - periodStart).Value.Days + 1;
			Weeks = paymentPeriodAlreadyExist.Value ? 0m : ((decimal)((periodEnd - periodStart).Value.Days) + 1) / 7;
			PeriodStart = periodStart;
			PeriodEnd = periodEnd;
		}

		public virtual string State { get; set; }
		public virtual DateTime CheckDate { get; set; }
		public virtual int PimID { get; set; }
		public virtual decimal? TotalWagesAndTips { get; set; }
		public virtual decimal? TaxableWagesAndTips { get; set; }
		public virtual decimal? TaxableTips { get; set; }
		public virtual decimal? WithholdingAmount { get; set; }
		public virtual decimal? Rate { get; set; }
		public virtual decimal? Hours { get; set; }
		public virtual decimal? Days { get; set; }
		public virtual decimal? Weeks { get; set; }
		public virtual DateTime? PeriodStart { get; set; }
		public virtual DateTime? PeriodEnd { get; set; }
	}
}

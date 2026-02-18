using System;

namespace PX.Objects.IN.Turnover
{
	public class TurnoverCalculationArgs
	{
		public virtual Guid? NoteID { get; set; } 

		public virtual int? BranchID { get; set; }

		public virtual string FromPeriodID { get; set; }

		public virtual string ToPeriodID { get; set; }

		public virtual int? SiteID { get; set; }

		public virtual int? ItemClassID { get; set; }

		public virtual int?[] Inventories { get; set; }

		public virtual bool IsFullCalc
		{
			get
			{
				return SiteID == null
					&& ItemClassID == null
					&& (Inventories?.Length ?? 0) == 0;
			}
		}

		public virtual int NumberOfDays { get; set; }
	}
}

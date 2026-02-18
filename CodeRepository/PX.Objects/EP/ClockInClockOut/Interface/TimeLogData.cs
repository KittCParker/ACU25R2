using PX.Common;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class TimeLogData
	{
		public int? ProjectID { get; set; }
		public int? TaskID { get; set; }
		public string DocumentNbr { get; set; }
		public string Summary { get; set; }
	}
}

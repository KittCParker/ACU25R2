namespace PX.Objects.PR
{
	public class ProratedOvertimeHoursItem
	{
		public decimal HoursValue { get; private set; }
		public decimal HoursToSplit { get; private set; }

		public ProratedOvertimeHoursItem(decimal hoursValue, decimal hoursToSplit)
		{
			HoursValue = hoursValue;
			HoursToSplit = hoursToSplit;
		}
	}
}

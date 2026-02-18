using PX.Common;
using PX.Data;
using System;

namespace PX.Objects.CS
{
	[PXInternalUseOnly]
	public class CSTimeSpanShortWith24HoursAttribute : PXTimeSpanLongAttribute
	{
		public CSTimeSpanShortWith24HoursAttribute()
		{
			Format = TimeSpanFormatType.ShortHoursMinutesCompact;
		}

		public static readonly int MinutesInDay = (int)TimeSpan.FromDays(1).TotalMinutes;
		public const string StringValueFor24Hours = "2400";
		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			bool use24Hours = e.ReturnValue is int value && value == MinutesInDay;

			base.FieldSelecting(sender, e);

			if (use24Hours && e.ReturnValue is string)
			{
				e.ReturnValue = StringValueFor24Hours;
			}
		}
	}

	[PXInternalUseOnly]
	public class CSDBTimeSpanShortWith24HoursAttribute : PXDBTimeSpanLongAttribute
	{
		public CSDBTimeSpanShortWith24HoursAttribute()
		{
			Format = TimeSpanFormatType.ShortHoursMinutesCompact;
		}

		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			bool use24Hours = e.ReturnValue is int value && value == CSTimeSpanShortWith24HoursAttribute.MinutesInDay;

			base.FieldSelecting(sender, e);

			if (use24Hours && e.ReturnValue is string)
			{
				e.ReturnValue = CSTimeSpanShortWith24HoursAttribute.StringValueFor24Hours;
			}
		}
	}
}

using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using System.Text;
using System;

namespace PX.Objects.CR
{
	public class CaseTimeSpentAttribute : PXDBTimeSpanLongAttribute
	{
		public CaseTimeSpentAttribute()
		{
			Format = TimeSpanFormatType.LongHoursMinutes;
		}

		public override void FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			if (e.NewValue is string stringValue)
			{
				int length = stringValue.Length;
				int index = (int)_Format;
				int maxLength = _lengths[index];

				if (length < maxLength)
				{
					StringBuilder bld = new StringBuilder(maxLength);

					// prepend the original value instead of appending in base class
					bld.Append(stringValue);

					for (int i = length; i < maxLength; i++)
					{
						bld.Append('0');
					}

					e.NewValue = stringValue = bld.ToString();
				}

				if (!string.IsNullOrEmpty(stringValue) && int.TryParse(stringValue.Replace(" ", "0"), out int val))
				{
					int minutes = val % 100;
					int hours = ((val - minutes) / 100) % 100;
					int days = (((val - minutes) / 100) - hours) / 100;

					if (Format == TimeSpanFormatType.LongHoursMinutes)
					{
						hours = (val - minutes) / 100;
						days = 0;
					}

					TimeSpan span = new TimeSpan(days, hours, minutes, 0);
					e.NewValue = (int)span.TotalMinutes;
				}
				else
				{
					e.NewValue = null;
				}
			}

			if (e.NewValue == null && _NullIsZero)
				e.NewValue = 0;
		}
	}
}

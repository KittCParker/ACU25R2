using PX.Data;
using PX.Common;
using System.Collections.Generic;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class TimeLogTypeListAttribute : PXStringListAttribute, IPXRowSelectedSubscriber
	{
		void IPXRowSelectedSubscriber.RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (e.Row == null) return;

			List<string> allowedValues = new List<string>();
			List<string> allowedLabels = new List<string>();

			foreach (EPTimeLogType timeLogType in PXSelect<EPTimeLogType>.Select(sender.Graph))
			{
				allowedValues.Add(timeLogType.TimeLogTypeID);
				allowedLabels.Add(timeLogType.Description);
			}

			SetList(sender, e.Row, _FieldName, allowedValues.ToArray(), allowedLabels.ToArray());
		}
	}
}

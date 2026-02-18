using PX.Data;
using PX.Common;
using System;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class ClockInTimerStatusAttribute : PXEventSubscriberAttribute, IPXRowSelectingSubscriber, IPXRowSelectedSubscriber, IPXRowInsertedSubscriber
	{
		Type _timerDataIDField;
		Type _startDateField;

		public ClockInTimerStatusAttribute(Type timerDataIDField, Type startDateField)
		{
			_timerDataIDField = timerDataIDField;
			_startDateField = startDateField;
		}

		void IPXRowSelectingSubscriber.RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			using (new PXConnectionScope())
			{
				SetClockInTimerStatus(sender, e.Row);
			}
		}

		void IPXRowSelectedSubscriber.RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			SetClockInTimerStatus(sender, e.Row);
		}

		void IPXRowInsertedSubscriber.RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			SetClockInTimerStatus(sender, e.Row);
		}

		private void SetClockInTimerStatus(PXCache sender, object row)
		{
			if (row == null) return;

			string status = EPTimerStatus.Unavailable;
			int? timerDataID = sender.GetValue(row, _timerDataIDField.Name) as int?;
			DateTime? startDate = sender.GetValue(row, _startDateField.Name) as DateTime?;

			EPEmployee employee = PXSelect<EPEmployee, Where<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>>.SelectSingleBound(sender.Graph, null);
			if (employee != null && employee.GetExtension<EPEmployeeClockIn>() is EPEmployeeClockIn employeeClockIn)
			{
				if (startDate == null)
				{
					status = EPTimerStatus.Stopped;
				}
				else if (timerDataID == employeeClockIn.ActiveClockInTimerID)
				{
					status = EPTimerStatus.Running;
				}
				else
				{
					status = EPTimerStatus.Paused;
				}
			}

			sender.SetValue(row, _FieldName, status);
		}
	}
}

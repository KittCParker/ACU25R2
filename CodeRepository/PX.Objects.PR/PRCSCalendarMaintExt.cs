using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;
using System.Linq;

namespace PX.Objects.PR
{
	public class PRCSCalendarMaintExt : PXGraphExtension<CSCalendarMaint>
	{
		public SelectFrom<PREmployee>
			.InnerJoin<PREmployeeClass>
				.On<PREmployee.employeeClassID.IsEqual<PREmployeeClass.employeeClassID>>
			.Where<PREmployee.calendarIDUseDflt.IsEqual<True>
				.And<PREmployeeClass.calendarID.IsEqual<P.AsString>>
					.Or<PREmployee.calendarIDUseDflt.IsEqual<False>
						.And<PREmployee.calendarID.IsEqual<P.AsString>>>>.View EmployeesByCalendar;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		protected virtual void _(Events.RowPersisted<CSCalendar> e)
		{
			CSCalendar row = e.Row;

			if (row == null)
			{
				return;
			}

			if (e.TranStatus == PXTranStatus.Open && e.Operation == PXDBOperation.Update)
			{
				foreach (PREmployee employee in EmployeesByCalendar.Select(row.CalendarID, row.CalendarID).ToList())
				{
					// Retrieves the calculated value for the HoursPerYear field based on the HoursPerWeek attribute.
					PXFieldState fieldState = EmployeesByCalendar.Cache.GetValueExt<PREmployee.hoursPerYear>(employee) as PXFieldState;

					if (fieldState != null && fieldState.Value != null)
					{
						employee.HoursPerYear = Convert.ToDecimal(fieldState.Value);

						EmployeesByCalendar.Update(employee);
					}
				}
			}
		}
	}
}

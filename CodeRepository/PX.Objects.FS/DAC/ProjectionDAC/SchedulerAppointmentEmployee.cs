using PX.Data;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	[Serializable]
	[PXProjection(typeof(Select<FSAppointmentEmployee>))]
	[PXHidden]
	public class SchedulerAppointmentEmployee : PXBqlTable, IBqlTable
	{
		#region EmployeeID
		public abstract class employeeID : PX.Data.BQL.BqlInt.Field<employeeID> { }

		[PXDBInt(BqlField = typeof(FSAppointmentEmployee.employeeID))]
		public virtual int? EmployeeID { get; set; }
		#endregion

		#region AppointmentID
		public abstract class appointmentID : PX.Data.BQL.BqlInt.Field<appointmentID> { }

		[PXDBInt(BqlField = typeof(FSAppointmentEmployee.appointmentID))]
		public virtual int? AppointmentID { get; set; }
		#endregion

		#region IsFilteredOut
		public abstract class isFilteredOut : Data.BQL.BqlBool.Field<isFilteredOut> { }

		[PXBool]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual bool? IsFilteredOut { get; set; }
		#endregion
	}
}

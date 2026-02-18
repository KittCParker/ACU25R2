using System;
using PX.Data;

namespace PX.Objects.FS
{

	[System.SerializableAttribute]
	[PXHidden]
	public class SchedulerAppointmentFilter : PXBqlTable, PX.Data.IBqlTable
    {
		#region AppointmentID
		public abstract class appointmentID : PX.Data.BQL.BqlInt.Field<appointmentID> { }

		[PXInt]
		public virtual int? AppointmentID { get; set; }
		#endregion

		#region SearchAppointmentID
		public abstract class searchAppointmentID : PX.Data.BQL.BqlInt.Field<searchAppointmentID> { }

		/// <summary>
		/// Current appointment ID, that is the appointment that is highlighted in the UI
		/// </summary>
		[PXInt]
		public virtual int? SearchAppointmentID { get; set; }
		#endregion

		#region AssignableAppointmentID
		/// <summary>
		/// Passed from UI to the server for testing assignability from this appointment to other employees
		/// </summary>
		public abstract class assignableAppointmentID : PX.Data.BQL.BqlInt.Field<assignableAppointmentID> { }

		[PXInt]
		public virtual int? AssignableAppointmentID { get; set; }
		#endregion

		#region AssignableSOID
		/// <summary>
		/// Passed from UI to the server for testing assignability of this server order to employees
		/// </summary>
		public abstract class assignableSOID : PX.Data.BQL.BqlInt.Field<assignableSOID> { }

		[PXInt]
		public virtual int? AssignableSOID { get; set; }
		#endregion

		#region AssignableSODetID
		/// <summary>
		/// Passed from UI to the server for testing assignability of this service to employees
		/// </summary>
		public abstract class assignableSODetID : PX.Data.BQL.BqlInt.Field<assignableSODetID> { }

		[PXInt]
		public virtual int? AssignableSODetID { get; set; }
		#endregion
	}
}

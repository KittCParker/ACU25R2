using System;
using PX.Data;

namespace PX.Objects.FS
{
    [Serializable]
	[PXHidden]
	public class LastUpdatedAppointmentFilter : PXBqlTable, IBqlTable
    {
		#region AppointmentID
		public abstract class appointmentID : PX.Data.BQL.BqlInt.Field<appointmentID> { }

		[PXInt]
		public virtual int? AppointmentID { get; set; }
		#endregion
	}
}

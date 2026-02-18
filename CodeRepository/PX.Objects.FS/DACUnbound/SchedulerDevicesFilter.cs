using System;
using PX.Data;

namespace PX.Objects.FS
{
	[System.SerializableAttribute]
	[PXHidden]
	public class SchedulerDevicesFilter : PXBqlTable, PX.Data.IBqlTable
	{
		#region SelectedEmployeeIDs
		public abstract class selectedEmployeeIDs : PX.Data.BQL.BqlString.Field<selectedEmployeeIDs> { }

		[PXString]
		public virtual string SelectedEmployeeIDs { get; set; }
		#endregion
	}
}

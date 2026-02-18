using System;
using PX.Data;

namespace PX.Objects.FS
{
    [System.SerializableAttribute]
	[PXHidden]
	public class SchedulerSOFilter : PXBqlTable, PX.Data.IBqlTable
    {
		#region SOID
		public abstract class sOID : PX.Data.BQL.BqlInt.Field<sOID> { }

		[PXInt]
		public virtual int? SOID { get; set; }
		#endregion
	}
}

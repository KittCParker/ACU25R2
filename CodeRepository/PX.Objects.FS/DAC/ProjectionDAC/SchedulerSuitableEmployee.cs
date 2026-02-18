using PX.Data;
using System;
using PX.Objects.AP;

namespace PX.Objects.FS
{
	/// <exclude/>
	[Serializable]
	[PXProjection(typeof(Select<Vendor>))]
	[PXHidden]
	public class SchedulerSuitableEmployee: PXBqlTable, IBqlTable
	{
		#region BAccountID
		[PXDBInt(BqlField = typeof(Vendor.bAccountID))]
		[PXUIField(DisplayName = "Employee ID")]
		public virtual int? BAccountID { get; set; }
		public abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }
		#endregion

		#region IsDefault
		[PXBool]
		public virtual bool? IsDefault { get; set; }
		public abstract class isDefault : PX.Data.BQL.BqlInt.Field<isDefault> { }
		#endregion

		#region IsUnsuitable
		[PXBool]
		public virtual bool? IsUnsuitable { get; set; }
		public abstract class isUnsuitable : PX.Data.BQL.BqlInt.Field<isUnsuitable> { }
		#endregion

		#region IsNotRecommended
		[PXBool]
		public virtual bool? IsNonRecommended { get; set; }
		public abstract class isNonRecommended : PX.Data.BQL.BqlInt.Field<isNonRecommended> { }
		#endregion

		#region Label
		[PXString]
		public virtual string Label { get; set; }
		public abstract class label : PX.Data.BQL.BqlString.Field<label> { }
		#endregion

		#region Type
		[PXDBString(BqlField = typeof(Vendor.type))]
		public virtual String Type { get; set; }
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		#endregion
	}
}

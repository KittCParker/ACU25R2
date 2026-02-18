using PX.Data;

namespace PX.Objects.AP
{
	public class APEditReportFilter : PXBqlTable, IBqlTable
	{
		#region Prebooked
		public abstract class prebooked : PX.Data.BQL.BqlBool.Field<prebooked> { }
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Include Pre-Released Transactions", FieldClass = "Prebooking")]
		public virtual bool? Prebooked
		{
			get;
			set;
		}
		#endregion
	}
}

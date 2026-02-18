using PX.Data;

namespace PX.Objects.CR.BackwardCompatibility
{
	[PXHidden]
	public class DACWithOwnerID : PXBqlTable, IBqlTable
	{
		#region OwnerID
		public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }

		[PXOwnerSelector]
		[PXDBInt]
		[PXUIField(DisplayName = "Owner")]
		public virtual int? OwnerID { get; set; }
		#endregion
	}
}

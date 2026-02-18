using PX.Data;
using PX.Data.BQL;
using PX.TM;

namespace PX.Objects.CR.CRMarketingListMaint_Extensions
{
	[PXHidden]
	public class AddMembersToNewListFilter : PXBqlTable, IBqlTable
	{
		#region MailListCode

		// Acuminator disable once PX1030 PXDefaultIncorrectUse [required filter]]
		[PXString(30, IsUnicode = true)]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[PXDimension(CRMarketingList.mailListCode.DimensionName)]
		[PXUIField(DisplayName = "Marketing List ID", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string MailListCode { get; set; }
		public abstract class mailListCode : BqlString.Field<mailListCode> { }

		#endregion

		#region Name

		// Acuminator disable once PX1030 PXDefaultIncorrectUse [required filter]]
		[PXString(50, IsUnicode = true)]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[PXUIField(DisplayName = "List Name", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Name { get; set; }
		public abstract class name : BqlString.Field<name> { }

		#endregion

		#region OwnerID

		[Owner]
		public virtual int? OwnerID { get; set; }
		public abstract class ownerID : BqlInt.Field<ownerID> { }

		#endregion
	}
}

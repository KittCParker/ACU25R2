using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.CR.CRMarketingListMaint_Extensions
{
	[PXHidden]
	public class AddMembersToExistingListsFilter : PXBqlTable, IBqlTable
	{
		#region Caption

		[PXString]
		[PXUIField(DisplayName = "Caption")]
		public string Caption { get; set; }
		public abstract class caption : BqlString.Field<caption> {}

		#endregion
	}
}

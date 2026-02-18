#nullable enable

using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	public class PMProjectLinkType : PXBqlTable, IBqlTable
	{
		[PXString(IsKey = true)]
		[PXUIField(DisplayName = "Type")]
		public virtual string? TypeID { get; set; }
		public abstract class typeID : BqlString.Field<typeID> {}

		[PXString(IsUnicode = true)]
		[PXUIField(DisplayName = "Name")]
		public virtual string? TypeName { get; set; }
		public abstract class typeName : BqlString.Field<typeName> {}
	}
}

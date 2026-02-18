#nullable enable

using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	public class PMEntityToLinkFilter : PXBqlTable, IBqlTable
	{
		[PXInt]
		[PXUIField(DisplayName = "Project")]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		[PXString]
		[PXStringList]
		[PXUIField(DisplayName = "")]
		public virtual string? LinkType { get; set; }
		public abstract class linkType : BqlString.Field<linkType> {}
	}
}

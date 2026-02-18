#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.Wiki.Tags;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	public class PMCreateNewTagInPlaceFilter : PXBqlTable, IBqlTable
	{
		[PXString]
		[PXUIField(DisplayName = "Tag Name", Required = true)]
		public virtual string? TagName { get; set; }
		public abstract class tagName : BqlString.Field<tagName> {}

		[PXGuid]
		[PXUIField(DisplayName = "Parent Tag", Required = true)]
		[SingleTagSelector(IncludeAllTags = true)]
		public virtual Guid? ParentTagID { get; set; }
		public abstract class parentTagID : BqlGuid.Field<parentTagID> {}

		[PXGuid]
		[PXUIField(DisplayName = "Copy Access Rights From", Required = true)]
		[SingleTagSelector]
		public virtual Guid? AccessTagID { get; set; }
		public abstract class accessTagID : BqlGuid.Field<accessTagID> {}
	}
}

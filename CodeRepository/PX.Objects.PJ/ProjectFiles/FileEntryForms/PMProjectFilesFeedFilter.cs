#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.Wiki.Tags;
using PX.Objects.PM.ProjectFiles.ProjectEntities;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	public class PMProjectFilesFeedFilter : PXBqlTable, IBqlTable
	{
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "")]
		public virtual bool? IsShown { get; set; }
		public abstract class isShown : BqlBool.Field<isShown> {}

		[PXString]
		[PXStringList]
		[PXDefault(PMLinkTypeID.All, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "")]
		public virtual string? LinkType { get; set; }
		public abstract class linkType : BqlString.Field<linkType> {}

		[PXGuid]
		[PXUIField(DisplayName = "")]
		[PMEntityFilterSelector]
		public virtual Guid? LinkedDocumentNoteID { get; set; }
		public abstract class linkedDocumentNoteID : BqlGuid.Field<linkedDocumentNoteID> {}

		[PXString]
		[PXUIField(DisplayName = "")]
		public virtual string? FileName { get; set; }
		public abstract class fileName : BqlString.Field<fileName> {}

		[PXGuid]
		[PXUIField(DisplayName = "")]
		[PXSelector(
			typeof(SelectFrom<Tag>.OrderBy<Tag.tagCD.Asc>.SearchFor<Tag.tagID>),
			typeof(Tag.tagCD),
			SubstituteKey = typeof(Tag.tagCD))]
		public virtual Guid? Tag { get; set; }
		public abstract class tag : BqlGuid.Field<tag> {}

		[PXBool]
		[PXUIField(DisplayName = "My Files")]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? ShowMyFilesOnly { get; set; }
		public abstract class showMyFilesOnly : BqlBool.Field<showMyFilesOnly> {}

		[PXDate]
		[PXUIField(DisplayName = "From Date")]
		public virtual DateTime? FromDate { get; set; }
		public abstract class fromDate : BqlDateTime.Field<fromDate> {}

		[PXDate]
		[PXUIField(DisplayName = "To Date")]
		public virtual DateTime? ToDate { get; set; }
		public abstract class toDate : BqlDateTime.Field<toDate> {}

		[PXBool]
		[PXUIField(DisplayName = "")]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsHeaderShown { get; set; }
		public abstract class isHeaderShown : BqlBool.Field<isHeaderShown> {}
	}
}

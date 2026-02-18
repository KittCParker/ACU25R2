#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.Wiki.Tags;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	[PXBreakInheritance]
	public class PMUploadFileTag : UploadFileTag, IBqlTable
	{
		[PXDBGuid(IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "File ID")]
		public override Guid? FileID { get; set; }
		public new abstract class fileID : BqlGuid.Field<fileID> {}

		[PXDBGuid(IsKey = true)]
		[PXDefault]
		public override Guid? TagID { get; set; }
		public new abstract class tagID : BqlGuid.Field<tagID> {}

		#region Redeclarations

		public new abstract class createdByID : BqlGuid.Field<createdByID> {}
		public new abstract class createdByScreenID : BqlString.Field<createdByScreenID> {}
		public new abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}
		public new abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> {}
		public new abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> {}
		public new abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> {}

		#endregion
	}
}

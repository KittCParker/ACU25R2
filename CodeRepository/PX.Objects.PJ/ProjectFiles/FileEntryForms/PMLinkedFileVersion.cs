#nullable enable

using PX.Data;
using PX.Data.BQL;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	// Acuminator disable once PX1065 NoBqlFieldForDacFieldProperty [Data is base DAC field]
	[PXHidden]
	public class PMLinkedFileVersion : UploadFileRevisionNoData
	{
		[PXString]
		[PXUIField(DisplayName = "Version", Enabled = false)]
		public virtual string? FullVersion { get; set; }
		public abstract class fullVersion : BqlString.Field<fullVersion> {}

		[PXString]
		[PXUIField(DisplayName = "Creation Date", Enabled = false)]
		public virtual string? CreationDate { get; set; }
		public abstract class creationDate : BqlString.Field<creationDate> {}

		#region Redeclarations

		public new abstract class blobData : BqlByteArray.Field<blobData> {}
		public new abstract class blobHandler : BqlGuid.Field<blobHandler> {}
		public new abstract class comment : BqlString.Field<comment> {}
		public new abstract class createdByID : BqlGuid.Field<createdByID> {}
		public new abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}
		public new abstract class dataSize : BqlLong.Field<dataSize> {}
		public new abstract class fileID : BqlGuid.Field<fileID> {}
		public new abstract class fileRevisionID : BqlInt.Field<fileRevisionID> {}
		public new abstract class originalName : BqlString.Field<originalName> {}
		public new abstract class originalTimestamp : BqlDateTime.Field<originalTimestamp> {}
		public new abstract class readableSize : BqlString.Field<readableSize> {}
		public new abstract class size : BqlInt.Field<size> {}

		#endregion
	}
}

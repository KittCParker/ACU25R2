using PX.Data;
using PX.Data.BQL;
using PX.Objects.PJ.Common.Descriptor;
using System;
using CRActivity = PX.Objects.CR.CRActivity;

namespace PX.Objects.PJ.RequestsForInformation.PJ.DAC
{
	[PXCacheName(CacheNames.RequestForInformationAttachment)]
	[Serializable]
	[PXProjection(typeof(Select5<RequestForInformation,
			LeftJoin<CRActivity, On<RequestForInformation.noteID, Equal<CRActivity.refNoteID>>,
			LeftJoin<NoteDoc, On<CRActivity.noteID, Equal<NoteDoc.noteID>,
							  Or<RequestForInformation.noteID, Equal<NoteDoc.noteID>>>>>,
			Where<NoteDoc.fileID, IsNotNull>,
			Aggregate<GroupBy<NoteDoc.fileID>>>), Persistent = false)]
	public class RequestForInformationAttachment : PXBqlTable, IBqlTable
	{
		public abstract class requestForInformationCd : BqlString.Field<requestForInformationCd> { }
		[PXDBString(IsUnicode = true, IsKey = true, BqlField = typeof(RequestForInformation.requestForInformationCd))]
		public virtual string RequestForInformationCd { get; set; }

		public abstract class fileID : BqlGuid.Field<fileID> { }
		[PXDBGuid(IsKey = true, BqlField = typeof(NoteDoc.fileID))]
		public Guid? FileID { get; set; }

		public abstract class outgoing : BqlBool.Field<outgoing> { }
		[PXDBBool(BqlField = typeof(CRActivity.outgoing))]
		public virtual bool? Outgoing { get; set; }
	}
}

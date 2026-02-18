using System;
using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Objects.CR
{
	[Serializable]
	[PXHidden]
	public class CRActivityPin : PXBqlTable, IBqlTable
	{
		#region NoteID
		[PXParent(typeof(SelectFrom<CRActivity>.
			Where<CRActivity.noteID.IsEqual<CRActivityPin.noteID.FromCurrent>>))]
		[PXParent(typeof(SelectFrom<CRSMEmail>.
			Where<CRSMEmail.noteID.IsEqual<CRActivityPin.noteID.FromCurrent>>))]
		[PXParent(typeof(SelectFrom<CRPMTimeActivity>.
			Where<CRPMTimeActivity.noteID.IsEqual<CRActivityPin.noteID.FromCurrent>>))]
		[PXDBGuid(IsKey = true)]
		[PXDBDefault(typeof(CRActivity.noteID))]
		[PXUIField(Visible = false, DisplayName = "NoteID of Pinned Activity")]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID(IsKey = true)]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedByID
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region Tstamp
		[PXDBTimestamp()]
		public virtual byte[] Tstamp { get; set; }
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		#endregion
	}
}

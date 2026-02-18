#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.PM.DAC.Reports
{
	/// <summary>
	/// Represents a batch of <see cref="PMTran"> project transactions</see>.
	/// Light version of <see cref="PM.PMRegister">PMRegister</see>.
	/// Used in Substantiated Billing report (PM650000).
	/// </summary>
	[PXCacheName(Messages.PMRegister)]
	[ReportNotePrimaryGraph(nameof(OrigNoteID))]
	public class PMRegister : PXBqlTable, IBqlTable
	{
		/// <summary>
		/// The identifier of the functional area, to which the batch belongs.
		/// </summary>
		[PXDBString(2, IsKey = true, IsFixed = true)]
		[PXUIField(DisplayName = "Source")]
		public virtual string? Module { get; set; }
		public abstract class module : BqlString.Field<module> {}

		/// <summary>
		/// The reference number of the document.
		/// </summary>
		[PXDBString(PM.PMRegister.refNbr.Length, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Ref. Number")]
		public virtual string? RefNbr { get; set; }
		public abstract class refNbr : BqlString.Field<refNbr> {}

		/// <summary>
		/// NoteID of the original document.
		/// </summary>
		[PXRefNote(LastKeyOnly = true)]
		[PXUIField(DisplayName = "Orig. Doc. Nbr.")]
		public virtual Guid? OrigNoteID { get; set; }
		public abstract class origNoteID : BqlGuid.Field<origNoteID> {}

		[PXNote]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : BqlGuid.Field<noteID> {}
	}
}

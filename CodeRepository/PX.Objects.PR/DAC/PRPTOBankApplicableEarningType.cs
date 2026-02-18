using System;
using System.Diagnostics;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.EP;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the information related to the applicable earning type of a PTO bank. The information will be displayed on the PTO Banks (PR204000) form.
	/// </summary>
	[Serializable]
	[PXCacheName(Messages.PRPTOBankApplicableEarningType)]
	[DebuggerDisplay("{GetType().Name,nq}: BankID = {BankID,nq}, EarningTypeCD = {EarningTypeCD,nq}")]
	public class PRPTOBankApplicableEarningType : PXBqlTable, IBqlTable
	{
		#region Keys
		/// <summary>
		/// Primary Key
		/// </summary>
		public class PK : PrimaryKeyOf<PRPTOBankApplicableEarningType>.By<bankID, earningTypeCD>
		{
			public static PRPTOBankApplicableEarningType Find(PXGraph graph, string bankID, string earningTypeCD, PKFindOptions options = PKFindOptions.None) => FindBy(graph, bankID, earningTypeCD, options);
		}

		/// <summary>
		/// Foreign Keys
		/// </summary>
		public static class FK
		{
			/// <summary>
			/// PTO Bank
			/// </summary>
			public class PTOBank : PRPTOBank.PK.ForeignKeyOf<PRPTOBankApplicableEarningType>.By<bankID> { }
			/// <summary>
			/// Earning Type
			/// </summary>
			public class EarningType : EPEarningType.PK.ForeignKeyOf<PRPTOBankApplicableEarningType>.By<earningTypeCD> { }
		}
		#endregion

		#region BankID
		/// <summary>
		/// The unique identifier of a PTO bank to be used for the paid time off calculation.
		/// </summary>
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXDBDefault(typeof(PRPTOBank.bankID))]
		[PXUIField(DisplayName = "PTO Bank")]
		[PXParent(typeof(SelectFrom<PRPTOBank>.Where<PRPTOBank.bankID.IsEqual<bankID.FromCurrent>>))]
		[PXForeignReference(typeof(FK.PTOBank))]
		[PXReferentialIntegrityCheck]
		public virtual string BankID { get; set; }
		public abstract class bankID : PX.Data.BQL.BqlString.Field<bankID> { }
		#endregion

		#region EarningTypeCD
		/// <summary>
		/// The user-friendly unique identifier of an earning type applicable to the PTO bank.
		/// </summary>
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXDefault]
		[PXUIField(DisplayName = "Earning Type")]
		[PXSelector(typeof(SearchFor<EPEarningType.typeCD>))]
		[PXReferentialIntegrityCheck]
		[PTOBanksEditRestriction]
		public virtual string EarningTypeCD { get; set; }
		public abstract class earningTypeCD : PX.Data.BQL.BqlString.Field<earningTypeCD> { }
		#endregion

		#region System Columns
		#region TStamp
		public abstract class tStamp : PX.Data.BQL.BqlByteArray.Field<tStamp> { }
		[PXDBTimestamp]
		public byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}
}

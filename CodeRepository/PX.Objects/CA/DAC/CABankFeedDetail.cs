using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM;
using System;
namespace PX.Objects.CA
{
	/// <summary>
	/// Contains the information about the feed account associated with Bank Feed.
	/// </summary>
	[PXCacheName("Bank Feed Detail")]
    public class CABankFeedDetail : PXBqlTable, IBqlTable
    {
        #region Keys
        public class PK : PrimaryKeyOf<CABankFeedDetail>.By<bankFeedID, lineNbr>
        {
            public static CABankFeedDetail Find(PXGraph graph, string bankFeedID, int? bankFeedDetailID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, bankFeedID, bankFeedDetailID, options);
        }

        public static class FK
        {
            public class BankFeed : CABankFeed.PK.ForeignKeyOf<CABankFeedDetail>.By<bankFeedID> { }
            public class CashAccount : CA.CashAccount.PK.ForeignKeyOf<CABankFeedDetail>.By<cashAccountID> { }
        }
		#endregion

		#region BankFeedID
		public abstract class bankFeedID : PX.Data.BQL.BqlString.Field<bankFeedID> { }
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(CABankFeed.bankFeedID))]
		[PXParent(typeof(FK.BankFeed))]
		public virtual string BankFeedID { get; set; }
		#endregion

		#region LineNbr
		[PXDBInt(IsKey = true)]
		[PXLineNbr(typeof(CABankFeed))]
		[PXUIField(Visible = false)]
        public virtual int? LineNbr { get; set; }
        public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
        #endregion

        #region AccountID
        [PXDBString(100, IsUnicode = true)]
        [PXUIField(DisplayName = "Account ID", Enabled = false)]
        public virtual string AccountID { get; set; }
        public abstract class accountID : PX.Data.BQL.BqlString.Field<accountID> { }
        #endregion

        #region AccountName
        [PXDBString(250)]
        [PXUIField(DisplayName = "Account Name", Enabled = false)]
        public virtual string AccountName { get; set; }
        public abstract class accountName : PX.Data.BQL.BqlString.Field<accountName> { }
		#endregion

		#region Account Mask
		[PXDBString(50)]
        [PXUIField(DisplayName = "Account Mask", Enabled = false)]
        public virtual string AccountMask { get; set; }
        public abstract class accountMask : PX.Data.BQL.BqlString.Field<accountMask> { }
        #endregion

        #region AccountType
        [PXDBString(100)]
        [PXUIField(DisplayName = "Account Type", Enabled = false)]
        public virtual string AccountType { get; set; }
        public abstract class accountType : PX.Data.BQL.BqlString.Field<accountType> { }
        #endregion

        #region SubType
        [PXDBString(100)]
        [PXUIField(DisplayName = "Account Subtype", Enabled = false)]
        public virtual string AccountSubType { get; set; }
        public abstract class accountSubType : PX.Data.BQL.BqlString.Field<accountSubType> { }
		#endregion

		#region Currency
		public abstract class currency : PX.Data.BQL.BqlString.Field<currency> { }
		[PXDBString(5, IsUnicode = true)]
		[PXSelector(typeof(Search<CurrencyList.curyID, Where<CurrencyList.isActive, Equal<True>,
			And<CurrencyList.isFinancial, Equal<True>>>>), ValidateValue = false)]
		[PXUIField(DisplayName = "Currency", Enabled = false)]
		public virtual string Currency { get; set; }
		#endregion

		#region Descr
		[PXDBString(60)]
        [PXUIField(DisplayName = "Description")]
        public virtual string Descr { get; set; }
        public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }
		#endregion

		#region CashAccountID
		public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID> { }
		[PXDBInt]
		[PXSelector(typeof(Search<CashAccount.cashAccountID>), SubstituteKey = typeof(CashAccount.cashAccountCD),
			DescriptionField = typeof(CashAccount.descr))]
		[PXUIField(DisplayName = "Cash Account")]
		public virtual int? CashAccountID { get; set; }
		#endregion

		#region StatementPeriod
		[PXDefault(CABankFeedStatementPeriod.Month)]
		[PXDBString]
		[CABankFeedStatementPeriod.List]
		[PXUIField(DisplayName = "Statement Period")]
		public virtual string StatementPeriod { get; set; }
		public abstract class statementPeriod : PX.Data.BQL.BqlString.Field<statementPeriod> { }
		#endregion

		#region StatementStartDay
		[PXDefault(1)]
		[PXDBInt]
		[CABankFeedStatementStartDay(typeof(statementPeriod))]
		[PXUIField(DisplayName = "Statement Start Day")]
		public virtual int? StatementStartDay { get; set; }
		public abstract class statementStartDay : PX.Data.BQL.BqlInt.Field<statementStartDay> { }
		#endregion

		#region ImportStartDate
		public abstract class importStartDate : PX.Data.BQL.BqlDateTime.Field<importStartDate> { }
		[PXDate]
		[PXUIField(DisplayName = "Import Transactions From", Enabled = false)]
		public virtual DateTime? ImportStartDate { get; set; }
		#endregion

		#region OverrideDate
		public abstract class overrideDate : PX.Data.BQL.BqlBool.Field<overrideDate> { }
		/// <summary>
		/// A Boolean value that indicates whether the import start date was overridden by a user.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? OverrideDate { get; set; }

		#endregion

		#region ManualImportDate
		public abstract class manualImportDate : PX.Data.BQL.BqlDateTime.Field<manualImportDate> { }
		/// <summary>
		/// The manual import start date to retrieve new transactions for the bank feed account. 
		/// </summary>
		[PXDBDate]
		public virtual DateTime? ManualImportDate { get; set; }

		#endregion

		#region RetrievalStatus
		public abstract class retrievalStatus : PX.Data.BQL.BqlString.Field<retrievalStatus> { }
		[PXDBString(1, IsFixed = true)]
		[CABankFeedRetrievalStatus.List]
		[PXUIField(DisplayName = "Retrieval Status", Enabled = false)]
		public virtual string RetrievalStatus { get; set; }
		#endregion

		#region RetrievalDate
		public abstract class retrievalDate : PX.Data.BQL.BqlDateTime.Field<retrievalDate> { }
		[PXDBDate(PreserveTime = true)]
		[PXUIField(DisplayName = "Retrieval Date", Enabled = false)]
		public DateTime? RetrievalDate { get; set; }
		#endregion

		#region ErrorMessage
		public abstract class errorMessage : PX.Data.BQL.BqlString.Field<errorMessage> { }
		[PXDBString(250, IsUnicode = true)]
		[PXUIField(DisplayName = "Error message", Enabled = false)]
		public virtual string ErrorMessage { get; set; }
		#endregion

		#region Hidden
		public abstract class hidden : PX.Data.BQL.BqlBool.Field<hidden> { }
		/// <summary>
		/// Specifies (if set to <c>true</c>) that this Cash Account has been hidden from details on the Bank Feed (CA205500) form.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Hidden", Enabled = false)]
		public virtual bool? Hidden { get; set; }
		#endregion

		#region FileID
		public new abstract class fileID : PX.Data.BQL.BqlGuid.Field<fileID> { }

		/// <summary>
		/// Defines the current file to process or the last processed one for the feed account.
		/// </summary>
		[PXDBGuid]
		public virtual Guid? FileID { get; set; }
		#endregion

		#region FileRevisionID
		public new abstract class fileRevisionID : PX.Data.BQL.BqlInt.Field<fileRevisionID> { }

		/// <summary>
		/// Defines the current file revision to process or the last processed one for the feed account.
		/// </summary>
		[PXDBInt]
		public virtual int? FileRevisionID { get; set; }
		#endregion

		#region FileDateTime
		public abstract class fileDateTime : PX.Data.BQL.BqlDateTime.Field<fileDateTime> { }

		/// <summary>
		/// Defines the current file date and time to process or the last processed one for the feed account.
		/// </summary>
		[PXDBDate(PreserveTime = true)]
		public DateTime? FileDateTime { get; set; }
		#endregion

		#region Tstamp
		[PXDBTimestamp()]
        [PXUIField(DisplayName = "Tstamp")]
        public virtual byte[] Tstamp { get; set; }
        public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
        #endregion

        #region CreatedByID
        [PXDBCreatedByID()]
        public virtual Guid? CreatedByID { get; set; }
        public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
        #endregion

        #region CreatedByScreenID
        [PXDBCreatedByScreenID()]
        public virtual string CreatedByScreenID { get; set; }
        public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
        #endregion

        #region CreatedDateTime
        [PXDBCreatedDateTime()]
        [PXUIField(DisplayName = "Created Date Time")]
        public virtual DateTime? CreatedDateTime { get; set; }
        public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
        #endregion

        #region LastModifiedByID
        [PXDBLastModifiedByID()]
        public virtual Guid? LastModifiedByID { get; set; }
        public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
        #endregion

        #region LastModifiedByScreenID
        [PXDBLastModifiedByScreenID()]
        public virtual string LastModifiedByScreenID { get; set; }
        public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
        #endregion

        #region LastModifiedDateTime
        [PXDBLastModifiedDateTime()]
        [PXUIField(DisplayName = "Last Modified Date Time")]
        public virtual DateTime? LastModifiedDateTime { get; set; }
        public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
        #endregion

        #region Noteid
        [PXNote()]
        [PXUIField(DisplayName = "Noteid")]
        public virtual Guid? Noteid { get; set; }
        public abstract class noteid : PX.Data.BQL.BqlGuid.Field<noteid> { }
		#endregion
    }
}

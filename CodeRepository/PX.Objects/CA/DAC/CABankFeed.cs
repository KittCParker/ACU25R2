using PX.Api;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;
using PX.SM;
using System;

namespace PX.Objects.CA
{
	/// <summary>
	/// The class defines the method for loading bank transactions into the system.
	/// </summary>
	[PXCacheName("Bank Feed")]
	[PXPrimaryGraph(typeof(CABankFeedMaint))]
	public class CABankFeed : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<CABankFeed>.By<bankFeedID>
		{
			public static CABankFeed Find(PXGraph graph, string bankFeedID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, bankFeedID, options);
		}

		public static class FK
		{
			public class ExternalUserID : CABankFeedUser.PK.ForeignKeyOf<CABankFeedUser>.By<externalUserID> { }
			public class SshCertificateName: Certificate.PK.ForeignKeyOf<CABankFeed>.By<sshCertificateName> { }
		}
		#endregion

		#region Selected
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public bool? Selected
		{
			get;
			set;
		}
		#endregion

		#region BankFeedID
		public abstract class bankFeedID : PX.Data.BQL.BqlString.Field<bankFeedID> { }
		[PXDBDefault]
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Bank Feed ID")]
		[PXSelector(typeof(Search<CABankFeed.bankFeedID>))]
		public virtual string BankFeedID { get; set; }
		#endregion

		#region OrganizationID
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }

		[PXDBInt]
		[PXDefault(0)]
		public int? OrganizationID { get; set; }
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
		[PXDBString(1, IsFixed = true)]
		[PXDefault(CABankFeedStatus.Disconnected)]
		[CABankFeedStatus.List]
		[PXUIField(DisplayName = "Status")]
		public virtual string Status { get; set; }
		#endregion

		#region RetrievalStatus
		public abstract class retrievalStatus : PX.Data.BQL.BqlString.Field<retrievalStatus> { }
		[PXDBString(1, IsFixed = true)]
		[CABankFeedRetrievalStatus.List]
		[PXUIField(DisplayName = "Retrieval Status")]
		public virtual string RetrievalStatus { get; set; }
		#endregion

		#region RetrievalDate
		public abstract class retrievalDate : PX.Data.BQL.BqlDateTime.Field<retrievalDate> { }
		[PXDBDate(PreserveTime = true)]
		[PXUIField(DisplayName = "Retrieval Date")]
		public DateTime? RetrievalDate { get; set; }
		#endregion

		#region BankFeedType
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		[PXDBString]
		[PXDefault]
		[CABankFeedType.List]
		[PXUIField(DisplayName = "Bank Feed Type")]
		public virtual string Type { get; set; }
		#endregion

		#region AccessToken
		public abstract class accessToken : PX.Data.BQL.BqlString.Field<accessToken> { }
		[PXRSACryptString(IsUnicode = true, IsViewDecrypted = true)]
		[PXUIField(Enabled = false)]
		public virtual string AccessToken { get; set; }
		#endregion

		#region ExternalItemID
		public abstract class externalItemID : PX.Data.BQL.BqlString.Field<externalItemID> { }
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Item ID/Member ID", Enabled = false)]
		public virtual string ExternalItemID { get; set; }
		#endregion

		#region ExternalUserID
		public abstract class externalUserID : PX.Data.BQL.BqlInt.Field<externalUserID> { }
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "User ID", Enabled = false)]
		public virtual string ExternalUserID { get; set; }
		#endregion

		#region Institution
		public abstract class institution : PX.Data.BQL.BqlString.Field<institution> { }

		[PXDBString(150, IsUnicode = true)]
        [PXUIField(DisplayName = "Financial Institution", Enabled = false)]
        public virtual string Institution { get; set; }
		#endregion

		#region InstitutionID
		public abstract class institutionID : PX.Data.BQL.BqlString.Field<institutionID> { }
		[PXDBString(50, IsUnicode = true)]
        [PXUIField(DisplayName = "", Enabled = false)]
        public virtual string InstitutionID { get; set; }
		#endregion

		#region Descr
		public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }
		[PXDBString(60, IsUnicode = true)]
        [PXUIField(DisplayName = "Description")]
        public virtual string Descr { get; set; }
		#endregion

		#region CreateExpenseReceipts
		public abstract class createExpenseReceipt : PX.Data.BQL.BqlString.Field<createExpenseReceipt> { }
		[PXDefault(false)]
        [PXDBDefault]
        [PXDBBool]
        [PXUIField(DisplayName = "Create Expense Receipts")]
        public virtual bool? CreateExpenseReceipt { get; set; }
		#endregion

		#region CreateReceiptForPendingTran
		public abstract class createReceiptForPendingTran : PX.Data.BQL.BqlString.Field<createReceiptForPendingTran> { }
		[PXDefault(false)]
        [PXDBDefault]
        [PXDBBool]
        [PXUIField(DisplayName = "Create Expense Receipts for Pending Transactions")]
        public virtual bool? CreateReceiptForPendingTran { get; set; }
		#endregion

		#region MultipleMapping
		public abstract class multipleMapping : PX.Data.BQL.BqlBool.Field<multipleMapping> { }
		/// <summary>
		/// A Boolean value that indicates whether the bank feed works in the multiple mapping mode.
		/// </summary>
		[PXDefault(false)]
		[PXDBDefault]
		[PXDBBool]
		[PXUIField(DisplayName = "Map Multiple Bank Accounts to One Cash Account")]
		public virtual bool? MultipleMapping { get; set; }
		#endregion

		#region DefaultExpenseItemID
		public abstract class defaultExpenseItemID : PX.Data.BQL.BqlInt.Field<defaultExpenseItemID> { }
		[PXDBInt]
		[PXSelector(typeof(Search<InventoryItem.inventoryID, Where<InventoryItem.itemType, Equal<INItemTypes.expenseItem>,
			And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.inactive>,
			And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.markedForDeletion>>>>>),
			SubstituteKey = typeof(InventoryItem.inventoryCD),
			DescriptionField = typeof(InventoryItem.descr))]
		[PXUIField(DisplayName = "Default Expense Item", Enabled = false)]
		public virtual int? DefaultExpenseItemID { get; set; }
		#endregion

		#region ImportStartDate
		public abstract class importStartDate : PX.Data.BQL.BqlDateTime.Field<importStartDate> { }
		[PXDBDate]
		[PXDefault]
		[PXUIField(DisplayName = "Import Start Date")]
		public virtual DateTime? ImportStartDate { get; set; }
		#endregion

		#region ErrorMessage
		public abstract class errorMessage : PX.Data.BQL.BqlString.Field<errorMessage> { }
		[PXDBString(250, IsUnicode = true)]
		[PXUIField(DisplayName = "Error message")]
		public virtual string ErrorMessage { get; set; }
		#endregion

		#region IsTestFeed
		public abstract class isTestFeed : PX.Data.BQL.BqlBool.Field<isTestFeed> { }

		/// <summary>
		/// Returns <c>true</c> when Bank Feed is using a sandbox
		/// </summary>
		[PXBool]
		public virtual bool? IsTestFeed
		{
			get => this.Type == CABankFeedType.TestPlaid;
			set { }
		}
		#endregion

		#region StatementImportSource
		public abstract class statementImportSource : PX.Data.BQL.BqlString.Field<statementImportSource> { }

		[PXString]
		[PXUIField(DisplayName = "Statement Import Source", Enabled = false, Visible = false)]
		public virtual string StatementImportSource { get; set; }
		#endregion

		#region FileAmountFormat
		public abstract class fileAmountFormat : PX.Data.BQL.BqlString.Field<fileAmountFormat> { }

		/// <summary>
		/// Defines the format of the amount in files.
		/// </summary>
		[PXDBString]
		[PXDefault(CABankFeedFileAmountFormat.SameColumn)]
		[CABankFeedFileAmountFormat.List]
		[PXUIField(DisplayName = "Amount Format")]
		public virtual string FileAmountFormat { get; set; }
		#endregion

		#region DebitLabel
		public abstract class debitLabel : PX.Data.BQL.BqlString.Field<debitLabel> { }

		/// <summary>
		/// Defines the label that indicates that the transaction belongs to the Disbursement type.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Disbursement Property")]
		public virtual string DebitLabel { get; set; }
		#endregion

		#region CreditLabel
		public abstract class creditLabel : PX.Data.BQL.BqlString.Field<creditLabel> { }

		/// <summary>
		/// Defines the label that indicates that the transaction belongs to the Receipt type.
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Receipt Property")]
		public virtual string CreditLabel { get; set; }
		#endregion

		#region FolderPath
		public abstract class folderPath : PX.Data.BQL.BqlString.Field<folderPath> { }

		/// <summary>
		/// Defines the folder path to the shared folder.
		/// </summary>
		[PXDBString(250, IsUnicode = true)]
		[PXUIField(DisplayName = "URL")]
		public virtual string FolderPath { get; set; }
		#endregion

		#region FileFormat
		public abstract class fileFormat : PX.Data.BQL.BqlString.Field<fileFormat> { }

		/// <summary>
		/// Defines the file format that is stored in the shared folder.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(CABankFeedFileFormat.Csv)]
		[PXUIField(DisplayName = "File Format")]
		[CABankFeedFileFormat.List]
		public virtual string FileFormat { get; set; }
		#endregion

		#region FolderLogin
		public abstract class folderLogin : PX.Data.BQL.BqlString.Field<folderLogin> { }

		/// <summary>
		/// Folder login to access the shared folder.
		/// </summary>
		[PXDBString(80, IsUnicode = true)]
		[PXUIField(DisplayName = "Login")]
		public virtual string FolderLogin { get; set; }
		#endregion

		#region FolderPassword
		public abstract class folderPassword : PX.Data.BQL.BqlString.Field<folderPassword> { }

		/// <summary>
		/// Folder password to access the shared folder.
		/// </summary>
		[PXRSACryptString(IsUnicode = true)]
		[PXUIField(DisplayName = "Password")]
		public virtual string FolderPassword { get; set; }
		#endregion

		#region SshCertificateName
		public abstract class sshCertificateName : PX.Data.BQL.BqlString.Field<sshCertificateName> { }

		/// <summary>
		/// Name of the certificate that is used to connect to the SFTP server.
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "SSH Private Key")]
		[PXSelector(typeof(Certificate.name))]
		public virtual String SshCertificateName { get; set; }
		#endregion

		#region ProviderID
		public abstract class providerID : PX.Data.BQL.BqlGuid.Field<providerID> { }

		/// <summary>
		/// Defines the provider that is used to read lines in files.
		/// </summary>
		[PXDBGuid]
		[PXForeignReference(typeof(Field<providerID>.IsRelatedTo<SYProvider.providerID>))]
		[PXSelector(typeof(Search<SYProvider.providerID>), SubstituteKey = typeof(SYProvider.name))]
		[PXUIField(DisplayName = "Data Provider", Enabled = false)]
		public virtual Guid? ProviderID { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
        public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
        public virtual string CreatedByScreenID { get; set; }
		#endregion

		#region AccountQty
		public abstract class accountQty : PX.Data.BQL.BqlInt.Field<accountQty> { }
		[PXInt]
		[PXDBScalar(typeof(Search4<CABankFeedDetail.lineNbr,
			Where<CABankFeedDetail.bankFeedID, Equal<CABankFeed.bankFeedID>>,
			Aggregate<Count<CABankFeedDetail.lineNbr>>>))]
		[PXUIField(DisplayName = "Accounts")]
		public virtual int? AccountQty { get; set; }
		#endregion

		#region UnmatchedAccountQty
		public abstract class unmatchedAccountQty : PX.Data.BQL.BqlInt.Field<unmatchedAccountQty> { }
		[PXInt]
		[PXDBScalar(typeof(Search4<CABankFeedDetail.lineNbr,
			Where<CABankFeedDetail.bankFeedID, Equal<CABankFeed.bankFeedID>, And<CABankFeedDetail.cashAccountID,IsNull>>,
			Aggregate<Count<CABankFeedDetail.lineNbr>>>))]
		[PXUIField(DisplayName = "Unmatched Accounts")]
		public virtual int? UnmatchedAccountQty { get; set; }
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
        [PXUIField(DisplayName = "Created Date Time")]
        public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
        public virtual Guid? LastModifiedByID { get; set; }
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
        public virtual string LastModifiedByScreenID { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
        [PXUIField(DisplayName = "Last Modified Date Time")]
        public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion

		#region Noteid
		public abstract class noteid : PX.Data.BQL.BqlGuid.Field<noteid> { }
		[PXNote]
        [PXUIField(DisplayName = "Noteid")]
        public virtual Guid? Noteid { get; set; }
		#endregion

		#region Tstamp
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[] Tstamp { get; set; }
		#endregion
	}
}

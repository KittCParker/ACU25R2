#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AP.PaymentProcessor.Descriptor;
using PX.Objects.Common;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor payment history
	/// </summary>
	[PXCacheName("External Payment Processor Transaction History")]
	public class APPaymentProcessorPaymentTran : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorPaymentTran>.By<tranNbr>
		{
			public static APPaymentProcessorPaymentTran Find(PXGraph graph, Int32? tranNbr,PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, tranNbr, options);
		}
		public static class FK
		{
			public class APPaymentProcessorPaymentTranKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorPaymentTran>.By<externalPaymentProcessorID> { }

			public class Invoice : AP.APRegister.PK.ForeignKeyOf<APPaymentProcessorPaymentTran>.By<docType, refNbr> { }
		}

		#endregion

		#region TranNbr
		/// <summary>
		/// Transaction Number
		/// </summary>
		[PXDBIdentity(IsKey = true)]
		[PXUIField(DisplayName = "Tran. Nbr.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual Int32? TranNbr { get; set; }
		public abstract class tranNbr : PX.Data.BQL.BqlInt.Field<tranNbr> { }
		#endregion

		#region ExternalPaymentProcessorID
		/// <summary>
		/// External payment processor ID
		/// </summary>
		[PXDBString(10, IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "Processor ID", Visible = false, Enabled = false)]
		public virtual string? ExternalPaymentProcessorID { get; set; }
		public abstract class externalPaymentProcessorID : PX.Data.BQL.BqlString.Field<externalPaymentProcessorID> { }
		#endregion

		#region DocType
		/// <summary>
		/// Document type
		/// </summary>
		[PXDBString(3, IsUnicode = true, IsFixed = true)]
		[PXUIField(DisplayName = "Doc Type", Enabled = false)]
		public virtual string? DocType { get; set; }
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		#endregion

		#region RefNbr
		/// <summary>
		/// Document reference number
		/// </summary>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Ref Nbr", Enabled = false)]
		public virtual string? RefNbr { get; set; }
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		#endregion

		#region ExternalPaymentID
		/// <summary>
		/// External payment id
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Payment ID", Enabled = false)]
		public virtual string? ExternalPaymentID { get; set; }
		public abstract class externalPaymentID : PX.Data.BQL.BqlString.Field<externalPaymentID> { }
		#endregion

		#region Status
		/// <summary>
		/// External payment status
		/// </summary>
		[PXDBString(50)]
		[PX.PaymentProcessor.Data.PaymentStatus.List()]
		[PXUIField(DisplayName = "Processing Status", Enabled = false)]
		public virtual string? Status { get; set; }
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
		#endregion

		#region State
		public abstract class transactionState : PX.Data.BQL.BqlString.Field<transactionState> { }

		/// <summary>
		/// State
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(PaymentTransactionState.Open)]
		[PaymentTransactionState.List()]
		[PXUIField(DisplayName = "Transaction State", Enabled = false)]
		public virtual string? TransactionState { get; set; }

		#endregion

		#region ExternalUserID
		/// <summary>
		/// External user id
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "User ID", Visible = false, Enabled = false)]
		public virtual string? ExternalUserID { get; set; }
		public abstract class externalUserID : PX.Data.BQL.BqlString.Field<externalUserID> { }
		#endregion

		#region ProcessDate
		/// <summary>
		/// Process date
		/// </summary>
		[PXDBDate()]
		[PXUIField(DisplayName = "Process Date", Enabled = false)]
		public virtual DateTime? ProcessDate { get; set; }
		public abstract class processDate : PX.Data.BQL.BqlDateTime.Field<processDate> { }
		#endregion

		#region FundingAcctID
		/// <summary>
		/// Funding account id
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Funding Account", Visible = false, Enabled = false)]
		public virtual string? FundingAcctID { get; set; }
		public abstract class fundingAcctID : PX.Data.BQL.BqlString.Field<fundingAcctID> { }
		#endregion

		#region DisbursementAcctNbr
		/// <summary>
		/// Funding account amount
		/// </summary>
		[PXDBString(20)]
		[PXUIField(DisplayName = "Disbursement Account Nbr.", Enabled = false)]
		public virtual string? DisbursementAcctNbr { get; set; }
		public abstract class disbursementAcctNbr : PX.Data.BQL.BqlString.Field<disbursementAcctNbr> { }
		#endregion

		#region FundingCuryID
		/// <summary>
		/// Funding account currency id
		/// </summary>
		[PXDBString(3)]
		[PXUIField(DisplayName = "Funding Currency", Visible = false, Enabled = false)]
		public virtual string? FundingCuryID { get; set; }
		public abstract class fundingCuryID : PX.Data.BQL.BqlString.Field<fundingCuryID> { }
		#endregion

		#region DisbursementType
		/// <summary>
		/// Disbursement type
		/// </summary>
		[PXDBString(25)]
		[PXUIField(DisplayName = "Disbursement Method", Enabled = false)]
		public virtual string? DisbursementType { get; set; }
		public abstract class disbursementType : PX.Data.BQL.BqlString.Field<disbursementType> { }
		#endregion

		#region DisbursementAmount
		/// <summary>
		/// Disbursement amount
		/// </summary>
		[PXDBDecimal()]
		[PXUIField(DisplayName = "Disbursement Amount", Enabled = false)]
		public virtual Decimal? DisbursementAmount { get; set; }
		public abstract class disbursementAmount : PX.Data.BQL.BqlDecimal.Field<disbursementAmount> { }
		#endregion

		#region DisbursementCuryID
		/// <summary>
		/// Disbursement currency id
		/// </summary>
		[PXDBString(3)]
		[PXUIField(DisplayName = "Disbursement Currency", Visible = false, Enabled = false)]
		public virtual string? DisbursementCuryID { get; set; }
		public abstract class disbursementCuryID : PX.Data.BQL.BqlString.Field<disbursementCuryID> { }
		#endregion

		#region DisbursementArriveDate
		/// <summary>
		/// Disbursement arrive date
		/// </summary>
		[PXDBDate()]
		[PXUIField(DisplayName = "Arrives by Date", Enabled = false)]
		public virtual DateTime? DisbursementArriveDate { get; set; }
		public abstract class disbursementArriveDate : PX.Data.BQL.BqlDateTime.Field<disbursementArriveDate> { }
		#endregion

		#region ExternalVendorID
		/// <summary>
		/// External vendor id
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Vendor ID", Visible = false, Enabled = false)]
		public virtual string? ExternalVendorID { get; set; }
		public abstract class externalVendorID : PX.Data.BQL.BqlString.Field<externalVendorID> { }
		#endregion

		#region BillingType
		/// <summary>
		/// Billing type
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Billing Type", Visible = false, Enabled = false)]
		public virtual string? BillingType { get; set; }
		public abstract class billingType : PX.Data.BQL.BqlString.Field<billingType> { }
		#endregion

		#region TransactionNumber
		/// <summary>
		/// Transaction number
		/// </summary>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Transaction Number", Visible = false, Enabled = false)]
		public virtual string? TransactionNumber { get; set; }
		public abstract class transactionNumber : PX.Data.BQL.BqlString.Field<transactionNumber> { }
		#endregion

		#region ExternalUpdatedDateTime
		/// <summary>
		/// External updated date time
		/// </summary>
		[PXDBDate(PreserveTime = true, UseSmallDateTime = false, UseTimeZone = false, DisplayMask = "g", InputMask = "g")]
		[PXUIField(DisplayName = "Updated At", Enabled = false)]
		public virtual DateTime? ExternalUpdatedDateTime { get; set; }
		public abstract class externalUpdatedDateTime : PX.Data.BQL.BqlDateTime.Field<externalUpdatedDateTime> { }
		#endregion

		#region ExternalComment
		public abstract class externalComment : PX.Data.BQL.BqlString.Field<externalComment> { }

		/// <summary>
		/// External comment
		/// </summary>
		[PXDBString(Constants.TranDescLength512, IsUnicode = true)]
		[PXUIField(DisplayName = "Response Comment", Enabled = false)]
		public virtual string? ExternalComment { get; set; }
		#endregion

		#region CreatedByID
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID()]
		public virtual string? CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region Tstamp
		[PXDBTimestamp()]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[]? Tstamp { get; set; }
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		#endregion
	}
}

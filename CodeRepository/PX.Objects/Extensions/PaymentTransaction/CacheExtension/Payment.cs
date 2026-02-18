using PX.Objects.AR.CCPaymentProcessing.Common;
using PX.Data;
namespace PX.Objects.Extensions.PaymentTransaction
{
	public class Payment : PXMappedCacheExtension, ICCPayment
	{
		public abstract class pMInstanceID : PX.Data.BQL.BqlInt.Field<pMInstanceID> { }
		public int? PMInstanceID { get; set; }
		public string PaymentMethodID { get; set; }
		public abstract class processingCenterID : PX.Data.BQL.BqlString.Field<processingCenterID> { }
		public string ProcessingCenterID { get; set; }
		public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID> { }
		public int? CashAccountID { get; set; }
		public abstract class curyDocBal : PX.Data.BQL.BqlDecimal.Field<curyDocBal> { }
		public decimal? CuryDocBal { get; set; }
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		public string CuryID { get; set; }
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		public string DocType { get; set; }
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		public string RefNbr { get; set; }
		public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }
		public string OrigDocType { get; set; }
		public abstract class origRefNbr : PX.Data.BQL.BqlString.Field<origRefNbr> { }
		public string OrigRefNbr { get; set; }
		public abstract class refTranExtNbr : PX.Data.BQL.BqlString.Field<refTranExtNbr> { }
		public string RefTranExtNbr { get; set; }
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }
		public bool? Released { get; set; }
		public abstract class saveCard : PX.Data.BQL.BqlBool.Field<saveCard> { }
		public bool? SaveCard { get; set; }
		public abstract class cCTransactionRefund : PX.Data.BQL.BqlBool.Field<cCTransactionRefund> { }
		public bool? CCTransactionRefund { get; set; }
		public abstract class cCPaymentStateDescr : PX.Data.BQL.BqlString.Field<cCPaymentStateDescr> { }
		public string CCPaymentStateDescr { get; set; }
		public abstract class cCActualExternalTransactionID : PX.Data.BQL.BqlInt.Field<cCActualExternalTransactionID> { }
		public int? CCActualExternalTransactionID { get; set; }
		public abstract class subtotalAmount : PX.Data.BQL.BqlDecimal.Field<subtotalAmount> { }
		/// <summary>Amount before tax.</summary>
		public decimal? SubtotalAmount { get; set; }
		public abstract class tax : PX.Data.BQL.BqlDecimal.Field<tax> { }
		/// <summary>Total tax amount.</summary>
		public decimal? Tax { get; set; }
		public abstract class l3Data : IBqlField { }
		/// <summary>
		/// Level 3 Data for processing.
		/// </summary>
		public TranProcessingL3DataInput L3Data { get; set; }
		public abstract class terminalID : PX.Data.BQL.BqlString.Field<terminalID> { }
		/// <summary>Terminal ID</summary>
		public string TerminalID { get; set; }

		/// <summary>If true, indicates that the transaction is in card-present mode.</summary>
		public bool? CardPresent { get; set; }

		/// <summary>
		/// New amount of payment for increase operation (in a currency of payment)
		/// </summary>
		public decimal? CuryDocBalIncrease { get; set; }

		/// <summary>
		/// New amount applied to document with OrigDocType and OrigRefNbr if increase amount operation is successful
		/// </summary>
		public decimal? OrigDocAppliedAmount { get; set; }

		/// <summary>
		/// Type of doc raised CC payment transaction
		/// </summary>
		public string TransactionOrigDocType { get; set; }

		/// <summary>
		/// Reference number of doc raised CC payment transaction
		/// </summary>
		public string TransactionOrigDocRefNbr { get; set; }

		/// <summary>
		/// Is rejection (for recording eft rejection from settlement)
		/// </summary>
		public bool? IsRejection { get; set; }

		/// <summary>
		/// Previous external transaction id (for AuthorizeBasedOnPrevious operation)
		/// </summary>
		public string PreviousExternalTransactionID { get; set; }
	}
}

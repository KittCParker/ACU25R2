using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using System;
using static PX.Objects.AR.ARDocumentEnq;

namespace PX.Objects.Portals.SP.DAC
{
	public sealed class BusinessDatePlus7 : PX.Data.BQL.BqlDateTime.Constant<MaxDate>
	{
		/// <exclude/>
		public BusinessDatePlus7() : base(PX.Common.PXContext.GetBusinessDate()?.AddDays(7) ??
			new DateTime(PXTimeZoneInfo.Now.Year, PXTimeZoneInfo.Now.Month, PXTimeZoneInfo.Now.Day)) { }
	}

	/// <summary>
	/// Cache extension for ARDocumentResult
	/// </summary>
	[PXHidden]
	public sealed class SPInvoiceExt : PXCacheExtension<ARDocumentResult>, IPXSelectable
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region Selected
		public abstract class selected : BqlBool.Field<selected> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXParent(typeof(Select<SPDocumentsFilter>), UseCurrent = true)]
		[PXUnboundFormula(typeof(Switch<Case<Where<selected, Equal<True>>, ARDocumentResult.curyDocBal>, decimal0>), typeof(SumCalc<SPDocumentsFilter.selectedTotal>))]
		[PXUnboundFormula(typeof(Switch<Case<Where<selected, Equal<True>>, decimal1>, decimal0>), typeof(SumCalc<SPDocumentsFilter.documentsSelected>))]
		[PXUIField(DisplayName = "Selected")]
		public bool? Selected
		{
			get;
			set;
		}

		#endregion

		#region HasUnreleasedPayment
		/// <summary>
		/// Marks invoice having unreleased payment.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "", Enabled = false)]
		public bool? HasUnreleasedPayment { get; set; }

		/// <inheritdoc cref="HasUnreleasedPayment"/>
		public abstract class hasUnreleasedPayment : BqlString.Field<hasUnreleasedPayment> { }

		#endregion

		#region DiscDate
		public abstract class discDate : PX.Data.BQL.BqlString.Field<discDate> { }

		/// <inheritdoc cref="RefARInvoiceExt.DiscDate"/>
		[PXDBDate(BqlField = typeof(RefARInvoiceExt.discDate))]
		[PXUIField(DisplayName = "Discount Date", Enabled = false)]
		public DateTime? DiscDate
		{
			get;
			set;
		}

		#endregion

		#region OrigDiscAmt
		public abstract class origDiscAmt : PX.Data.BQL.BqlDecimal.Field<origDiscAmt> { }

		/// <inheritdoc cref="AR.ARRegister.OrigDiscAmt"/>
		[PXDBBaseCury(BqlField = typeof(ARInvoice.origDiscAmt))]
		[PXUIField(DisplayName = "Discount Amount", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public decimal? OrigDiscAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryInvoiceBal
		public abstract class curyInvoiceBal : PX.Data.BQL.BqlDecimal.Field<curyInvoiceBal> { }
		/// <summary>
		/// Sum of opened invoice
		/// </summary>
		[PXCury(typeof(ARDocumentResult.curyID))]
		[PXUIField(DisplayName = "Outstanding Total", IsReadOnly = true)]
		[PXDBCalced(typeof(
			IIf<ARDocumentResult.docType.IsEqual<ARDocType.invoice>,
				ARDocumentResult.curyDocBal, decimal0>), 
			typeof(decimal))]
		public decimal? CuryInvoiceBal
		{
			get;
			set;
		}
		#endregion
		#region CuryPaymentBal
		public abstract class curyPaymentBal : PX.Data.BQL.BqlDecimal.Field<curyPaymentBal> { }
		/// <summary>
		/// Sum of opened Payment
		/// </summary>
		[PXCury(typeof(ARDocumentResult.curyID))]
		[PXUIField(DisplayName = "", IsReadOnly = true)]
		[PXDBCalced(typeof(
				IIf<ARDocumentResult.docType.IsIn<ARDocType.payment, ARDocType.prepayment>,
					ARDocumentResult.curyDocBal.Multiply<shortMinus1>, decimal0>), 
			typeof(decimal))]
		public decimal? CuryPaymentBal
		{
			get;
			set;
		}
		#endregion
        
		#region CuryInvoiceOverdueBal
		public abstract class curyInvoiceOverdueBal : PX.Data.BQL.BqlDecimal.Field<curyInvoiceOverdueBal> { }
		/// <summary>
		/// Sum of opened OverdueInvoice
		/// </summary>
		[PXCurrency(typeof(ARDocumentResult.curyInfoID), typeof(curyInvoiceOverdueBal))]
		[PXUIField(DisplayName = "Overdue Total", IsReadOnly = true)]
		[PXDBCalced(typeof(
				IIf<ARDocumentResult.docType.IsEqual<ARDocType.invoice>
					.And<ARDocumentResult.dueDate.IsLess<AccessInfo.businessDate.FromCurrent.Value>>,
					ARDocumentResult.curyDocBal, decimal0>), 
			typeof(decimal))]
		public decimal? CuryInvoiceOverdueBal
		{
			get;
			set;
		}


		#endregion
		#region CuryInvoiceDue7Days
		public abstract class curyInvoiceDue7Days : PX.Data.BQL.BqlDecimal.Field<curyInvoiceDue7Days> { }
		/// <summary>
		/// Sum of opened OverdueInvoice
		/// </summary>
		[PXCurrency(typeof(ARDocumentResult.curyInfoID), typeof(curyInvoiceDue7Days))]
		[PXUIField(DisplayName = "Overdue Total", IsReadOnly = true)]
		[PXDBCalced(typeof(
				IIf<ARDocumentResult.docType.IsEqual<ARDocType.invoice>
					.And<ARDocumentResult.dueDate.IsLess<BusinessDatePlus7>>,
					ARDocumentResult.curyDocBal, decimal0>),
			typeof(decimal))]
		public decimal? CuryInvoiceDue7Days
		{
			get;
			set;
		}
		#endregion

		#region TotalOfPayments
		public abstract class totalOfPayments : PX.Data.BQL.BqlDecimal.Field<totalOfPayments> { }

		/// <summary>
		/// Sum of payment amounts already paid for the invoice
		/// </summary>
		[PXCury(typeof(ARDocumentResult.curyID))]
		[CuryText(typeof(ARDocumentResult.curyID))]
		[PXUIField(DisplayName = "Amount Paid", IsReadOnly = true)]
		[PXDBCalced(typeof(Sub<ARDocumentResult.curyOrigDocAmt, ARDocumentResult.curyDocBal>), typeof(Decimal?))]
		public Decimal? TotalOfPayments
		{
			get;
			set;
		}
		#endregion
		#region CuryAmountToPay
		public abstract class curyAmountToPay : PX.Data.BQL.BqlDecimal.Field<curyAmountToPay> { }

		/// <summary>
		/// Sum of payment amounts already paid for the invoice
		/// </summary>
		[PXCury(typeof(ARDocumentResult.curyID))]
		[PXUIField(DisplayName = "Amount To Pay", IsReadOnly = true)]
		public Decimal? CuryAmountToPay
		{
			get;
			set;
		}
		#endregion
	}

	/// <summary>
	/// Cache extension for ARInvoice
	/// </summary>
	[PXHidden]
	public sealed class RefARInvoiceExt : PXCacheExtension<Ref.ARInvoice>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		public abstract class discDate : PX.Data.BQL.BqlString.Field<discDate> { }

		/// <summary>
		/// Cash Discount Date
		/// </summary>
		[PXDBDate(BqlField = typeof(ARInvoice.discDate))]
		[PXUIField(DisplayName = "Discount Date")]
		public DateTime? DiscDate
		{
			get;
			set;
		}
	}
}

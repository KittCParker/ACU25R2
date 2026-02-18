using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.Common.Attributes;
using PX.Objects.CS;
using System;

namespace PX.Objects.SO.DAC.Unbound
{
	[PXBreakInheritance]
	[PXCacheName(Messages.SOPaymentProcessResult)]
	[PXVirtual]
	public class SOPaymentProcessResult : ARPayment
	{
		#region CuryIncreasedAuthorizedAmount
		public abstract class curyIncreasedAuthorizedAmount : PX.Data.BQL.BqlString.Field<curyIncreasedAuthorizedAmount> { }

		/// <summary>
		/// Cury increased authorized amount (in a currency of payment)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(increasedAuthorizedAmount))]
		[PXUIField(DisplayName = "Increased Authorized Amount")]
		public decimal? CuryIncreasedAuthorizedAmount
		{
			get;
			set;
		}
		#endregion
		#region IncreasedAuthorizedAmount
		public abstract class increasedAuthorizedAmount : PX.Data.BQL.BqlDecimal.Field<increasedAuthorizedAmount> { }

		/// <summary>
		/// Increased authorized amount (in a base currency)
		/// </summary>
		[PXBaseCury]
		public decimal? IncreasedAuthorizedAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryIncreasedAppliedAmount
		public abstract class curyIncreasedAppliedAmount : PX.Data.BQL.BqlString.Field<curyIncreasedAppliedAmount> { }

		/// <summary>
		/// Increased applied amount (in a currency of payment)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(increasedAppliedAmount))]
		[PXUIField(DisplayName = "Increased Applied Amount")]
		public decimal? CuryIncreasedAppliedAmount
		{
			get;
			set;
		}
		#endregion
		#region IncreasedAppliedAmount
		public abstract class increasedAppliedAmount : PX.Data.BQL.BqlDecimal.Field<increasedAppliedAmount> { }

		/// <summary>
		/// Increased applied amount (in a base currency)
		/// </summary>
		[PXBaseCury]
		public decimal? IncreasedAppliedAmount
		{
			get;
			set;
		}
		#endregion
		#region FundHoldExpDate
		public abstract class fundHoldExpDate : PX.Data.BQL.BqlDateTime.Field<fundHoldExpDate> { }
		[PXDateAndTime]
		[PXUIField(DisplayName = "Funds Hold Expiration Date", Enabled = false)]
		public virtual DateTime? FundHoldExpDate
		{
			get;
			set;
		}
		#endregion
		#region ProcessingStatus
		public abstract class relatedTranProcessingStatus : PX.Data.BQL.BqlString.Field<relatedTranProcessingStatus> { }
		[PXString]
		[ExtTransactionProcStatusCode.List]
		[PXUIField(DisplayName = "Proc. Status", Enabled = false)]
		public virtual string RelatedTranProcessingStatus
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocument
		public abstract class relatedDocument : PX.Data.BQL.BqlString.Field<relatedDocument>
		{
			public class ListAttribute : PXStringListAttribute
			{
				public const string SalesOrder = nameof(SalesOrder);
				public const string Invoice = nameof(Invoice);

				public ListAttribute() : base(new string[] { SalesOrder, Invoice }, new string[] { Messages.SOName, Messages.INName }) { }
			}

		}
		[PXString]
		[relatedDocument.List]
		[PXUIField(DisplayName = "Document Type")]
		public string RelatedDocument
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentType
		public abstract class relatedDocumentType : PX.Data.BQL.BqlString.Field<relatedDocumentType> { }
		[PXString]
		[PXUIField(DisplayName = "Document Type")]
		public string RelatedDocumentType
		{
			get;
			set;
		}
		#endregion

		#region RelatedDocumentNumber
		public abstract class relatedDocumentNumber : PX.Data.BQL.BqlString.Field<relatedDocumentNumber> { }
		[PXString]
		[PXUIField(DisplayName = "Document Number")]
		public string RelatedDocumentNumber
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentStatus
		public abstract class relatedDocumentStatus : PX.Data.BQL.BqlString.Field<relatedDocumentNumber> { }
		[PXString]
		[MultiDocumentStatusList(typeof(SOOrder.status), typeof(SOInvoice.status))]
		[PXUIField(DisplayName = "Document Status")]
		public string RelatedDocumentStatus
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentCuryInfoID
		public abstract class relatedDocumentCuryInfoID : PX.Data.BQL.BqlLong.Field<relatedDocumentCuryInfoID> { }
		[PXLong()]
		[CurrencyInfo()]
		public virtual Int64? RelatedDocumentCuryInfoID
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentCuryID
		public abstract class relatedDocumentCuryID : PX.Data.BQL.BqlString.Field<relatedDocumentCuryID> { }

		/// <summary>
		/// Related document currency id
		/// </summary>
		[PXString(5, IsUnicode = true)]
		public virtual string RelatedDocumentCuryID
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentAppliedAmount
		public abstract class relatedDocumentAppliedAmount : PX.Data.BQL.BqlDecimal.Field<relatedDocumentAppliedAmount> { }

		/// <summary>
		/// Related document applied amount
		/// </summary>
		[PXBaseCury]
		public decimal? RelatedDocumentAppliedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRelatedDocumentAppliedAmount
		public abstract class curyRelatedDocumentAppliedAmount : PX.Data.BQL.BqlDecimal.Field<curyRelatedDocumentAppliedAmount> { }

		/// <summary>
		/// Related document applied amount (in a currency)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(relatedDocumentAppliedAmount))]
		[PXUIField(DisplayName = "Applied Amount")]
		public decimal? CuryRelatedDocumentAppliedAmount
		{
			get;
			set;
		}
		#endregion

		#region RelatedDocumentUnpaidAmount
		public abstract class relatedDocumentUnpaidAmount : PX.Data.BQL.BqlDecimal.Field<relatedDocumentUnpaidAmount> { }

		/// <summary>
		/// Related document unpaid amount
		/// </summary>
		[PXBaseCury]
		public decimal? RelatedDocumentUnpaidAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryRelatedDocumentUnpaidAmount
		public abstract class curyRelatedDocumentUnpaidAmount : PX.Data.BQL.BqlDecimal.Field<curyRelatedDocumentUnpaidAmount> { }

		/// <summary>
		/// Related document unpaid amount (in a currency of payment)
		/// </summary>
		[PXCurrency(typeof(curyInfoID), typeof(relatedDocumentUnpaidAmount))]
		public decimal? CuryRelatedDocumentUnpaidAmount
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentCreditTerms
		public abstract class relatedDocumentCreditTerms : PX.Data.BQL.BqlString.Field<relatedDocumentCreditTerms> { }
		[PXString]
		[PXSelector(typeof(Search<Terms.termsID, Where<Terms.visibleTo, Equal<TermsVisibleTo.all>, Or<Terms.visibleTo, Equal<TermsVisibleTo.customer>>>>), DescriptionField = typeof(Terms.descr), Filterable = true)]
		[PXUIField(DisplayName = "Credit Terms")]
		public string RelatedDocumentCreditTerms
		{
			get;
			set;
		}
		#endregion
		#region ErrorDescription
		public abstract class errorDescription : PX.Data.BQL.BqlString.Field<errorDescription> { }
		[PXString]
		[PXSelector(typeof(Search<Terms.termsID, Where<Terms.visibleTo, Equal<TermsVisibleTo.all>, Or<Terms.visibleTo, Equal<TermsVisibleTo.customer>>>>), DescriptionField = typeof(Terms.descr), Filterable = true)]
		[PXUIField(DisplayName = "Error Description")]
		public string ErrorDescription
		{
			get;
			set;
		}
		#endregion
		#region RelatedDocumentPaymentCntr
		public abstract class relatedDocumentPaymentCntr : PX.Data.BQL.BqlString.Field<relatedDocumentPaymentCntr> { }

		/// <summary>
		/// Related document payment counter
		/// </summary>
		[PXInt]
		public int? RelatedDocumentPaymentCntr
		{
			get;
			set;
		}
		#endregion
	}
}

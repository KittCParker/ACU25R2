using PX.Data;
using PX.Objects.CS;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;


namespace PX.Objects.AP
{
	public class APPaymentEntryVATRecognitionOnPrepayments : PXGraphExtension<APPaymentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>();
		}

		public override void Initialize()
		{
			base.Initialize();
			Base.Document.WhereAnd<Where<
				APPayment.docType.IsNotEqual<APDocType.prepaymentInvoice>.Or<APPayment.released.IsEqual<True>>>>();
			Base.APPost.WhereAnd<Where<APTranPostBal.accountID, Equal<Current<APPayment.aPAccountID>>,
							Or<Where2<Not<APTranPostBal.docType, Equal<APDocType.prepaymentInvoice>, And<APTranPostBal.sourceDocType, Equal<APDocType.debitAdj>>>,
									And<Not<APTranPostBal.docType, Equal<APDocType.debitAdj>, And<APTranPostBal.sourceDocType, Equal<APDocType.prepaymentInvoice>>>>>>>>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(APPaymentType.RefNbrAttribute))]
		[APPaymentType.RefNbr(typeof(Search2<Standalone.APRegisterAlias.refNbr,
			InnerJoinSingleTable<APPayment, On<APPayment.docType, Equal<Standalone.APRegisterAlias.docType>,
				And<APPayment.refNbr, Equal<Standalone.APRegisterAlias.refNbr>>>,
			InnerJoinSingleTable<Vendor, On<Standalone.APRegisterAlias.vendorID, Equal<Vendor.bAccountID>>,
			LeftJoinSingleTable<APInvoice, On<APInvoice.docType, Equal<Standalone.APRegisterAlias.docType>,
				And<APInvoice.refNbr, Equal<Standalone.APRegisterAlias.refNbr>>>>>>,
			Where<Standalone.APRegisterAlias.docType, Equal<Current<APPayment.docType>>,
				And2<Where<Standalone.APRegisterAlias.docType, NotEqual<APDocType.prepaymentInvoice>,
					Or<Standalone.APRegisterAlias.released, Equal<True>>>,
				And<Match<Vendor, Current<AccessInfo.userName>>>>>,
			OrderBy<Desc<Standalone.APRegisterAlias.refNbr>>>), Filterable = true, IsPrimaryViewCompatible = true)]
		protected virtual void APPayment_RefNbr_CacheAttached(PXCache sender) { }

		protected virtual void _(Events.RowInserting<APPayment> e)
		{
			APPayment doc = e.Row as APPayment;
			if (doc?.DocType == APDocType.PrepaymentInvoice)
			{
				// This SetValue is required to allow to show the payment entry screen when
				// document Type = "Prepmt. Invoice" but no Reference Number is selected. Without this the dummy APPayment
				// object corresponding to such screen state does not match the Document selection criteria.
				e.Cache.SetValue<APPayment.released>(e.Row, true);
			}
		}

		/// Overrides <seealso cref="APPaymentEntry.CheckDocumentBeforeReversing(PXGraph, APAdjust)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void CheckDocumentBeforeReversing(PXGraph graph, APAdjust application)
		{
			if (application == null)
				return;

			if (application.AdjdDocType == APDocType.PrepaymentInvoice && application.AdjgDocType == APDocType.DebitAdj)
			{
				throw new PXException(Messages.CannotReverseDebitAdjApplicationToPrepaymentInvoice);
			}

			if (application.AdjdDocType == APDocType.PrepaymentInvoice
				&& (application.AdjgDocType == APDocType.Check || application.AdjgDocType == APDocType.Prepayment))
			{
				APAdjust prepaymentInvoiceApplication = SelectFrom<APAdjust>
					.Where<APAdjust.adjgDocType.IsEqual<APDocType.prepaymentInvoice>
						.And<APAdjust.adjgRefNbr.IsEqual<@P.AsString>>
						.And<APAdjust.voided.IsNotEqual<True>>>
					.View.Select(graph, application.AdjdRefNbr);

				if (prepaymentInvoiceApplication != null)
				{
					throw new PXException(Messages.ApplicationToPrepaymentInvoiceCannotBeReversed,
						APDocType.GetDisplayName(prepaymentInvoiceApplication.AdjdDocType),
						prepaymentInvoiceApplication.AdjdRefNbr);
				}
			}
		}
	}
}

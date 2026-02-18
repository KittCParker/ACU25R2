using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.AP
{
	public class APPayBillsVisibilityRestriction : PXGraphExtension<APPayBills>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[APInvoiceType.AdjdRefNbr(typeof(Search2<
				APInvoice.refNbr,
				InnerJoin<BAccount,
					On<BAccount.bAccountID, Equal<APInvoice.vendorID>,
						And<Where<
							BAccount.vStatus, Equal<VendorStatus.active>,
							Or<BAccount.vStatus, Equal<VendorStatus.oneTime>>>>>,
					LeftJoin<APAdjust,
						On<APAdjust.adjdDocType, Equal<APInvoice.docType>,
							And<APAdjust.adjdRefNbr, Equal<APInvoice.refNbr>,
								And<APAdjust.released, Equal<False>,
									And<APAdjust.voided, Equal<False>,
									And<Where<
										APAdjust.adjgDocType, NotEqual<Current<APPayment.docType>>,
										Or<APAdjust.adjgRefNbr, NotEqual<Current<APPayment.refNbr>>>>>>>>>,
						LeftJoin<APPayment,
							On<APPayment.docType, Equal<APInvoice.docType>,
								And<APPayment.refNbr, Equal<APInvoice.refNbr>,
									And<APPayment.docType, Equal<APDocType.prepayment>>>>>>>,
				Where<
					APInvoice.docType, Equal<Optional<APAdjust.adjdDocType>>,
					And<BAccount.vOrgBAccountID, RestrictByBranch<Current<PayBillsFilter.branchID>>,
					And2<Where<
						APInvoice.docType, NotEqual<APDocType.prepaymentInvoice>,
						Or<APInvoice.pendingPayment, Equal<True>>>,
					And2<Where<
							APInvoice.released, Equal<True>,
							Or<APInvoice.prebooked, Equal<True>>>,
						And<APInvoice.hold, Equal<False>,
						And<APInvoice.openDoc, Equal<True>,
							And<APAdjust.adjgRefNbr, IsNull,
								And<APPayment.refNbr, IsNull,
									And<APInvoice.pendingPPD, NotEqual<True>>>>>>>>>>>),
			Filterable = true)]
		protected virtual void APAdjust_AdjdRefNbr_CacheAttached(PXCache sender)
		{
		}

		public delegate BqlCommand ComposeBQLCommandForAPDocumentListSelectDelegate();

		/// Overrides <seealso cref="APPayBills.ComposeBQLCommandForAPDocumentListSelect"/>
		[PXOverride]
		public BqlCommand ComposeBQLCommandForAPDocumentListSelect(
			ComposeBQLCommandForAPDocumentListSelectDelegate base_ComposeBQLCommandForAPDocumentListSelect) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var cmd = base_ComposeBQLCommandForAPDocumentListSelect();
			cmd.WhereAnd<Where<Vendor.vOrgBAccountID, RestrictByBranch<Current<PayBillsFilter.branchID>>>>();
			return cmd;
		}
	}
}

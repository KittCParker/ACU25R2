using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.SP;
using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;

namespace PX.Objects.Portals
{
#nullable disable
	public class SPInvoiceDetailsMaint : PXGraph<SPInvoiceDetailsMaint>
	{
		public PXSelect<ARInvoice> CurrentDocument;

		public PXSelect<ARInvoice,
			Where<ARInvoice.docType, Equal<Current<ARInvoice.docType>>,
				And<ARInvoice.refNbr, Equal<Current<ARInvoice.refNbr>>>>> Document;
		
	}

	public class SPInvoiceDetailsMaintExt : SPBaseExt<SPInvoiceDetailsMaint, ARInvoice>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		public override void Initialize()
		{
			base.Initialize();

			foreach (string action in Base.Actions.Keys)
			{
				Base.Actions[action].SetVisible(false);
			}

			openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
			ViewInvoice.SetVisible(true);
		}

		#region Select
		public PXSelectJoin<ARAdjust2,
				InnerJoin<ARPayment,
					On<ARPayment.docType, Equal<ARAdjust2.adjgDocType>,
						And<ARPayment.refNbr, Equal<ARAdjust2.adjgRefNbr>>>>,
			Where<ARAdjust2.invoiceID, Equal<Current<ARInvoice.noteID>>>> Adjustments;

		#endregion

		#region Actions

		public PXAction<ARInvoice> ViewInvoice;

		[PXUIField(DisplayName = "View Invoice/Memo", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton(Connotation = ActionConnotation.Primary)]
		public void viewInvoice()
		{
			if (Base.CurrentDocument?.Current == null || Base.CurrentDocument.Current?.RefNbr == null
				|| Base.CurrentDocument.Cache.GetStatus(Base.CurrentDocument.Current) == PXEntryStatus.Inserted)
			{
				return;
			}

			var parameters = new Dictionary<string, string>();
			parameters["DocType"] = Base.CurrentDocument.Current.DocType;
			parameters["RefNbr"] = Base.CurrentDocument.Current.RefNbr;

			throw new PXReportRequiredException(parameters, ARReports.InvoiceMemoReportID, "Invoice/Memo");
		}

		public PXAction<ARInvoice> ViewPaymentDetails;
		[PXUIField(DisplayName = "Payment Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewPaymentDetails(PXAdapter adapter)
		{
			if (Adjustments.Current != null)
			{
				SPPaymentDetailsMaint graph = PXGraph.CreateInstance<SPPaymentDetailsMaint>();
				graph.Clear();
				graph.CurrentDocument.Current = PXSelect<ARPayment,
						Where<ARPayment.refNbr, Equal<Required<ARPayment.refNbr>>, And<ARPayment.docType, Equal<Required<ARPayment.docType>>>>>
						.Select(Base, Adjustments.Current.AdjgRefNbr, Adjustments.Current.AdjgDocType);
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			}
			return adapter.Get();
		}

		#endregion

		#region Event Handlers

		protected void _(Events.RowSelected<ARInvoice> e)
		{
			PXUIFieldAttribute.SetEnabled<ARInvoice.customerID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetReadOnly<ARPayment.cashAccountID>(e.Cache, e.Row);
			PXUIFieldAttribute.SetDisplayName<ARPayment.cashAccountID>(e.Cache, "Payment Method");
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Reference Number")]
		public void _(Events.CacheAttached<ARInvoice.refNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Date")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARInvoice.docDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Due Date")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARInvoice.dueDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Invoice Total")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARInvoice.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Outstanding Amount")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARInvoice.curyDocBal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Payment Ref. Nbr.")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARAdjust2.adjgRefNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Applied Amount")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARAdjust2.curyAdjdAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Payment Date", IsReadOnly = true)]
		public void _(Events.CacheAttached<ARAdjust2.adjgDocDate> e) { }

		#endregion
	}
#nullable restore
}

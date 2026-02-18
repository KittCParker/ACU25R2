using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.DependencyInjection;
using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.AR.Standalone;
using PX.Objects.CM;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using static PX.Data.PXAccess;
using static PX.Objects.AR.ARDocumentEnq;
using ARAdjust = PX.Objects.AR.ARAdjust;
using ARInvoice = PX.Objects.AR.ARInvoice;
using ARPayment = PX.Objects.AR.ARPayment;

namespace PX.Objects.Portals;

#nullable disable
public class SPBalanceOverviewMaint : ARDocumentEnq, IGraphWithInitialization
{
	public bool InvoicesOnly;
	public PXSelect<SPDocumentsTotal> DocumentTotal;
	protected virtual IEnumerable documentTotal()
	{
		this.SetBaseFilter(true);

		foreach (ARDocumentResult it in SelectDetails(true))
		{
			var ext = Documents.Cache.GetExtension<SPInvoiceExt>(it);
			var total = DocumentTotal.Cache.CreateInstance() as SPDocumentsTotal;
			total.OverdueTotal = ext?.CuryInvoiceOverdueBal;
			total.Due7Days = ext?.CuryInvoiceDue7Days;
			total.OutstandingTotal = ext?.CuryInvoiceBal;
			total.UnappliedPayment = ext?.CuryPaymentBal;
			total.CustomerBalance = it.CuryDocBal;
			total.CuryID = it.CuryID;
			total.CurySymbol = CurrencyCollection.GetCurrency(it.CuryID)?.CurySymbol;

			yield return total;
		}
	}

	[PXHidden]
	public class ARInvoiceFilterAlias : ARInvoice
	{
		public abstract class invoiceNbr : Data.BQL.BqlString.Field<invoiceNbr> { }

		public abstract class docType : Data.BQL.BqlString.Field<docType> { }
	}

	protected override BqlCommand AdjustBqlCommand(Type queryType, BqlCommand sel, bool summarize,
		Type aggregate, ref List<Type> restrictedFields)
	{
		if (InvoicesOnly)
		{
			sel = sel.WhereAnd<Where<Exists<Select<ARInvoiceFilterAlias,
				Where<ARInvoiceFilterAlias.refNbr.IsEqual<ARDocumentResult.refNbr>
					 .And<ARInvoiceFilterAlias.docType.IsEqual<ARDocumentResult.docType>>>>>>>();
			sel = sel.WhereAnd<Where<ARDocumentResult.docType.IsIn<
											ARDocType.finCharge,
											ARDocType.invoice,
											ARDocType.creditMemo,
											ARDocType.debitMemo
											>>>();
		}

		if (summarize)
		{
			//Add group by currency here.
			aggregate = typeof(Aggregate<
				GroupBy<ARDocumentResult.released,
				GroupBy<ARDocumentResult.curyID,
				Sum<ARDocumentResult.curyDocBal,
				Sum<SPInvoiceExt.curyInvoiceBal,
				Sum<SPInvoiceExt.curyInvoiceOverdueBal,
				Sum<SPInvoiceExt.curyInvoiceDue7Days,
				Sum<SPInvoiceExt.curyPaymentBal
				>>>>>>>>);
			restrictedFields = new List<Type>()
				{
					typeof(ARDocumentResult.released),
					typeof(ARDocumentResult.curyID),
					typeof(ARDocumentResult.curyDocBal),
					typeof(SPInvoiceExt.curyInvoiceOverdueBal),
					typeof(SPInvoiceExt.curyInvoiceDue7Days),
					typeof(SPInvoiceExt.curyInvoiceBal),
					typeof(SPInvoiceExt.curyPaymentBal)
				};
		}
		queryType = typeof(ARDocumentResult);
		return base.AdjustBqlCommand(queryType, sel, summarize, aggregate, ref restrictedFields);
	}

	public void SetBaseFilter(bool openDocs, string docType = null)
	{
		GetExtension<SPBalanceOverviewMaintExt>().SetBaseFilter(openDocs, docType);
	}
	protected override PXView CreateDocumentView(BqlCommand sel, bool summarize)
	{
		return new PXView(this, summarize, sel);
	}

	public virtual void Initialize()
	{
		Documents.Join<InnerJoin<Customer, On<Customer.bAccountID, Equal<ARDocumentResult.customerID>>>>();

		foreach (string action in Actions.Keys)
		{
			Actions[action].SetVisible(false);
		}

		Cancel.SetVisible(true);
		Documents.Cache.AllowUpdate = true;
	}
}

public class SPBalanceOverviewMaintExt : SPBaseExt<SPBalanceOverviewMaint, SPDocumentsFilter>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	public override void Initialize()
	{
		base.Initialize();
		PaySelectedInvoice.SetVisible(true);
	}

	#region Select

	public PXFilter<SPDocumentsFilter> SummaryFilter;

	public PXSelectJoin<ARAdjust,
		InnerJoin<ARRegisterAlias,
			On<ARAdjust.adjgDocType, Equal<ARRegisterAlias.docType>,
			And<ARAdjust.adjgRefNbr, Equal<ARRegisterAlias.refNbr>>>>,
		Where<
			ARAdjust.adjdDocType, Equal<Required<ARAdjust.adjdDocType>>,
			And<ARAdjust.adjdRefNbr, Equal<Required<ARAdjust.adjdRefNbr>>,
			And<ARAdjust.released, NotEqual<True>,
			And<Not<ARAdjust.voided, Equal<True>,
			And<ARRegisterAlias.voided, Equal<True>,
			And<Where<ARRegisterAlias.docType, Equal<ARDocType.payment>,
				Or<ARRegisterAlias.docType, Equal<ARDocType.prepayment>>>>>>>>>>> UnreleasedApplication;

	[PXFilterable]
	public SelectFrom<ARDocumentResult>
		.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<ARDocumentResult.customerID>>
		.OrderBy<ARDocumentResult.docDate.Desc>
		.View OpenDocuments;

	protected virtual IEnumerable openDocuments()
	{
		Base.InvoicesOnly = false;
		SetBaseFilter(true);
		// Acuminator disable once PX1087 StackOverflowExceptionInBaseViewDelegateInvocation [Justification]

		var result = Base.Documents.SelectWithViewContext();
		PXView.StartRow = 0;

		return result;
	}

	[PXFilterable]
	public SelectFrom<ARDocumentResult>
		.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<ARDocumentResult.customerID>>
		.OrderBy<ARDocumentResult.docDate.Desc>
		.View AllInvoices;

	protected virtual IEnumerable allInvoices()
	{
		Base.InvoicesOnly = true;
		SetBaseFilter(false);
		// Acuminator disable once PX1087 StackOverflowExceptionInBaseViewDelegateInvocation [Justification]

		var result = Base.Documents.SelectWithViewContext();
		PXView.StartRow = 0;

		return result;
	}

	[PXFilterable]
	public SelectFrom<SPARPayment>
		.InnerJoin<BAccount>.On<BAccount.bAccountID.IsEqual<SPARPayment.customerID>>
		.LeftJoin<CustomerPaymentMethod>.On<CustomerPaymentMethod.pMInstanceID.IsEqual<SPARPayment.pMInstanceID>>
		.Where<SPARPayment.customerID.IsInSequence<Restriction.PortalCustomers>
			.And<SPARPayment.docType.IsNotIn<ARPaymentType.refund, ARPaymentType.cashSale, ARPaymentType.cashReturn>>>
		.OrderBy<SPARPayment.docDate.Desc>
		.View AllPayments;
	#endregion

	#region Filtering
	public void SetBaseFilter(bool openDocs, string docType = null)
	{
		SPPortal portal = Portal.Current;
		if (portal == null)
		{
			return;
		}

		ARDocumentFilter filter = Base.Filter.Current;
		filter.OrgBAccountID = null;
		filter.BranchID = portal.RestrictByBranchID;
		filter.OrganizationID = portal.RestrictByOrganizationID;
		filter.ShowAllDocs = !openDocs;
		filter.DocType = docType;
		Base.Filter.Update(filter);
	}
	#endregion

	#region Action

	public PXAction<ARDocumentFilter> PayAllDocuments;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Delete,
		MapViewRights = PXCacheRights.Select)]
	[PXButton(Connotation = ActionConnotation.Primary)]
	public virtual void payAllDocuments()
	{
		string curyID = Base.DocumentTotal.Current.CuryID;
		var list =
		(
			from ARDocumentResult doc in Base.Documents.Select()
			where ARDocType.Payable(doc.DocType) == true && doc.CuryID == curyID
			select doc
		).ToList();
		PayDocuments(list, true);
	}

	public PXAction<ARDocumentFilter> PaySelectedInvoice;
	[PXUIField(DisplayName = "Proceed to Payment", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
	[PXButton(Connotation = ActionConnotation.Primary)]
	public virtual void paySelectedInvoice()
	{
		var list =
		(
			from ARDocumentResult doc in Base.Documents.Cache.Updated
			let invoice = Base.Documents.Cache.GetExtension<SPInvoiceExt>(doc)
			where invoice?.Selected == true
			select doc
		).ToList();
		PayDocuments(list, false);
	}

	protected virtual void PayDocuments(List<ARDocumentResult> documents, bool silent)
	{
		SPPayInvoiceMaint graph = PXGraph.CreateInstance<SPPayInvoiceMaint>();
		var voidedSet = new HashSet<ARRegisterAlias>(Base.Caches<ARRegisterAlias>().GetKeyComparer());
		foreach (ARDocumentResult doc in documents)
		{
			var applications = UnreleasedApplication.Select(doc.DocType, doc.RefNbr);
			foreach (PXResult<ARAdjust, ARRegisterAlias> row in applications)
			{
				ARRegisterAlias p = PXResult.Unwrap<ARRegisterAlias>(row);
				if (p.CreatedByScreenID.StartsWith("SP") && !voidedSet.Contains(p))
				{
					graph.Document.Search<ARPayment.refNbr>(p.RefNbr, p.DocType);
					if (graph.Document.Current.Released == true) return;
					PXAction delete = graph.Actions[nameof(graph.Delete)];
					if (delete.GetEnabled())
					{
						delete.Press();
					}
					else
					{
						ARPaymentEntryPaymentTransaction ext = graph.GetExtension<ARPaymentEntryPaymentTransaction>();
						if (ext.CanValidate())
						{
							ext.validateCCPayment.Press();
						}

						if (ext.CanVoid())
						{
							if (string.IsNullOrEmpty(graph.Document.Current.ExtRefNbr))
							{
								graph.Document.Current.ExtRefNbr = graph.Document.Current.RefNbr;
								graph.Document.Update(graph.Document.Current);
							}
							graph.voidCheck.Press();
							voidedSet.Add(p);
						}
					}
				}
			}
		}

		ARPayment payment = graph.CreateCCPayment(null, this.SummaryFilter.Current.CuryID);
		if (payment != null)
		{
			bool rejectPayment = false;
			foreach (ARDocumentResult row in documents)
			{
				var invoice = Base.Documents.Cache.GetExtension<SPInvoiceExt>(row);
				ARAdjust adj = graph.Adjustments.Cache.CreateInstance() as ARAdjust;
				adj.AdjdRefNbr = row.RefNbr;
				adj.AdjdDocType = row.DocType;
				adj.CuryAdjgAmt = invoice.CuryAmountToPay;
				try
				{
					graph.Adjustments.Insert(adj);
				}
				catch
				{
					Base.Documents.Cache.RaiseExceptionHandling<SPInvoiceExt.selected>(row, true,
						new PXSetPropertyException<SPInvoiceExt.selected>(SPMessages.UnableToPayDocument, row.RefNbr));
					rejectPayment = !silent;
				}
			}
			graph.Document.Current.CuryOrigDocAmt -= graph.Document.Current.CuryUnappliedBal;
			graph.Document.Update(graph.Document.Current);
			if (graph.Document.Current.CuryOrigDocAmt > 0m && !rejectPayment)
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
		}
	}

	public PXAction<ARDocumentFilter> ViewARDocument;
	[PXUIField(DisplayName = "Document Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewARDocument(PXAdapter adapter)
	{
		if (Base.Documents?.Current == null || Base.Documents.Current?.RefNbr == null)
		{
			return SummaryFilter.Select();
		}

		if (Base.Documents.Current.DocType == ARDocType.Invoice
			|| Base.Documents.Current.DocType == ARDocType.FinCharge)
		{
			var parameters = new Dictionary<string, string>();
			parameters["DocType"] = Base.Documents.Current.DocType;
			parameters["RefNbr"] = Base.Documents.Current.RefNbr;

			throw new PXReportRequiredException(parameters, ARReports.InvoiceMemoReportID, "Invoice/Memo");
		}
		else if (Base.Documents.Current.DocType == ARDocType.Payment ||
			Base.Documents.Current.DocType == ARDocType.CreditMemo ||
			Base.Documents.Current.DocType == ARDocType.Prepayment ||
			Base.Documents.Current.DocType == ARDocType.Refund
			)
		{
			var graph = PXGraph.CreateInstance<SPPaymentDetailsMaint>();
			graph.Clear();
			var current = new SelectFrom<ARPayment>
				.Where<ARPayment.docType.IsEqual<ARDocumentResult.docType.FromCurrent>
					.And<ARPayment.refNbr.IsEqual<ARDocumentResult.refNbr.FromCurrent>>>
				.View(Base).SelectSingle();
			graph.CurrentDocument.Current = current;
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			return adapter.Get();
		}

		return SummaryFilter.Select();
	}

	public PXAction<ARDocumentFilter> ViewPayment;
	[PXUIField(DisplayName = "Payment Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewPayment(PXAdapter adapter)
	{
		if (AllPayments?.Current == null || AllPayments.Current?.RefNbr == null)
		{
			return SummaryFilter.Select();
		}

		var graph = PXGraph.CreateInstance<SPPaymentDetailsMaint>();
		graph.Clear();
		graph.CurrentDocument.Current = AllPayments.Current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		return adapter.Get();
	}

	public PXAction<ARDocumentFilter> ViewInvoice;
	[PXUIField(DisplayName = "View Invoice", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewInvoice(PXAdapter adapter)
	{
		if (Base.Documents.Current != null && Base.Documents.Current?.RefNbr != null)
		{
			SPInvoiceDetailsMaint graph = PXGraph.CreateInstance<SPInvoiceDetailsMaint>();
			graph.Clear();
			graph.CurrentDocument.Current = PXSelect<ARInvoice,
					Where<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>, And<ARInvoice.docType, Equal<Required<ARInvoice.docType>>>>>
					.Select(Base, Base.Documents.Current.RefNbr, Base.Documents.Current.DocType);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		}
		return SummaryFilter.Select();
	}
	#endregion

	#region CacheAttached

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Ref.Number")]
	public void _(Events.CacheAttached<ARDocumentResult.refNbr> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Date")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.docDate> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Balance")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	[CuryText(typeof(ARDocumentResult.curyID))]
	public void _(Events.CacheAttached<ARDocumentResult.curyDocBal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Total Amount (Doc. Currency)")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.curyOrigDocAmtWithRetainageTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Doc. Currency")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.curyID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Description")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.docDesc> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Due Date")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.dueDate> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[LabelList(typeof(ARDocType))]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Type")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.docType> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Total Amount")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	[CuryText(typeof(ARDocumentResult.curyID))]
	public void _(Events.CacheAttached<ARDocumentResult.curyOrigDocAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[CuryText(typeof(ARDocumentResult.curyID))]
	public void _(Events.CacheAttached<ARDocumentResult.curyOrigDiscAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "External Ref. Nbr.")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<ARDocumentResult.extRefNbr> e) { }

	[PXDefault(typeof(AccessInfo.bAccountID))]
	public void _(Events.CacheAttached<ARDocumentFilter.customerID> e) { }
	[PXDefault(true)]
	public void _(Events.CacheAttached<ARDocumentFilter.showAllDocs> e) { }

	[PXDefault(true)]
	public void _(Events.CacheAttached<ARDocumentFilter.includeChildAccounts> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[CuryText(typeof(SPARPayment.curyID))]
	public void _(Events.CacheAttached<SPARPayment.curyOrigDocAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[CuryText(typeof(SPARPayment.curyID))]
	[PXUIField(DisplayName = "Unapplied Balance")]
	public void _(Events.CacheAttached<SPARPayment.curyUnappliedBal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[CuryText(typeof(SPARPayment.curyID))]
	[PXUIField(DisplayName = "Cash Discount Taken")]
	public void _(Events.CacheAttached<SPARPayment.curyDiscTaken> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "External Ref. Nbr.")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	public void _(Events.CacheAttached<SPARPayment.extRefNbr> e) { }

	#endregion

	#region Event Handlers

	protected void _(Events.RowUpdated<ARDocumentResult> e)
	{
		var invoiceExt = Base.Documents.Cache.GetExtension<SPInvoiceExt>(e.Row);
		invoiceExt.CuryAmountToPay =
			invoiceExt.Selected == true && !(invoiceExt.CuryAmountToPay > 0) ? e.Row.CuryDocBal : 0m;

		if (invoiceExt.Selected == true && this.SummaryFilter.Current.DocumentsSelected == 1 &&
			this.SummaryFilter.Current.CuryID != e.Row.CuryID)
		{
			this.SummaryFilter.Current.CuryID = e.Row.CuryID;
		}

		if (this.SummaryFilter.Current.DocumentsSelected == 0)
			this.SummaryFilter.Current.CuryID = Base.Accessinfo.BaseCuryID;
	}
	protected void _(Events.RowSelected<SPDocumentsFilter> e)
	{
		PaySelectedInvoice.SetEnabled(e.Row.DocumentsSelected > 0);
	}
	protected void _(Events.RowSelected<ARDocumentResult> e)
	{
		if (e?.Row == null)
		{
			return;
		}

		var hasUnprocessedPayment = HasUnprocessedPayment(e.Row);
		PXUIFieldAttribute.SetEnabled<SPInvoiceExt.selected>(e.Cache, e.Row,
			e.Row.CuryDocBal > decimal.Zero && !hasUnprocessedPayment);

		OpenDocuments.SetValueExt<SPInvoiceExt.hasUnreleasedPayment>(e.Row, hasUnprocessedPayment);

		bool showMultiCurrency = PXAccess.FeatureInstalled<FeaturesSet.multicurrency>();
		PXUIFieldAttribute.SetVisible<ARDocumentResult.curyOrigDocAmtWithRetainageTotal>(e.Cache, e.Row, showMultiCurrency);
		PXUIFieldAttribute.SetVisible<ARDocumentResult.curyID>(e.Cache, e.Row, showMultiCurrency);
	}

	public void _(Events.FieldVerifying<ARDocumentResult, SPInvoiceExt.selected> e)
	{
		if (e.NewValue.Equals(false)) return;

		if (this.SummaryFilter.Current.DocumentsSelected > 0 && e.Row.CuryID != SummaryFilter.Current.CuryID)
			throw new PXSetPropertyException<SPInvoiceExt.selected>(SPMessages.UnableToPayDocument, e.Row.RefNbr);

		if (HasUnprocessedPayment(e.Row))
		{
			throw new PXSetPropertyException<SPInvoiceExt.selected>(SPMessages.UnableToPayDocument, e.Row.RefNbr);
		}
	}

	#endregion

	private bool HasUnprocessedPayment(ARDocumentResult doc)
	{
		return UnreleasedApplication.Select(doc.DocType, doc.RefNbr)
			.Any(adj => !((ARAdjust)adj).CreatedByScreenID.StartsWith("SP"));
	}


}
#nullable restore

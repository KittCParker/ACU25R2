using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using PX.Objects.SO;
using PX.SM;
using static PX.Data.PXUIFieldAttribute;
using static PX.Objects.AR.ARDocumentEnq;
using static PX.Objects.SO.SOOrderStatus;

namespace PX.Objects.Portals;

#nullable disable

public class SPDashboardMaint : SPBalanceOverviewMaint
{
	#region Selects
	[PXFilterable]
	public SelectFrom<SPInventoryItem>.View FilteredItems;

	protected virtual IEnumerable filteredItems()
	{
		return GetExtension<SPDashboardMaintExt>()?.FetchItems(FetchItemsSource.PastOrders);
	}

	#region Cases
	[PXCopyPasteHiddenView]
	public SelectFrom<SPCRCase>
		.LeftJoin<CRCaseClass>.On<CRCaseClass.caseClassID.IsEqual<SPCRCase.caseClassID>>
		.LeftJoin<Contact>.On<CR.Contact.contactID.IsEqual<SPCRCase.contactID>>
		.LeftJoin<CRContactClass>.On<Contact.classID.IsEqual<CRContactClass.classID>>
		.LeftJoin<Users>.On<Users.pKID.IsEqual<CR.Contact.userID>>
		.InnerJoin<SPCRActivity>.On<SPCRActivity.refNoteID.IsEqual<SPCRCase.noteID>
			.And<SPCRActivity.isPrivate.IsNotEqual<True>>>
		.LeftJoin<SMEmailBody>.On<SMEmailBody.refNoteID.IsEqual<SPCRActivity.noteID>>
		.Where<SPCRCase.customerID.IsInSequence<Restriction.PortalCustomers>
			.And<SPCRCase.isActive.IsEqual<True>>
			.And<Brackets<CRCaseClass.isInternal.IsEqual<False>.Or<CRCaseClass.isInternal.IsNull>>>
			.And<Brackets<CRContactClass.isInternal.IsEqual<False>.Or<CRContactClass.isInternal.IsNull>>>
			.And<SPCRActivity.outgoing.IsEqual<True>>
			.And<Not<Exists<SelectFrom<SPCRActivityAlias>
				.Where<SPCRActivityAlias.refNoteID.IsEqual<SPCRCase.noteID>
				.And<SPCRActivityAlias.isPrivate.IsNotEqual<True>>
				.And<SPCRActivityAlias.lastModifiedDateTime.IsGreater<SPCRActivity.lastModifiedDateTime>>>>>>>
		.OrderBy<SPCRCase.lastModifiedDateTime.Desc>
		.View Cases;

	protected virtual IEnumerable cases()
	{
		var view = new PXView(this, false, Cases.View.BqlSelect);
		var cases = view.SelectWithViewContext();


		foreach (PXResult<SPCRCase, CRCaseClass, Contact, CRContactClass, Users, SPCRActivity, SMEmailBody> row in cases)
		{
			SPCRCase cRCase = row;
			SPCRActivity activity = row;
			CRCaseClass caseClass = row;
			Users userContact = row;
			SMEmailBody email = row;

			var message = cRCase.Description;
			if (activity.RefNoteID != null)
			{
				message = (activity.ClassID == CRActivityClass.Email) ? email.Body : activity.Body;
			}

			cRCase.LastMessage = PX.Data.Search.SearchService.Html2PlainText(message);

			SetVisible<SPCRCase.contactID>(Cases.Cache, cRCase, userContact.Username != this.Accessinfo.UserName);
		}

		return cases;
	}
	#endregion

	#endregion

	public PXAction<SPDashboardInfo> viewCatalog;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton]
	public virtual void ViewCatalog()
	{
		var graph = PXGraph.CreateInstance<SPCatalogMaint>();
		graph.Clear();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
	}

	public PXAction<SPDashboardInfo> viewBalance;
	[PXUIField(DisplayName = "Pay", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton]
	public virtual void ViewBalance()
	{
		var graph = PXGraph.CreateInstance<SPBalanceOverviewMaint>();
		graph.Clear();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
	}

	public PXAction<SPDashboardInfo> viewCases;
	[PXUIField(DisplayName = "Cases", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton]
	public virtual void ViewCases()
	{
		var graph = PXGraph.CreateInstance<SPCasesMaint>();
		graph.Clear();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
	}

	public override void Initialize()
	{
		base.Initialize();
		viewBalance.SetVisible(PXAccess.VerifyRights(typeof(SPPaymentDetailsMaint)));
		viewCatalog.SetVisible(PXAccess.VerifyRights(typeof(SPCatalogMaint)));
		viewCases.SetVisible(PXAccess.VerifyRights(typeof(SPCaseMaint)));
	}
}

public class SPDashboardMaintExt : SPInventoryItemExt<SPDashboardMaint, SPInventoryItem>
{
	public PXFilter<SPDashboardInfo> DashboardInfo;

	public PXSelect<BAccount, Where2<Match<Current<AccessInfo.userName>>, And<BAccount.bAccountID, Equal<Restriction.currentAccountID>>>> BAccount;

	protected virtual IEnumerable dashboardInfo()
	{
		SPPortal portal = Portal.Select();

		var info = new SPDashboardInfo();
		info.OpenCases = SelectFrom<SPCRCase>
			.LeftJoin<CRCaseClass>.On<CRCaseClass.caseClassID.IsEqual<SPCRCase.caseClassID>>
			.Where<SPCRCase.customerID.IsInSequence<Restriction.PortalCustomers>
				.And<SPCRCase.isActive.IsEqual<True>>
				.And<Brackets<CRCaseClass.isInternal.IsEqual<False>.Or<CRCaseClass.isInternal.IsNull>>>>
				.AggregateTo<Count>.View.Select(Base).RowCount.Value;
		info.Header = portal.PortalDescription;
		return new[] { info };
	}

	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	public override void Initialize()
	{
		base.Initialize();

		addToCart.SetVisible(true);
		viewDetails.SetVisible(true);
		ViewCase.SetVisible(PXAccess.VerifyRights(typeof(SPCaseMaint)));
		ViewOrder.SetVisible(PXAccess.VerifyRights(typeof(SPOrderMaint)));
	}

	#region OpenInvoices
	[PXFilterable]
	public SelectFrom<ARDocumentResult>
		.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<ARDocumentResult.customerID>>
		.OrderBy<ARDocumentResult.docDate.Desc>
		.View OpenInvoices;

	protected virtual IEnumerable openInvoices()
	{
		Base.SetBaseFilter(true, ARDocType.Invoice);
		// Acuminator disable once PX1087 StackOverflowExceptionInBaseViewDelegateInvocation [Justification]

		var result = Base.Documents.SelectWithViewContext();
		PXView.StartRow = 0;

		return result;
	}

	public delegate BqlCommand adjustBqlCommand(Type queryType, BqlCommand sel, bool summarize,
		Type aggregate, ref List<Type> restrictedFields);
	#endregion

	#region OpenOrders
	[PXFilterable]
	public SelectFrom<SPSOOrder>
			.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<SPSOOrder.customerID>>
			.LeftJoin<Location>.On<Location.locationID.IsEqual<SPSOOrder.customerLocationID>>
		.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>
			.And<SPSOOrder.status.IsNotIn<completed, cancelled, pendingProcessing, voided, expired, pendingApproval, invoiced>>
			.And<SPSOOrder.cancelled.IsNotEqual<True>>
			.And<SPSOOrder.behavior.IsNotEqual<SOBehavior.qT>>
			.And<SPSOOrder.completed.IsNotEqual<True>>>
		.OrderBy<SPSOOrder.createdDateTime.Desc>.View OpenOrders;
	#endregion

	#region CacheAttached

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Date", Visible = true, IsReadOnly = true)]
	public void _(Events.CacheAttached<SPSOOrder.orderDate> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Delivery Date", Visible = true, IsReadOnly = true)]
	public void _(Events.CacheAttached<SPSOOrder.shipDate> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Order Total", Visible = true, IsReadOnly = true)]
	[CuryText(typeof(SPSOOrder.curyID))]
	public void _(Events.CacheAttached<SPSOOrder.curyOrderTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Amount Paid", Visible = true, IsReadOnly = true)]
	[CuryText(typeof(SPSOOrder.curyID))]
	public void _(Events.CacheAttached<SPSOOrder.curyPaidAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Unpaid Balance", Visible = true, IsReadOnly = true)]
	[CuryText(typeof(SPSOOrder.curyID))]
	public void _(Events.CacheAttached<SPSOOrder.curyUnpaidBalance> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Unbilled Balance", Visible = true, IsReadOnly = true)]
	[CuryText(typeof(SPSOOrder.curyID))]
	public void _(Events.CacheAttached<SPSOOrder.curyUnbilledOrderTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Unshipped Amount", Visible = true, IsReadOnly = true)]
	[CuryText(typeof(SPSOOrder.curyID))]
	public void _(Events.CacheAttached<SPSOOrder.curyOpenOrderTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Customer", Visible = true, IsReadOnly = true)]
	public void _(Events.CacheAttached<SPSOOrder.customerID> e) { }
	#endregion

	#region Actions

	public PXAction<SPPortal> ViewOrder;
	[PXUIField(DisplayName = "Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewOrder(PXAdapter adapter)
	{
		var graph = PXGraph.CreateInstance<SPOrderMaint>();
		graph.Clear();
		var current = new SelectFrom<SOOrder>
			.Where<SOOrder.orderType.IsEqual<SPSOOrder.orderType.FromCurrent>
				.And<SOOrder.orderNbr.IsEqual<SPSOOrder.orderNbr.FromCurrent>>>
			.View(Base).SelectSingle();
		graph.Document.Current = current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		return adapter.Get();
	}

	public PXAction<SPPortal> ViewCase;
	[PXUIField(DisplayName = "View Case", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewCase(PXAdapter adapter)
	{
		var graph = PXGraph.CreateInstance<SPCaseMaint>();
		graph.Clear();
		var current = new SelectFrom<CRCase>
			.Where<CRCase.caseCD.IsEqual<SPCRCase.caseCD.FromCurrent>>
			.View(Base).SelectSingle();
		graph.CaseCurrent.Current = current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		return adapter.Get();
	}


	public PXAction<ARDocumentFilter> ViewARDocument;
	[PXUIField(DisplayName = "Document Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewARDocument(PXAdapter adapter)
	{
		if (Base.Documents?.Current == null || Base.Documents.Current?.RefNbr == null)
		{
			return adapter.Get();
		}

		if (Base.Documents.Current.DocType == ARDocType.Invoice)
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

		return adapter.Get();
	}
	#endregion

}

#nullable restore


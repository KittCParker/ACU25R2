using System;
using System.Collections;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CN.Common.Services;
using PX.Objects.CN.Subcontracts.AP.CacheExtensions;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.APInvoiceSmartPanel;

using ApMessages = PX.Objects.CN.Subcontracts.AP.Descriptor.Messages;
using PoMessages = PX.Objects.PO.Messages;

namespace PX.Objects.CN.Subcontracts.AP.GraphExtensions
{
	public class ApInvoiceEntryAddSubcontractsExtension
		: PXGraphExtension<AddPOOrderLineExtension, AddPOOrderExtension, APInvoiceEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.construction>()
			&& !SiteMapExtension.IsTaxBillsAndAdjustmentsScreenId();

		public class POOrderTypeListAttribute : PXStringListAttribute
		{
			public POOrderTypeListAttribute() : base(
				new[]
				{
					Pair(POOrderType.RegularOrder, PoMessages.RegularOrder),
					Pair(POOrderType.DropShip, PoMessages.DropShip),
					Pair(POOrderType.ProjectDropShip, PoMessages.ProjectDropShip),
					Pair(POOrderType.Blanket, PoMessages.Blanket),
					Pair(POOrderType.StandardBlanket, PoMessages.StandardBlanket),
					Pair(POOrderType.RegularSubcontract, PM.Descriptor.Messages.Subcontract),
				})
			{}
		}

		[PXCopyPasteHiddenView]
		public SelectFrom<POOrderRS>
			.InnerJoin<POLine>.On<POOrderRS.orderNbr.IsEqual<POLine.orderNbr>
				.And<POOrderRS.orderType.IsEqual<POLine.orderType>>>
			.View Subcontracts;

		[PXCopyPasteHiddenView]
		public PXSelect<POLineRS> SubcontractLines;
		public PXSelect<POLine> POLines;

		public PXAction<APInvoice> viewSubcontractFromSubcontracts;

		[PXUIField(MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		protected virtual void ViewSubcontractFromSubcontracts()
		{
			POOrderRS row = Subcontracts.Current;
			if (row == null) return;

			POOrder doc = POOrder.PK.Find(Base, row.OrderType, row.OrderNbr)
				?? throw new PXException(PoMessages.PurchaseOrderNotFound, row.OrderType, row.OrderNbr);

			SubcontractEntry graph = PXGraph.CreateInstance<SubcontractEntry>();
			PXRedirectHelper.TryRedirect(graph, doc, PXRedirectHelper.WindowMode.NewWindow);
		}

		public PXAction<APInvoice> viewSubcontractFromSubcontractLines;

		[PXUIField(MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		protected virtual void ViewSubcontractFromSubcontractLines()
		{
			POLineRS row = SubcontractLines.Current;
			if (row == null) return;

			POOrder doc = POOrder.PK.Find(Base, row.OrderType, row.OrderNbr)
				?? throw new PXException(PoMessages.PurchaseOrderNotFound, row.OrderType, row.OrderNbr);

			SubcontractEntry graph = PXGraph.CreateInstance<SubcontractEntry>();
			PXRedirectHelper.TryRedirect(graph, doc, PXRedirectHelper.WindowMode.NewWindow);
		}

		public PXAction<APInvoice> AddSubcontracts;
		public PXAction<APInvoice> AddSubcontract;
		public PXAction<APInvoice> AddSubcontractLines;
		public PXAction<APInvoice> AddSubcontractLine;

		public IEnumerable poOrdersList()
		{
			return Base1.pOOrderslist().Cast<POOrderRS>()
				.Where(po => po.OrderType != POOrderType.RegularSubcontract);
		}

		public IEnumerable poOrderLinesList()
		{
			return Base2.pOOrderLinesList().Cast<POLineRS>()
				.Where(line => line.OrderType != POOrderType.RegularSubcontract);
		}

		public IEnumerable subcontracts()
		{
			var subcontracts = Base1
				.GetPOOrderList()
				.Where(x => x.GetItem<POOrderRS>().OrderType == POOrderType.RegularSubcontract &&
					x.GetItem<POOrderRS>().Status != POOrderStatus.Completed);
			foreach (var subcontract in subcontracts)
			{
				yield return subcontract;
			}
		}

		public IEnumerable subcontractLines()
		{
			var extension = PXCache<POOrderFilter>.GetExtension<PoOrderFilterExt>(Base2.orderfilter.Current);
			var result = Base2.pOOrderLinesList().Cast<POLineRS>()
				.Where(line => line.OrderType == POOrderType.RegularSubcontract &&
					extension.SubcontractNumber.IsIn(null, line.OrderNbr) &&
					line.Status != POOrderStatus.Completed);
			foreach (var line in result)
			{
				line.BilledQty = line.BilledQty ?? 0;
			}
			if (extension.ShowUnbilledLines != true)
			{
				result = result.Where(line => line.BilledQty != 0 || line.BilledAmt != 0);
			}
			return result;
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[POOrderTypeList]
		protected virtual void _(Events.CacheAttached<APTran.pOOrderType> _) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		protected virtual void _(Events.CacheAttached<POLineRS.lineNbr> _) {}

		protected virtual void _(Events.RowSelected<APInvoice> e)
		{
			var invoiceState = Base.GetDocumentState(e.Cache, e.Row);

			AddSubcontracts.SetEnabled(Base1.addPOOrder.GetEnabled());
			AddSubcontracts.SetVisible(invoiceState.IsDocumentInvoice || invoiceState.IsDocumentDebitAdjustment);
			AddSubcontractLines.SetEnabled(Base2.addPOOrderLine.GetEnabled());
			AddSubcontractLines.SetVisible(invoiceState.IsDocumentInvoice || invoiceState.IsDocumentDebitAdjustment);

			PXUIFieldAttribute.SetVisible<POLineRS.unbilledQty>(SubcontractLines.Cache, null, invoiceState.IsDocumentInvoice || invoiceState.IsDocumentDebitAdjustment);
			PXUIFieldAttribute.SetVisible<POLineRS.curyUnbilledAmt>(SubcontractLines.Cache, null, invoiceState.IsDocumentInvoice || invoiceState.IsDocumentDebitAdjustment);
			PXUIFieldAttribute.SetVisible<POLineRS.billedQty>(SubcontractLines.Cache, null, invoiceState.IsDocumentDebitAdjustment);
			PXUIFieldAttribute.SetVisible<POLineRS.curyBilledAmt>(SubcontractLines.Cache, null, invoiceState.IsDocumentDebitAdjustment);

			PXUIFieldAttribute.SetEnabled<APTran.curyDiscAmt>(Base.Transactions.Cache, null, !invoiceState.IsDocumentDebitAdjustment && !invoiceState.IsDocumentReleasedOrPrebooked);
			PXUIFieldAttribute.SetEnabled<APTran.discPct>(Base.Transactions.Cache, null, !invoiceState.IsDocumentDebitAdjustment && !invoiceState.IsDocumentReleasedOrPrebooked);

			PXUIFieldAttribute.SetVisible<PoOrderFilterExt.showUnbilledLines>(Base2.orderfilter.Cache, Base2.orderfilter.Current, invoiceState.IsDocumentDebitAdjustment);
		}

		protected virtual void _(Events.RowSelected<APTran> e)
		{
			if (e.Row == null) return;

			bool isDocumentReleasedOrPrebooked = Base.Document.Current?.Released == true || Base.Document.Current?.Prebooked == true;

			PXUIFieldAttribute.SetEnabled<APTran.curyDiscAmt>(e.Cache, e.Row, Base.Document.Current?.DocType != APDocType.DebitAdj && !isDocumentReleasedOrPrebooked);
			PXUIFieldAttribute.SetEnabled<APTran.discPct>(e.Cache, e.Row, Base.Document.Current?.DocType != APDocType.DebitAdj && !isDocumentReleasedOrPrebooked);
		}

		protected virtual void _(Events.FieldDefaulting<POOrderFilter.showBilledLines> e)
		{
			APInvoice doc = Base.Document.Current;
			if (e.Row != null)
			{
				e.NewValue = doc.DocType == APDocType.DebitAdj;
			}
		}

		protected virtual void _(Events.FieldDefaulting<PoOrderFilterExt.showUnbilledLines> e)
		{
			APInvoice doc = Base.Document.Current;
			if (e.Row != null)
			{
				e.NewValue = doc.DocType != APDocType.DebitAdj;
			}
		}

		[PXButton]
		[PXUIField(DisplayName = ApMessages.AddSubcontract, FieldClass = ApMessages.FieldClass.Distribution,
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		public virtual IEnumerable addSubcontracts(PXAdapter adapter)
			=> ShouldAddSubcontracts()
				? addSubcontract(adapter)
				: adapter.Get();

		[PXButton]
		[PXUIField(DisplayName = ApMessages.AddSubcontract,
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		public virtual IEnumerable addSubcontract(PXAdapter adapter)
		{
			return AddLines(Base1.AddPOOrder2, adapter);
		}

		[PXButton]
		[PXUIField(DisplayName = ApMessages.AddSubcontractLine, MapEnableRights = PXCacheRights.Select,
			MapViewRights = PXCacheRights.Select)]
		public virtual IEnumerable addSubcontractLines(PXAdapter adapter)
			=> ShouldAddSubcontractLines()
				? addSubcontractLine(adapter)
				: adapter.Get();

		[PXButton]
		[PXUIField(DisplayName = ApMessages.AddSubcontractLine, MapEnableRights = PXCacheRights.Select,
			MapViewRights = PXCacheRights.Select)]
		public virtual IEnumerable addSubcontractLine(PXAdapter adapter)
		{
			return AddLines(Base2.AddPOOrderLine2, adapter);
		}

		private static IEnumerable AddLines(Func<PXAdapter, IEnumerable> addLine, PXAdapter adapter)
		{
			try
			{
				return addLine(adapter);
			}
			catch (PXException exception) when (exception.MessageNoPrefix == PoMessages.FailedToAddLine)
			{
				throw new Exception(ApMessages.FailedToAddSubcontractLinesError);
			}
		}

		private bool ShouldAddSubcontracts()
		{
			return IsAdditionSubcontractsAvailable() &&
				Subcontracts.AskExt(AddSubcontractsPanelInitializeHandler, true).IsPositive();
		}

		private bool ShouldAddSubcontractLines()
		{
			return IsAdditionSubcontractsAvailable() &&
				SubcontractLines.AskExt(AddSubcontractLinesPanelInitializeHandler, true).IsPositive();
		}

		/// Overrides <seealso cref="AddPOOrderExtension.ShouldAddPOOrder"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public bool ShouldAddPOOrder()
		{
			return IsAdditionSubcontractsAvailable();
		}

		/// Overrides <seealso cref="AddPOOrderLineExtension.ShouldAddPOOrderLine"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public bool ShouldAddPOOrderLine()
		{
			return IsAdditionSubcontractsAvailable();
		}

		private bool IsAdditionSubcontractsAvailable()
		{
			return Base.Document.Current != null &&
				(Base.Document.Current.DocType == APDocType.Invoice || Base.Document.Current.DocType == APDocType.DebitAdj) &&
				Base.Document.Current.Released == false &&
				Base.Document.Current.Prebooked == false;
		}

		private void AddSubcontractLinesPanelInitializeHandler(PXGraph graph, string view)
		{
			ClearViewCache(Base2.orderfilter);
			ClearViewCache(SubcontractLines);
		}

		private void AddSubcontractsPanelInitializeHandler(PXGraph graph, string view)
		{
			var linkLineExtension = Base.GetExtension<LinkLineExtension>();
			ClearViewCache(linkLineExtension.filter);
			ClearViewCache(Subcontracts);
		}

		private static void ClearViewCache(PXSelectBase selectBase)
		{
			selectBase.Cache.ClearQueryCache();
			selectBase.View.Clear();
			selectBase.Cache.Clear();
		}
	}
}

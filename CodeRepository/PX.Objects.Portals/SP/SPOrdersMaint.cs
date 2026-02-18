using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.AR.Standalone;
using PX.Objects.CM;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using PX.Objects.SO;
using static PX.Objects.AR.ARDocumentEnq;
using static PX.Objects.SO.SOOrderStatus;
using ARPayment = PX.Objects.AR.ARPayment;

namespace PX.Objects.Portals
{
#nullable disable
	public class SPOrdersMaint : PXGraph<SPOrdersMaint>
	{
		private const int _negativeInt = -1;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
	}

	public class SPOrdersMaintExt : SPBaseExt<SPOrdersMaint, SPDocumentsFilter>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		public override void Initialize()
		{
			base.Initialize();
			PaySelectedOrders.SetVisible(true);
		}

		#region Select
		[PXFilterable]
		public SelectFrom<SPSOOrder>
				.LeftJoin<Customer>.On<Customer.bAccountID.IsEqual<SPSOOrder.customerID>>
				.LeftJoin<Location>.On<Location.locationID.IsEqual<SPSOOrder.customerLocationID>>
			.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>>
			.OrderBy<SPSOOrder.createdDateTime.Desc>.View AllOrders;

		[PXFilterable]
		public SelectFrom<SPSOOrder>
				.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<SPSOOrder.customerID>>
				.LeftJoin<Location>.On<Location.locationID.IsEqual<SPSOOrder.customerLocationID>>
			.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>
				.And<SPSOOrder.status.IsNotIn<completed, cancelled, pendingProcessing, voided, expired, pendingApproval, invoiced>>
				.And<SPSOOrder.cancelled.IsNotEqual<True>>
				//.And<SPSOOrder.rejected.IsNotEqual<True>>
				.And<SPSOOrder.completed.IsNotEqual<True>>>
			.OrderBy<SPSOOrder.createdDateTime.Desc>.View OpenOrders;

		[PXFilterable]
		public SelectFrom<SPSOOrder>
				.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<SPSOOrder.customerID>>
				.LeftJoin<Location>.On<Location.locationID.IsEqual<SPSOOrder.customerLocationID>>
			.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>
				.And<SPSOOrder.status.IsNotIn<completed, cancelled, pendingProcessing, voided, expired, pendingApproval, invoiced>>
				.And<SPSOOrder.cancelled.IsNotEqual<True>>
				.And<SPSOOrder.behavior.IsNotEqual<SOBehavior.qT>>
				//.And<SPSOOrder.rejected.IsNotEqual<True>>
				.And<SPSOOrder.completed.IsNotEqual<True>
				.And<SPSOOrder.unpaidBalance.IsGreater<decimal0>>>>
			.OrderBy<SPSOOrder.createdDateTime.Desc>.View UnpaidOrders;

		public SelectFrom<SPSOOrder>
			.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>
				.And<SPSOOrder.status.IsEqual<open>>>
			.AggregateTo<GroupBy<SPSOOrder.curyID>,
				Sum<SPSOOrder.curyUnpaidBalance>,
				Sum<SPSOOrder.openOrderQty>,
				Sum<SPSOOrder.unbilledOrderQty>>
			.View OpenOrdersByCury;

		public PXFilter<SPDocumentsFilter> SummaryFilter;

		public PXSelect<SPDocumentsTotal> OrdersTotal;
		protected virtual IEnumerable ordersTotal()
		{
			foreach (SPSOOrder it in OpenOrdersByCury.Select())
			{
				var total = OrdersTotal.Cache.CreateInstance() as SPDocumentsTotal;
				total.OutstandingTotal = it?.CuryUnpaidBalance;
				total.OpenOrderQtyTotal = it?.OpenOrderQty;
				total.UnbilledOrderQtyTotal = it?.UnbilledOrderQty;

				total.CuryID = it.CuryID;
				total.CurySymbol = CurrencyCollection.GetCurrency(it.CuryID)?.CurySymbol;

				yield return total;
			}
		}
		public PXSelectJoin<SOAdjust,
			InnerJoin<ARRegisterAlias,
				On<SOAdjust.adjgDocType, Equal<ARRegisterAlias.docType>,
				And<SOAdjust.adjgRefNbr, Equal<ARRegisterAlias.refNbr>>>>,
			Where<
				SOAdjust.adjdOrderType, Equal<Required<SOAdjust.adjdOrderType>>,
				And<SOAdjust.adjdOrderNbr, Equal<Required<SOAdjust.adjdOrderNbr>>,
				And<ARRegisterAlias.voided, Equal<True>,
				And<Where<ARRegisterAlias.docType, Equal<ARDocType.payment>,
					Or<ARRegisterAlias.docType, Equal<ARDocType.prepayment>>>>>>>> UnreleasedApplication;
		#endregion

		#region Action

		public PXAction<SPDocumentsFilter> PayAllDocuments;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Delete,
			MapViewRights = PXCacheRights.Select)]
		[PXButton(Connotation = ActionConnotation.Primary)]
		public virtual void payAllDocuments()
		{
			string curyID = OrdersTotal.Current.CuryID;
			var list = new List<SPSOOrder>();

			foreach (SPSOOrder doc in OpenOrders.Select())
			{
				if (doc.CuryID != curyID)
				{
					continue;
				}

				list.Add(doc);
			}

			PayDocuments(list);
		}

		public PXAction<SPDocumentsFilter> PaySelectedOrders;
		[PXUIField(DisplayName = "Proceed to Payment", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
		[PXButton(Connotation = ActionConnotation.Primary)]
		public virtual void paySelectedOrders()
		{
			var list = new List<SPSOOrder>();

			foreach (SPSOOrder doc in OpenOrders.Cache.Updated)
			{
				if (doc.Selected != true)
				{
					continue;
				}

				list.Add(doc);
			}

			PayDocuments(list);
		}

		private void PayDocuments(List<SPSOOrder> documents)
		{
			SPPayInvoiceMaint graph = PXGraph.CreateInstance<SPPayInvoiceMaint>();
			var voidedSet = new HashSet<ARRegisterAlias>(Base.Caches<ARRegisterAlias>().GetKeyComparer());
			foreach (SPSOOrder doc in documents)
			{
				var applications = UnreleasedApplication.Select(doc.OrderType, doc.OrderNbr);
				foreach (PXResult<SOAdjust, ARRegisterAlias> row in applications)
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
				foreach (SPSOOrder order in documents)
				{
					var SOAdjustments = graph.GetOrdersToApplyTabExtension()?.SOAdjustments;
					SOAdjust adj = SOAdjustments.Cache.CreateInstance() as SOAdjust;
					adj.AdjdOrderNbr = order.OrderNbr;
					adj.AdjdOrderType = order.OrderType;
					adj.CuryAdjgAmt = order.CuryUnpaidBalance;
					try
					{
						SOAdjustments.Insert(adj);
					}
					catch
					{
						OpenOrders.Cache.RaiseExceptionHandling<SPSOOrder.selected>(order, true,
							new PXSetPropertyException<SPSOOrder.selected>(SPMessages.UnableToPayDocument, order.RefNbr));
						rejectPayment = true;
					}
				}
				graph.Document.Current.CuryOrigDocAmt -= graph.Document.Current.CuryUnappliedBal;
				graph.Document.Update(graph.Document.Current);
				if (!rejectPayment)
					PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
			}
		}

		public PXAction<SPDocumentsFilter> ViewOrder;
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

		//public PXAction<ARDocumentFilter> ViewInvoice;
		//[PXUIField(DisplayName = "View Invoice", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		//[PXButton]
		//public virtual IEnumerable viewInvoice(PXAdapter adapter)
		//{
		//	if (Base.Documents.Current != null && Base.Documents.Current?.RefNbr != null)
		//	{
		//		SPInvoiceDetailsMaint graph = PXGraph.CreateInstance<SPInvoiceDetailsMaint>();
		//		graph.Clear();
		//		graph.CurrentDocument.Current = PXSelect<ARInvoice,
		//				Where<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>, And<ARInvoice.docType, Equal<Required<ARInvoice.docType>>>>>
		//				.Select(Base, Base.Documents.Current.RefNbr, Base.Documents.Current.DocType);
		//		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		//	}
		//	return SummaryFilter.Select();
		//}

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

		#region Event Handlers


		protected void _(Events.RowUpdated<SPSOOrder> e)
		{
			if (e.Row.Selected == true && this.SummaryFilter.Current.DocumentsSelected == 1 &&
				this.SummaryFilter.Current.CuryID != e.Row.CuryID)
			{
				this.SummaryFilter.Current.CuryID = e.Row.CuryID;
			}

			if (this.SummaryFilter.Current.DocumentsSelected == 0)
			{
				this.SummaryFilter.Current.CuryID = Base.Accessinfo.BaseCuryID;
			}
		}
		protected void _(Events.RowSelected<SPDocumentsFilter> e)
		{
			PaySelectedOrders.SetEnabled(e.Row.DocumentsSelected > 0);
		}
		protected void _(Events.RowSelected<SPDocumentsTotal> e)
		{
			PXUIFieldAttribute.SetVisible<SPDocumentsTotal.unappliedPayment>(OrdersTotal.Cache, e.Row, e.Row.UnappliedPayment > 0);
		}
		protected void _(Events.RowSelected<SPSOOrder> e)
		{
			var order = e?.Row;
			if (order == null)
			{
				return;
			}
			PXUIFieldAttribute.SetEnabled<SPSOOrder.selected>(e.Cache, order, order.CuryDocBal > decimal.Zero);

			bool showMultiCurrency = PXAccess.FeatureInstalled<FeaturesSet.multicurrency>();
			PXUIFieldAttribute.SetVisible<ARDocumentResult.curyOrigDocAmtWithRetainageTotal>(e.Cache, order, showMultiCurrency);
			PXUIFieldAttribute.SetVisible<ARDocumentResult.curyID>(e.Cache, order, showMultiCurrency);
		}
		public void _(Events.FieldVerifying<SPSOOrder, SPSOOrder.selected> e)
		{
			var order = e?.Row;
			if (e.NewValue.Equals(false)) return;

			if (this.SummaryFilter.Current.DocumentsSelected > 0 && order.CuryID != SummaryFilter.Current.CuryID)
				throw new PXSetPropertyException<SPSOOrder.selected>(SPMessages.UnableToPayDocument, order.RefNbr);
			if (order.CuryUnpaidBalance == Decimal.Zero)
				throw new PXSetPropertyException<SPSOOrder.selected>(SPMessages.UnableToPayDocument, order.RefNbr);
			foreach (SOAdjust adj in UnreleasedApplication
					.Select(order.OrderType, order.OrderNbr))
			{
				if (!adj.CreatedByScreenID.StartsWith("SP"))
					throw new PXSetPropertyException<SPSOOrder.selected>(SPMessages.UnableToPayDocument, order.RefNbr);
			}
		}
		#endregion
	}
#nullable restore
}

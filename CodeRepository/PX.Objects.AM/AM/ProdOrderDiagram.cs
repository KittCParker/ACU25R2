using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.GraphExtensions;
using PX.Objects.AP;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;


namespace PX.Objects.AM
{
	public class ProdOrderDiagram : PXGraph<ProdOrderDiagram>
    {
		#region Graph Extensions
		public class ProdOrderDiagramExt : AMProdOrderViewExt<ProdOrderDiagram> { public static bool IsActive() => true; }
		#endregion
		private readonly string _resourcePrefix = "R";
		private readonly string _eventPrefix = "E";

		public ProdOrderDiagram()
		{
			this.OrderTemplate.AllowDelete = this.OrderTemplate.AllowInsert = false;
			this.OperationTemplate.AllowDelete = this.OperationTemplate.AllowInsert = this.OperationTemplate.AllowUpdate = false;
			this.ProdOrdersSelected.AllowDelete = this.ProdOrdersSelected.AllowInsert = false;
		}

		public override void Clear()
		{
			base.Clear();
			this._ParentsChildren?.Clear();
			this._OrdersByID?.Clear();
			this._ProductOrder = null;
			this._OrderOpers?.Clear();
			this._OperMatls?.Clear();
		}

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(ProductionNbrAttribute))]
		[ProductionNbr(IsKey = true, Visible = true, Enabled = false)]
		[PXSelector(typeof(Search<AMProdItem.prodOrdID, Where<AMProdItem.orderType, Equal<Optional<ProdOperMatl.orderType>>>>))]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.prodOrdID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(AMOrderTypeFieldAttribute))]
		[AMOrderTypeField(IsKey = true, Visible = true, Enabled = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.orderType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(OperationCDFieldAttribute))]
		[OperationCDField(IsKey = true, DisplayName = "Operation", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.operationCD> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(WorkCenterIDFieldAttribute))]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		[WorkCenterIDField(Visibility = PXUIVisibility.Visible, Enabled = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.wcID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Operation Desc.", Visible = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.descr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXUIField(DisplayName = "Actual Labor", Enabled = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.actualLaborTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXUIField(DisplayName = "Planned Labor", Enabled = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.planLaborTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Completed Qty.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.qtyComplete> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXUIField(DisplayName = "Scrapped Qty.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.qtyScrapped> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Remaining Qty.", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.qtyRemaining> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Status", Visible = false, Visibility = PXUIVisibility.Invisible, Enabled = false)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.statusID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Outside Process", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.outsideProcess> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(POVendorAttribute))]
		[POVendor(Visible = false, Visibility = PXUIVisibility.Invisible, DescriptionField = typeof(Vendor.acctName), CacheGlobal = true, Filterable = true)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.vendorID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "PO Order Nbr.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXSelector(typeof(Search<POOrder.orderNbr, Where<POOrder.orderType, Equal<POOrderType.regularOrder>, And<POOrder.orderNbr, Equal<ProdOperMatl.pOOrderNbr>>>>))]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.pOOrderNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXUIFieldAttribute))]
		[PXUIField(DisplayName = "Shipped Qty.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		protected virtual void _(Events.CacheAttached<ProdOperMatl.shippedQuantity> e) { }
		#endregion

		#region State
		private Map<string, List<PXResult<SchedulerProductionOrder, AMSchdOper>>> _ParentsChildren;
		private Map<string, PXResult<SchedulerProductionOrder, AMSchdOper>> _OrdersByID;
		private SchedulerProductionOrder _ProductOrder;
		private Map<string, List<ProdOperMatl>> _OrderOpers;
		private Map<ProdOperMatl, List<ProdOperMatl>> _OperMatls;
		#endregion

		#region Views
		public PXFilter<ProdOrdersDiagramFilter> SelectionFilter;

		#region Order Popup and for APS actions
		public SelectFrom<AMSchdItem>
			.Where<AMSchdItem.orderType.IsEqual<ProdOrdersDiagramFilter.popupOrderType.FromCurrent>
				.And<AMSchdItem.prodOrdID.IsEqual<ProdOrdersDiagramFilter.popupProdOrdID.FromCurrent>>>
			.View.ReadOnly SchdItemPopup;

		public SelectFrom<AMProdItem>
			.Where<AMProdItem.orderType.IsEqual<ProdOrdersDiagramFilter.popupOrderType.FromCurrent>
				.And<AMProdItem.prodOrdID.IsEqual<ProdOrdersDiagramFilter.popupProdOrdID.FromCurrent>>>
			.View ProdItemPopup;
		#endregion

		#region Order Event Fieldset Container
		public SelectFrom<SchedulerProductionOrder>.View OrderTemplate;
		protected IEnumerable orderTemplate()
		{
			yield break;
		}
		#endregion

		#region Operation & Material Fieldset Containers and Popups
		public SelectFrom<ProdOperMatl>.View OperationTemplate;
		protected IEnumerable operationTemplate()
		{
			this.OperationTemplate.Cache.Clear();
			return getProdOperTemplateRecord(EventType.Operation);
		}
		public SelectFrom<ProdOperMatl>.View MaterialTemplate;
		protected IEnumerable materialTemplate()
		{
			return getProdOperTemplateRecord(EventType.Material);
		}

		/// <summary>
		/// Common method to fetch the right record for operation/material event popup
		/// </summary>
		protected virtual IEnumerable getProdOperTemplateRecord(EventType eventType) {
			ProdOrdersDiagramFilter selectionFilter = this.SelectionFilter?.Current;
			string orderType = selectionFilter?.PopupOrderType;
			string prodOrdID = selectionFilter?.PopupProdOrdID;
			int? operMatlLineID = selectionFilter?.PopupOperMatlLineID;
			string popupEventType = selectionFilter?.PopupEventType;
			if(!Enum.TryParse(popupEventType, out EventType eventTypeActual) || eventTypeActual != eventType) yield break;

			var enumerable = this.ProdOpersMatls.Select().RowCast<ProdOperMatl>()
				.Where(t => t.OrderType == orderType && t.ProdOrdID == prodOrdID && t.OperMatlLineID == operMatlLineID);
			if (!enumerable?.Any() == true) yield break;
			yield return enumerable?.First();
		}
		#endregion

		#region Resources and Events Data Members for visualization
		public SelectFrom<ProdOrderCalendarResource>.View SchedulerResources;
		public IEnumerable schedulerResources()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			delegateResult.AddRange(SchedulerResources.Cache.Cached.RowCast<ProdOrderCalendarResource>()?.OrderBy(t => t.SortOrder));
			return delegateResult;
		}

		public SelectFrom<ProdOrderCalendarEvent>.View SchedulerEvents;
		public IEnumerable schedulerEvents()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			delegateResult.AddRange(SchedulerEvents.Cache.Cached.RowCast<ProdOrderCalendarEvent>()?.OrderBy(t => t.SortOrder));
			return delegateResult;
		}
		#endregion

		#region Orders and Order filtration
		[PXFilterable]
		public SelectFrom<SchedulerProductionOrder>
			.LeftJoin<AMSchdOper>.On<AMSchdOper.orderType.IsEqual<SchedulerProductionOrder.orderType>
				.And<AMSchdOper.prodOrdID.IsEqual<SchedulerProductionOrder.prodOrdID>>
				.And<AMSchdOper.schdID.IsEqual<SchedulerProductionOrder.schdID>>>
			.Where<Brackets<Brackets<SchedulerProductionOrder.orderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
						.And<SchedulerProductionOrder.prodOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>
					.Or<Brackets<SchedulerProductionOrder.productOrderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
						.And<SchedulerProductionOrder.productOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>>>
				.And<SchedulerProductionOrder.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
			.AggregateTo<GroupBy<SchedulerProductionOrder.orderType>,
				GroupBy<SchedulerProductionOrder.prodOrdID>,
				GroupBy<SchedulerProductionOrder.schdID>,
				GroupBy<SchedulerProductionOrder.customerID>,
				Max<AMSchdOper.endDate>>
			.OrderBy<Desc<SchedulerProductionOrder.startDate>>.View ProdOrdersSelected;
		protected IEnumerable prodOrdersSelected()
		{
			var filter = this.SelectionFilter.Current;
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			var records = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
			this._OrdersByID = new Map<string, PXResult<SchedulerProductionOrder, AMSchdOper>>();
			if (filter.OrderTypeSelected != null && filter.ProdOrdIDSelected != null)
			{
				var command = this.ProdOrdersSelected.View.BqlSelect;
				var view = new PXView(this, true, command);
				(int startRow, int totalRows) = (0, 0);
				var orders = view.Select(PXView.Currents, PXView.Parameters, new object[] { }, PXView.SortColumns, PXView.Descendings,
						PXView.Filters, ref startRow, 3000, ref totalRows);
				this._ParentsChildren = new Map<string, List<PXResult<SchedulerProductionOrder, AMSchdOper>>>();
				this._ProductOrder = null;
				this.ProdOrdersSelected.Cache.Clear();
				var resultSet = new PXResultset<SchedulerProductionOrder, AMSchdOper>();
				foreach (PXResult<SchedulerProductionOrder, AMSchdOper> entry in orders)
				{
					resultSet.Add(entry);
				}
				records = this.EnumerateAndPrepareOrders(resultSet);
			}
			else
			{
				this.ProdOrdersSelected.Cache.Clear();
				ClearSchedulerCache();
			}

			delegateResult.AddRange(records);
			return delegateResult;
		}

		/// <summary>
		/// Enumerate and yield orders
		/// </summary>
		protected virtual List<PXResult<SchedulerProductionOrder, AMSchdOper>> EnumerateAndPrepareOrders(PXResultset<SchedulerProductionOrder, AMSchdOper> orders)
		{
			var records = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
			var graphExt = FindImplementation<AMProdOrderViewExt<ProdOrderDiagram>>();
			foreach (PXResult<SchedulerProductionOrder, AMSchdOper> entry in orders)
			{
				SchedulerProductionOrder order = entry;
				AMSchdOper oper = PXResult.Unwrap<AMSchdOper>(entry);

				if (order.StartDate == null) order.StartDate = order.FilterableStartDate;
				if (order.EndDate == null) order.EndDate = order.FilterableEndDate;

				if (oper?.EndDate != null)
				{
					order.EndDate = oper.EndDate;
				}
				if (order.CalcedStartDate != null)
				{
					order.StartDate = order.CalcedStartDate;
				}
				if (!order.IsChild.GetValueOrDefault())
				{
					order.ProductScheduleStatus = order.ScheduleStatus;
				}

				if (graphExt != null) {
					order.LackOfMaterials = graphExt.CalculateLackOfMaterialsSign(order); // Should be optimized. Can be evaluated in the ProdOpersMatl view delegate
					graphExt.ToggleProductionDueDateIcons(order);
				}
				

				this._OrdersByID.Add(order.Id, entry);

				if(order.ParentOrdID != null)
				{
					this._ParentsChildren.TryGetValue(order.ParentID, out var parentChildrenList);
					if(parentChildrenList == null)
					{
						parentChildrenList = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
						this._ParentsChildren.Add(order.ParentID, parentChildrenList);
					}
					this._ParentsChildren[order.ParentID].Add(entry);
				}

				if(order.ProductOrdID == null) this._ProductOrder = entry;

				records.Add(entry);
				this.ProdOrdersSelected.Cache.Hold(order);
			}
			return records;
		}
		#endregion

		#region Operations & Materials
		public SelectFrom<ProdOperMatl>
					.InnerJoin<AMProdItem>.On<ProdOperMatl.orderType.IsEqual<AMProdItem.orderType>
						.And<ProdOperMatl.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
					.Where<Brackets<AMProdItem.orderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
							.And<AMProdItem.prodOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>
						.Or<AMProdItem.productOrderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
							.And<AMProdItem.productOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>>
				.View ProdOpersMatls;

		protected IEnumerable prodOpersMatls()
		{
			var filter = this.SelectionFilter.Current;
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			if (filter.OrderTypeSelected != null && filter.ProdOrdIDSelected != null)
			{
				var view = new PXView(this, true, this.PrepareProdOpersMatlsCommand());
				(int startRow, int totalRows) = (0, 0);
				PXResultset<ProdOperMatl> matls = new PXResultset<ProdOperMatl>();
				this._OrderOpers = new Map<string, List<ProdOperMatl>>();
				this._OperMatls = new Map<ProdOperMatl, List<ProdOperMatl>>();
				foreach(PXResult<ProdOperMatl> entry in view.Select(PXView.Currents, PXView.Parameters, new object[] { }, PXView.SortColumns, PXView.Descendings,
						new PXFilterRow[] { }, ref startRow, 10000, ref totalRows))
				{
					matls.Add(entry);
				}
				var records = this.EnumerateAndPrepareOpersAndMatls(matls);
				delegateResult.AddRange(records);
			};

			CacheSchedulerData();
			return delegateResult;
		}

		/// <summary>
		/// Operations & Materials Bql Command Used In The View Delegate
		/// </summary>
		protected virtual BqlCommand PrepareProdOpersMatlsCommand()
		{
			return BqlCommand.CreateInstance(typeof(
					SelectFrom<ProdOperMatl>
					.LeftJoin<AMProdItem>.On<ProdOperMatl.orderType.IsEqual<AMProdItem.orderType>
						.And<ProdOperMatl.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
					.LeftJoin<AMProdMatl>.On<ProdOperMatl.orderType.IsEqual<AMProdMatl.orderType>
						.And<ProdOperMatl.prodOrdID.IsEqual<AMProdMatl.prodOrdID>>
						.And<ProdOperMatl.operationID.IsEqual<AMProdMatl.operationID>>>
					.LeftJoin<AMProdMatlSplit>.On<AMProdMatl.orderType.IsEqual<AMProdMatlSplit.orderType>
									.And<AMProdMatl.prodOrdID.IsEqual<AMProdMatlSplit.prodOrdID>>
									.And<AMProdMatl.operationID.IsEqual<AMProdMatlSplit.operationID>>
									.And<AMProdMatl.lineID.IsEqual<AMProdMatlSplit.lineID>>>
					.LeftJoin<AMProdItemRelated>.On<AMProdMatlSplit.aMOrderType.IsEqual<AMProdItemRelated.orderType>
						.And<AMProdMatlSplit.aMProdOrdID.IsEqual<AMProdItemRelated.prodOrdID>>>
					.LeftJoin<MRPINItemSiteProjection>.On<AMProdMatl.inventoryID.IsEqual<MRPINItemSiteProjection.inventoryID>
						.And<Brackets<AMProdMatl.siteID.IsEqual<MRPINItemSiteProjection.siteID>.And<MRPINItemSiteProjection.stkItem.IsEqual<True>>>
							.Or<MRPINItemSiteProjection.stkItem.IsEqual<False>>>
						.And<Where<AMProdMatl.subItemID.IfNullThen<int0>.IsEqual<MRPINItemSiteProjection.subItemID.IfNullThen<int0>>
							.Or<Not<FeatureInstalled<FeaturesSet.subItem>>>>>>
					.LeftJoin<POLineMatl>.On<AMProdMatlSplit.pOOrderType.IsEqual<POLineMatl.orderType>
						.And<AMProdMatlSplit.pOOrderNbr.IsEqual<POLineMatl.orderNbr>>
						.And<AMProdMatlSplit.pOLineNbr.IsEqual<POLineMatl.lineNbr>>>
					.LeftJoin<AMBomItem>.On<AMBomItem.bOMID.IsEqual<AMProdItemRelated.bomID>>
					.LeftJoin<POLine>.On<POLine.orderType.IsEqual<POOrderType.regularOrder>
						.And<ProdOperMatl.pOOrderNbr.IsEqual<POLine.orderNbr>>
						.And<ProdOperMatl.pOLineNbr.IsEqual<POLine.lineNbr>>>
					.Where<Brackets<Brackets<AMProdItem.orderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
							.And<AMProdItem.prodOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>
						.Or<AMProdItem.productOrderType.IsEqual<ProdOrdersDiagramFilter.orderTypeSelected.FromCurrent>
							.And<AMProdItem.productOrdID.IsEqual<ProdOrdersDiagramFilter.prodOrdIDSelected.FromCurrent>>>>>
					.AggregateTo<GroupBy<ProdOperMatl.orderType,
						GroupBy<ProdOperMatl.prodOrdID,
						GroupBy<ProdOperMatl.operationID,
						GroupBy<ProdOperMatl.operationCD,
						GroupBy<AMProdMatl.lineID>>>>>>
					.OrderBy<ProdOperMatl.startDate.Asc, 
						ProdOperMatl.endDate.Asc,
						ProdOperMatl.operationCD.Asc,
						AMProdMatl.sortOrder.Asc,
						AMProdMatl.lineID.Asc>
				));
		}

		/// <summary>
		/// Enumerate and yield operations and materials
		/// </summary>
		protected virtual List<ProdOperMatl> EnumerateAndPrepareOpersAndMatls(PXResultset<ProdOperMatl> operMatls)
		{
			var filter = this.SelectionFilter.Current;
			int lineId = 1;
			var records = new List<ProdOperMatl>();
			var selectedOrdersCached = this.ProdOrdersSelected.Cache.Cached.RowCast<SchedulerProductionOrder>().Select(t => t.Id).ToHashSet();
			List<AMProdMatl> prevMatlList = new List<AMProdMatl>();

			ProdOperMatl lastOper = null;
			foreach (PXResult<ProdOperMatl> entry in operMatls)
			{
				AMProdItem order = PXResult.Unwrap<AMProdItem>(entry);
				string orderId = string.Format("{0}-{1}", order.OrderType, order.ProdOrdID);
				if(!selectedOrdersCached.Contains(orderId)) continue;

				ProdOperMatl oper = entry;
				if(lastOper == null ||
					!(lastOper?.OrderType == oper?.OrderType && lastOper?.ProdOrdID == oper?.ProdOrdID && lastOper?.OperationID == oper?.OperationID))
				{
					lastOper = oper;
					oper.OperMatlLineID = lineId ++;
					oper.OperationEventCD = Messages.GetLocal(Messages.OperationResourceEventName, oper.OperationCD);
					oper.OperUOM = order.UOM;
					POLine operPoLine = PXResult.Unwrap<POLine>(entry);
					oper.POPromiseDate = operPoLine?.PromisedDate;

					var key = string.Format("{0}-{1}", order.OrderType, order.ProdOrdID);
					if (this._OrderOpers.TryGetValue(key, out var list)) list.Add(oper);
					else this._OrderOpers.Add(key, new List<ProdOperMatl>() { oper });
					this._OperMatls.Add(oper, new List<ProdOperMatl>());
					records.Add(oper);
				}

				AMProdMatl prodMatl = PXResult.Unwrap<AMProdMatl>(entry);
				AMProdMatlSplit prodMatlSplit = PXResult.Unwrap<AMProdMatlSplit>(entry);
				bool hasMaterial = prodMatl?.OrderType != null & prodMatl?.ProdOrdID != null;
				if(!hasMaterial ||
					prodMatl?.IsByproduct == true ||
					prodMatl?.StatusID?.IsIn(ProductionOrderStatus.Completed, ProductionOrderStatus.Closed, ProductionOrderStatus.Locked, ProductionOrderStatus.Cancel) == true ||
					prodMatl?.QtyRemaining == 0 ||
					prodMatlSplit?.PlanID == null) continue;
						
				POLineMatl poLineMatl = PXResult.Unwrap<POLineMatl>(entry);
				MRPINItemSiteProjection mrpItemSite = PXResult.Unwrap<MRPINItemSiteProjection>(entry);
				AMBomItem bomItem = PXResult.Unwrap<AMBomItem>(entry);
				ProdOperMatl newMatl = PXCache<ProdOperMatl>.CreateCopy(oper);
				CopyMatlToOpersMatl(prodMatl, newMatl);
				newMatl.OperMatlLineID = lineId ++;
				newMatl.MaterialCD = mrpItemSite?.InventoryCD;
				newMatl.MatlDescr = prodMatl.Descr;
				newMatl.IssuedDescr = Messages.GetLocal(Messages.MaterialIssuedPercent, CalculateMaterialIssuedPercent(prodMatl));
				newMatl.SupplyOrderType = prodMatlSplit.AMOrderType;
				newMatl.SupplyProdOrdID = prodMatlSplit.AMProdOrdID;
				newMatl.MaterialMarkFor = prodMatl.POCreate == true ? MaterialDefaultMarkFor.Purchase : prodMatl.ProdCreate == true ? MaterialDefaultMarkFor.Production : MaterialDefaultMarkFor.NoDefault;
				newMatl.MatlSubcontractSource = prodMatl.SubcontractSource;
				this.ProcessMaterialIconFlags(newMatl, mrpItemSite, bomItem?.BOMID != null);

				if ((oper.LackOfMaterials == null || oper.LackOfMaterials == false) && prodMatl.IsStockItem.GetValueOrDefault() && !prodMatl.IsByproduct.GetValueOrDefault() && prodMatl.SubcontractSource != AMSubcontractSource.VendorSupplied)
				{
					var multiplier = order?.Function == OrderTypeFunction.Disassemble ? -1 : 1;
					var uomConversion = prodMatl.BaseTotalQtyRequired.GetValueOrDefault() == 0m
						? 1m
						: prodMatl.TotalQtyRequired.GetValueOrDefault() / prodMatl.BaseTotalQtyRequired.GetValueOrDefault();
					decimal? qtyRemaining = prodMatl.QtyRemaining.GetValueOrDefault() * multiplier;
					decimal qtyOnHand = (mrpItemSite?.QtyOnHand ?? 0m) * uomConversion;
					var previousQty = prevMatlList
										.Where(matl => matl.OrderType == prodMatl.OrderType && matl.ProdOrdID == prodMatl.ProdOrdID && matl.OperationID == prodMatl.OperationID
											&& matl.InventoryID == prodMatl.InventoryID && matl.SiteID == prodMatl.SiteID && (matl.SubItemID == prodMatl.SubItemID || !PXAccess.FeatureInstalled<FeaturesSet.subItem>()))
										.Sum(matl => matl.Qty.GetValueOrDefault());
					var adjustedQtyOnHand = Math.Max(qtyOnHand - previousQty, 0m);
					if (adjustedQtyOnHand < qtyRemaining.GetValueOrDefault() && qtyRemaining.GetValueOrDefault() > 0)
					{
						oper.LackOfMaterials = true;
					}
				}

				prevMatlList.Add(prodMatl);

				bool hasPOOrder = poLineMatl?.OrderNbr != null && poLineMatl?.OrderType != null;
				DateTime endDate = oper.StartDate.GetValueOrDefault();
				DateTime startDate = endDate;
				int leadTime = 0;
				newMatl.IsMatlPOLinked = hasPOOrder;
				if (hasPOOrder)
				{
					if (poLineMatl.OrderDate != null) startDate = poLineMatl.OrderDate.GetValueOrDefault();
					if (poLineMatl.PromisedDate != null) endDate = poLineMatl.PromisedDate.GetValueOrDefault();
						
					newMatl.ReceivedDescr = Messages.GetLocal(Messages.MaterialReceivedPercent, CalculateMaterialReceivedPercent(poLineMatl, prodMatlSplit));
					newMatl.MatlPOOrderNbr = poLineMatl.OrderNbr;
					newMatl.MatlPOPromiseDate = poLineMatl.PromisedDate;
					newMatl.MatlPOVendorID = poLineMatl.VendorID;
					newMatl.MatlPOLineDescr = poLineMatl.TranDesc;
					newMatl.MatlPOUOM = poLineMatl.UOM;
					newMatl.MatlPOOrderQty = poLineMatl.OrderQty;
					newMatl.MatlPOOpenQty = poLineMatl.OpenQty;
				}
				else
				{
					leadTime = this.CalculateMaterialLeadTime(mrpItemSite);
					if (startDate != DateTime.MinValue) startDate = startDate.AddDays(-1 * leadTime);
				}

				newMatl.MaterialScheduledStart = startDate;
				newMatl.MaterialScheduledEnd = endDate;
				if(lastOper != null) this._OperMatls[lastOper].Add(newMatl);
				if(filter?.DisplayMatlRemaining.GetValueOrDefault(true) == true
					&& newMatl?.SupplyOrderType == null && newMatl?.SupplyProdOrdID == null) records.Add(newMatl);
			}

			return records;
		}

		/// <summary>
		///  Copy Material to <see cref="ProdOperMatl"/>
		/// </summary>
		protected virtual void CopyMatlToOpersMatl(AMProdMatl matl, ProdOperMatl newMatl)
		{
			newMatl.MaterialID = matl.InventoryID;
			newMatl.MaterialScheduledStart = newMatl.StartDate;
			newMatl.MaterialScheduledEnd = newMatl.EndDate;
			newMatl.RequiredMaterialQty = matl.QtyReq;
			newMatl.IssuedMaterialQty = matl.QtyActual;
			newMatl.RemainingMaterialQty = matl.QtyRemaining;
			newMatl.MaterialUOM = matl.UOM;
			newMatl.MaterialType = matl.MaterialType;
			newMatl.MaterialSiteID = matl.SiteID;
			newMatl.MaterialLocationID = matl.LocationID;
			newMatl.ActualLabor = null;
			newMatl.ActualLaborTime = null;
			newMatl.ActualLaborTimeRaw = null;
			newMatl.PlanLabor = null;
			newMatl.PlanLaborTime = null;
			newMatl.PlanLaborTimeRaw = null;
			newMatl.VarianceLabor = null;
			newMatl.QtytoProd = null;
			newMatl.BaseQtytoProd = null;
			newMatl.BaseQtyComplete = null;
			newMatl.QtyComplete = null;
			newMatl.ScrapAction = null;
			newMatl.ScrapAmount	= null;
			newMatl.BaseQtyRemaining = null;
			newMatl.QtyRemaining = null;
			newMatl.QtyScrapped = null;
			newMatl.BaseQtyScrapped = null;
		}

		/// <summary>
		/// Calculate Lead Time for Material
		/// </summary>
		protected virtual int CalculateMaterialLeadTime(MRPINItemSiteProjection mRPINItemSite)
		{
			bool isStkItem = mRPINItemSite?.StkItem ?? false;
			string replSource = mRPINItemSite?.ReplenishmentSource ?? INReplenishmentSource.None;

			if(!isStkItem) replSource = INReplenishmentSource.Purchased;

			switch(replSource)
			{
				case INReplenishmentSource.Manufactured:
					return Math.Max(mRPINItemSite?.SiteAMMFGLeadTime ?? 0, 1);
				case INReplenishmentSource.Transfer:
					int transferLeadTime = (int) mRPINItemSite?.AMTransferLeadTime.GetValueOrDefault();
					return Math.Max(transferLeadTime, 1);
				default:
					var leadTime = mRPINItemSite?.VendorVLeadTime.GetValueOrDefault() + mRPINItemSite?.AddLeadTimeDays.GetValueOrDefault();
					return Math.Max(leadTime.GetValueOrDefault(), 1);
			}
		}

		/// <summary>
		/// Calculate Material Issued %
		/// </summary>
		protected virtual int CalculateMaterialIssuedPercent(AMProdMatl prodMatl)
		{
			int issuedPercent = (int) (prodMatl.TotalQtyRequired != 0 ? Math.Ceiling(prodMatl.BaseQtyActual.GetValueOrDefault() / prodMatl.TotalQtyRequired.GetValueOrDefault() * 100) : 0);
			return issuedPercent;
		}

		/// <summary>
		/// Calculate Material Received %
		/// </summary>
		protected virtual int CalculateMaterialReceivedPercent(POLineMatl poLineMatl, AMProdMatlSplit prodMatlSplit)
		{
			int receivedPercent = (int) (poLineMatl.BaseOrderQty != 0 ? Math.Ceiling(prodMatlSplit.BaseQtyReceived.GetValueOrDefault() / poLineMatl.BaseOrderQty.GetValueOrDefault() * 100) : 0);
			return receivedPercent;
		}

		/// <summary>
		/// Determine Material Icon
		/// </summary>
		protected virtual void ProcessMaterialIconFlags(ProdOperMatl matl, MRPINItemSiteProjection itemSiteProjection, bool matlHasBom)
		{
			if(matl == null) return;

			matl.IsMatlRegularNS = false;
			matl.IsMatlRegularStockWBom = false;
			matl.IsMatlRegularStockWOBom = false;
			matl.IsMatlSubCNS = false;
			matl.IsMatlSubCWBomMFG = false;
			matl.IsMatlSubCWOBomMFG = false;
			if(itemSiteProjection?.StkItem != true)
			{
				switch (matl?.MaterialType)
				{
					case AMMaterialType.Subcontract:
						matl.IsMatlSubCNS = true;
						break;
					default: // Regular
						matl.IsMatlRegularNS = true;
						break;
				}
			}
			else
			{
				switch (matl?.MaterialType)
				{
					case AMMaterialType.Subcontract:
						if(matlHasBom) matl.IsMatlSubCWBomMFG = true;
						else matl.IsMatlSubCWOBomMFG = true;
						break;
					default: // Regular
						if(matlHasBom) matl.IsMatlRegularStockWBom = true;
						else matl.IsMatlRegularStockWOBom = true;
						break;
				}
			}
		}
		#endregion
		#endregion

		#region Scheduler Cache
		/// <summary>
		/// Scheduler Cach Base - Caches Resources & Events in an order
		/// </summary>
		protected virtual void CacheSchedulerData()
		{
			ClearSchedulerCache();
			SchedulerProductionOrder productOrdId = this.ProdOrdersSelected.Cache.Cached.RowCast<SchedulerProductionOrder>().Where(t => t.ProductOrdID == null).FirstOrDefault();
			CacheSchedulerDataRecursively(productOrdId?.Id, 0);
			this.SchedulerResources.Cache.IsDirty = false;
			this.SchedulerEvents.Cache.IsDirty = false;
		}

		/// <summary>
		/// Scheduler Cach Recursive - Caches Resources & Events in an order
		/// </summary>
		private SchedulerCacheProcessReturn CacheSchedulerDataRecursively(string id, int sortOrder)
		{
			if(this._OrdersByID == null) return null;
			this._OrdersByID.TryGetValue(id, out var order);
			if(order == null) return null;
			SchedulerProductionOrder schdOrder = order;
			DateTime? minEventStart = schdOrder.StartDate;
			DateTime? maxEventEnd = schdOrder.EndDate;

			List<PXResult<SchedulerProductionOrder, AMSchdOper>> children = null;
			if(this._ParentsChildren != null) this._ParentsChildren.TryGetValue(id, out children);

			bool hasParent = schdOrder.ParentOrdID != null;
			string parentResourceId = null;
			ProdOperMatl parentOper = null;
			if(hasParent)
			{
				var orderOpers = this._OrderOpers[schdOrder.ParentID] ?? new List<ProdOperMatl>();
				parentOper = orderOpers.OrderBy(t => t.OperMatlLineID).FirstOrAny(t => t.OperationID == schdOrder.ParentOrdOperID, null);
				if(parentOper != null)
					parentResourceId = this.ConstructEventOrResourceID(this._resourcePrefix, EventType.Operation.ToString(), parentOper.OrderType, parentOper.ProdOrdID, parentOper.OperationID, parentOper.OperMatlLineID);
			}

			var orderResource = ConstructSchedulerResource(ResourceType.Order,
				schdOrder.Id,
				parentResourceId,
				schdOrder.OrderType, schdOrder.ProdOrdID,
				WorkbenchTreeIcons.ProdOrder);
			sortOrder++;
			orderResource.SortOrder = sortOrder;
			this.SchedulerResources.Cache.Hold(orderResource);
			var orderEvent = ConstructSchedulerOrderEvent(orderResource, schdOrder, parentOper);
			orderEvent.SortOrder = sortOrder;
			this.SchedulerEvents.Cache.Hold(orderEvent);

			this._OrderOpers.TryGetValue(schdOrder.Id, out var opersList);
			opersList = opersList ?? new List<ProdOperMatl>();
			foreach(ProdOperMatl oper in opersList
				.OrderByDescending(t => t.EndDate)
				.ThenByDescending(t => t.StartDate)
				.ThenByDescending(t => t.OperationID))
			{
				var operResource = ConstructSchedulerResource(ResourceType.Operation,
					Messages.GetLocal(Messages.OperationResourceEventName, oper.OperationCD).ToUpper(),
					this.ConstructEventOrResourceID(this._resourcePrefix, ResourceType.Order.ToString(), oper.OrderType, oper.ProdOrdID),
					oper.OrderType, oper.ProdOrdID,
					this.GetResourceEventIconUrl(oper),
					oper.OperationID, oper.OperMatlLineID);
				operResource.OperMatlLineID = oper.OperMatlLineID;
				var operEvent = ConstructSchedulerOperMatlEvent(EventType.Operation, operResource, oper);
				sortOrder++;
				operEvent.SortOrder = sortOrder;
				operResource.SortOrder = sortOrder;
				this.SchedulerResources.Cache.Hold(operResource);
				this.SchedulerEvents.Cache.Hold(operEvent);

				this._OperMatls.TryGetValue(oper, out var matlsList);
				matlsList = matlsList ?? new List<ProdOperMatl>();

				minEventStart = minEventStart > operEvent.StartDate ? operEvent.StartDate : minEventStart;
				maxEventEnd = maxEventEnd < operEvent.EndDate ? operEvent.EndDate : maxEventEnd;

				var matls1 = new List<ProdOperMatl>(matlsList);
				cacheMaterials(matls1
					.Where(t => t.SupplyOrderType == null && t.SupplyProdOrdID == null)
					.OrderByDescending(t => t.MaterialScheduledEnd).ThenByDescending(t => t.MaterialScheduledStart));
				var matls2 = new List<ProdOperMatl>(matlsList);
				cacheMaterials(matls2
					.Where(t => t.SupplyOrderType != null && t.SupplyProdOrdID != null)
					.OrderByDescending(t => t.MaterialScheduledEnd).ThenByDescending(t => t.MaterialScheduledStart));

				void cacheMaterials(IEnumerable<ProdOperMatl> matls) {
					foreach(ProdOperMatl matl in matls)
					{
						string supplyOrderType = matl.SupplyOrderType;
						string supplyProdOrdID = matl.SupplyProdOrdID;
						if(supplyOrderType == null && supplyProdOrdID == null 
							&& this.SelectionFilter?.Current?.DisplayMatlRemaining.GetValueOrDefault(true) == true)
						{
							var matlResource = ConstructSchedulerResource(ResourceType.Material,
								matl.MaterialCD,
								this.ConstructEventOrResourceID(this._resourcePrefix, ResourceType.Operation.ToString(), 
									oper.OrderType, 
									oper.ProdOrdID, 
									oper.OperationID, 
									oper.OperMatlLineID),
								matl.OrderType, matl.ProdOrdID,
								this.GetResourceEventIconUrl(matl), matl.OperationID, matl.OperMatlLineID);
							matlResource.OperMatlLineID = matl.OperMatlLineID;
							var matlEvent = ConstructSchedulerOperMatlEvent(EventType.Material, matlResource, matl);
							sortOrder++;						
							matlResource.SortOrder = sortOrder;
							matlEvent.SortOrder = sortOrder;
							this.SchedulerResources.Cache.Hold(matlResource);
							this.SchedulerEvents.Cache.Hold(matlEvent);
							
							minEventStart = minEventStart > matlEvent.StartDate ? matlEvent.StartDate : minEventStart;
							maxEventEnd = maxEventEnd < matlEvent.EndDate ? matlEvent.EndDate : maxEventEnd;
						}
						
						if(supplyOrderType != null && supplyProdOrdID != null
							&& children != null
							&& this._OrdersByID.TryGetValue(string.Format("{0}-{1}", supplyOrderType, supplyProdOrdID), out var entry))
						{
							var supplyOrderEntrys = children.Where(t => t == entry);
							if(!supplyOrderEntrys.Any()) continue;

							var supplyOrderEntry = supplyOrderEntrys.First();
							var supplyOrder = (SchedulerProductionOrder) supplyOrderEntry;
							sortOrder++;
							var returnObj = CacheSchedulerDataRecursively(supplyOrder.Id, sortOrder);
							minEventStart = minEventStart > returnObj.StartDate ? returnObj.StartDate : minEventStart;
							maxEventEnd = maxEventEnd < returnObj.EndDate ? returnObj.EndDate : maxEventEnd;
							sortOrder = returnObj.SortOrderHead;
						}
					}		
				}
			}				

			orderEvent.StartDate = minEventStart;
			orderEvent.EndDate = maxEventEnd;
			orderEvent = (ProdOrderCalendarEvent) this.SchedulerEvents.Cache.Update(orderEvent);
			this.SchedulerEvents.Cache.SetStatus(orderEvent, PXEntryStatus.Held);

			return new SchedulerCacheProcessReturn() { StartDate = minEventStart, EndDate = maxEventEnd, SortOrderHead = sortOrder };
		}

		/// <summary>
		/// Clear Scheduler Cache - Clears Resources & Events
		/// </summary>
		protected virtual void ClearSchedulerCache()
		{
			this.SchedulerResources.Cache.Clear();
			this.SchedulerEvents.Cache.Clear();
		}

		/// <summary>
		/// Builds Scheduler Resource Object
		/// </summary>
		protected virtual ProdOrderCalendarResource ConstructSchedulerResource(ResourceType resourceType, string name, string? parentId, string orderType, string prodOrdID, string icon, params object[] keys)
		{
			var resource = new ProdOrderCalendarResource()
			{
				ID = this.ConstructEventOrResourceID(this._resourcePrefix, resourceType.ToString(), orderType, prodOrdID, keys),
				Name = name,
				ParentID = parentId,
				ResourceType = resourceType.ToString(),
				OrderType = orderType,
				ProdOrdID = prodOrdID,
				Icon = icon
			};
			return resource;
		}

		/// <summary>
		/// Builds Scheduler Event Object
		/// </summary>
		protected virtual ProdOrderCalendarEvent ConstructSchedulerOrderEvent(ProdOrderCalendarResource resource, SchedulerProductionOrder order, ProdOperMatl parentOper)
		{
			var eventType = EventType.Order.ToString();
			var eventObj = new ProdOrderCalendarEvent()
			{
				ID = this.ConstructEventOrResourceID(this._eventPrefix, eventType, order.OrderType, order.ProdOrdID),
				ResourceID = resource.ID,
				EventType = eventType,
				StartDate = order.StartDate,
				EndDate = order.EndDate,
				ToEventID = parentOper != null? this.ConstructEventOrResourceID(this._eventPrefix, EventType.Operation.ToString(), parentOper.OrderType, parentOper.ProdOrdID, parentOper.OperationID, parentOper.OperMatlLineID) : null,
				OrderType = order.OrderType,
				ProdOrdID = order.ProdOrdID
			};
			return eventObj;
		}

		/// <summary>
		/// Builds Scheduler Event for Operations/Materials
		/// </summary>
		protected virtual ProdOrderCalendarEvent ConstructSchedulerOperMatlEvent(EventType eventType, ProdOrderCalendarResource resource, ProdOperMatl operMatl)
		{
			string toEvent = null;
			DateTime? start = operMatl.StartDate;
			DateTime? end = operMatl.EndDate;
			bool isMaterial = operMatl.MaterialID != null;
			if(isMaterial)
			{
				start = operMatl.MaterialScheduledStart;
				end = operMatl.MaterialScheduledEnd;
				var opersList = this._OrderOpers[string.Format("{0}-{1}", operMatl.OrderType, operMatl.ProdOrdID)] ?? new List<ProdOperMatl>();
				ProdOperMatl oper = opersList.OrderBy(t => t.OperMatlLineID).FirstOrAny(t => t.OperationID == operMatl.OperationID, operMatl);
				toEvent = this.ConstructEventOrResourceID(this._eventPrefix, EventType.Operation.ToString(), oper.OrderType, oper.ProdOrdID, oper.OperationID, oper.OperMatlLineID);
			}

			var eventObj = new ProdOrderCalendarEvent()
			{
				ID = this.ConstructEventOrResourceID(this._eventPrefix, eventType.ToString(), operMatl.OrderType, operMatl.ProdOrdID, operMatl.OperationID, operMatl.OperMatlLineID),
				ResourceID = resource.ID,
				EventType = eventType.ToString(),
				StartDate = start,
				EndDate = end,
				ToEventID = toEvent,
				OrderType = operMatl.OrderType,
				ProdOrdID = operMatl.ProdOrdID,
				OperMatlLineID = operMatl.OperMatlLineID
			};
			return eventObj;
		}

		/// <summary>
		/// Builds Event/Resource unique ID with keys
		/// </summary>
		protected virtual string ConstructEventOrResourceID(string prefix, string entityType, string orderType, string prodOrdID, params object[] keys)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(prefix);
			stringBuilder.Append("_");
			stringBuilder.Append(entityType);
			stringBuilder.Append("_");
			stringBuilder.Append(orderType);
			stringBuilder.Append("_");
			stringBuilder.Append(prodOrdID);
			stringBuilder.Append("_");
			int i = 0;
			foreach(object key in keys)
			{
				stringBuilder.Append(key);
				if (i < keys.Length - 1) stringBuilder.Append("_");
				i++;
			}
			return stringBuilder.ToString();
		}

		/// <summary>
		/// Determine the type of icon representing operation/material resources/events
		/// </summary>
		protected virtual string GetResourceEventIconUrl(ProdOperMatl prodOperMatl)
		{
			bool isMatl = prodOperMatl?.MaterialID != null;
			if (!isMatl)
			{
				return prodOperMatl?.OutsideProcess == true ? WorkbenchTreeIcons.Operation.OutsideProcess : WorkbenchTreeIcons.Operation.Standard;
			}
			bool?[] iconFlags =  { prodOperMatl?.IsMatlRegularNS,
				prodOperMatl?.IsMatlRegularStockWBom,
				prodOperMatl?.IsMatlRegularStockWOBom,
				prodOperMatl?.IsMatlSubCNS,
				prodOperMatl?.IsMatlSubCWBomMFG,
				prodOperMatl?.IsMatlSubCWOBomMFG };
			int indexOfTrue = iconFlags.FindIndex(t => t == true);
			switch (indexOfTrue)
			{
				case 0:
					return WorkbenchTreeIcons.Material.NonStockRegular;
				case 1:
					return WorkbenchTreeIcons.Material.StockRegularBOM;
				case 2:
					return WorkbenchTreeIcons.Material.StockRegularNoBOM;
				case 3:
					return WorkbenchTreeIcons.Material.NonStockSubcontract;
				case 4:
					return WorkbenchTreeIcons.Material.StockSubcontractBOM;
				case 5:
					return WorkbenchTreeIcons.Material.StockSubcontractNoBOM;
				default:
					return "";
			}
		}
		#endregion

		#region Actions
		public PXAction<ProdOrdersDiagramFilter>  RedirectPO;
		
		[PXButton]
		[PXUIField(Visible = false)]
		protected virtual IEnumerable redirectPO(PXAdapter adapter)
		{
			var filter = (ProdOrdersDiagramFilter) adapter.Get()?.FirstOrDefault_();
			string poNbr = filter.ActiveMatlPOOrderNbr;
			if(filter.ActiveMatlPOOrderNbr == null){
				var activeLine = (ProdOperMatl) this.ProdOpersMatls.Cache.Current;
				poNbr = activeLine?.MatlPOOrderNbr;
			}

			if(poNbr == null) return adapter.Get();

			var poGraph = PXGraph.CreateInstance<POOrderEntry>();
			var poOrder = POOrder.PK.Find(poGraph, POOrderType.RegularOrder, poNbr);
			PXRedirectHelper.TryRedirect(poGraph, poOrder, PXRedirectHelper.WindowMode.NewWindow);
			return adapter.Get();
		}

		public PXAction<AMProdItem>  SaveOrder;

		[PXUIField(DisplayName = ActionsMessages.Save, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXSaveButton]
		protected virtual IEnumerable saveOrder(PXAdapter adapter)
		{
			var prodItem = this.ProdItemPopup.Current;
			if(prodItem == null) return adapter.Get();

			PXLongOperation.StartOperation(this, delegate ()
			{
				var prodMaint = CreateInstance<ProdMaint>();
				prodMaint.ProdMaintRecords.Update(prodItem);
				prodMaint.Save.Press();
			});
			
			return adapter.Get();
		}

		#region APS
		public PXAction<AMProdItem>  ScheduleOrder;

		[PXButton()]
		[PXUIField(DisplayName = Messages.Schedule, FieldClass = Features.ADVANCEDPLANNINGFIELDCLASS)]
		protected virtual IEnumerable scheduleOrder(PXAdapter adapter)
		{
			var schdItem = this.SchdItemPopup.SelectSingle();
			this.CalendarProcessList(new List<AMSchdItem>() { schdItem }, APSRoughCutProcessActions.Schedule);
			return adapter.Get();
		}

		public PXAction<AMProdItem>  FirmOrder;

		[PXButton(DynamicText = true)]
		[PXUIField(DisplayName = Messages.Firm, FieldClass = Features.ADVANCEDPLANNINGFIELDCLASS)]
		protected virtual IEnumerable firmOrder(PXAdapter adapter)
		{
			var prodItem = this.ProdItemPopup.SelectSingle();
			if(prodItem == null || prodItem.ScheduleStatus == ProductionScheduleStatus.Unscheduled) return adapter.Get();

			var actionType = prodItem.FirmSchedule == true ? APSRoughCutProcessActions.UndoFirm : APSRoughCutProcessActions.Firm;
			var schdItem = this.SchdItemPopup.SelectSingle();
			this.CalendarProcessList(new List<AMSchdItem>() { schdItem }, actionType);
			return adapter.Get();
		}

		protected void CalendarProcessList(List<AMSchdItem> selectedOrders, string roughCutProcessAction)
		{
			if (selectedOrders == null || selectedOrders.Count == 0)
			{
				return;
			}			

			PXLongOperation.StartOperation(this, delegate ()
			{
				APSRoughCutProcess.ProcessSchedule(selectedOrders, new APSRoughCutProcessFilter { ReleaseOrders = false, ProcessAction = roughCutProcessAction }, false);
			});
		}
		#endregion

		public PXAction<ProdOrdersDiagramFilter> selectOrder;

		[PXButton]
		[PXUIField(Visible = false)]
		public virtual IEnumerable SelectOrder(PXAdapter adapter)
        {
            if (this.SelectionFilter.AskExt() == WebDialogResult.OK)
            {
				var curFilter = this.SelectionFilter.Current;
				if(curFilter != null &&
					!(curFilter?.OrderType == curFilter?.OrderTypeSelected
					&& curFilter?.ProdOrdID == curFilter?.ProdOrdIDSelected))
				{
					SelectionFilter.SetValueExt<ProdOrdersDiagramFilter.orderTypeSelected>(curFilter, curFilter?.OrderType);
					SelectionFilter.SetValueExt<ProdOrdersDiagramFilter.prodOrdIDSelected>(curFilter, curFilter?.ProdOrdID);

					this.ProdOrdersSelected.Select();
				}
            }
            return adapter.Get();
        }

		public PXAction<SchedulerProductionOrder> processPopup;

		[PXButton(CommitChanges = false, IsDirty = false)]
		[PXUIField(Visible = false)]
		public virtual IEnumerable ProcessPopup(PXAdapter adapter)
        {
			ProdOrdersDiagramFilter selectionFilter = this.SelectionFilter?.Current;
			string eventType = selectionFilter?.PopupEventType;
			if(!Enum.TryParse(eventType, out EventType eventTypeActual)) return adapter.Get();

			Func<WebDialogResult> openPopup = null;
			switch (eventTypeActual)
			{
				case EventType.Order:
					openPopup = () => this.ProdItemPopup.AskExt();
					break;
				case EventType.Operation:
					openPopup = () => this.OperationTemplate.AskExt();
					break;
				case EventType.Material:
					openPopup = () => this.MaterialTemplate.AskExt();
					break;
				default:
					return adapter.Get();
			}
	
			try
			{
				if(openPopup != null && openPopup() != null) { }
			}
			finally
			{
				this.SelectionFilter.Cache.IsDirty = false; // Triggering this action somehow makes the filter cache dirty
			}
            return adapter.Get();
        }

		/// <summary>
		/// Redirect to Production Order View Screen for a given production order
		/// </summary>
		public static void RedirectTo(AMProdItem order)
		{
			var graph = CreateInstance<ProdOrderDiagram>();
			var orderType = order?.ProductOrdID != null ? order?.ProductOrderType : order?.OrderType;
			var prodOrdID = order?.ProductOrdID != null ? order?.ProductOrdID : order?.ProdOrdID;
			graph.SelectionFilter.Current = new ProdOrdersDiagramFilter()
			{
				OrderTypeSelected = orderType,
				ProdOrdIDSelected = prodOrdID
			};
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
		}
		#endregion

		#region Events
		protected virtual void _(Events.FieldUpdated<ProdOrdersDiagramFilter.orderType> e)
		{
			e.Cache.SetValueExt<ProdOrdersDiagramFilter.prodOrdID>(e.Row, null);
		}

		protected virtual void _(Events.RowSelected<AMProdItem> e)
		{
			var currentOpenedOrder = (AMProdItem)this.ProdItemPopup.View.SelectSingle();
			PXUIFieldAttribute.SetEnabled(this.ProdItemPopup.View.Cache, null, false);

			var cacheRight = PXAccess.Provider.GetRights(ProdOrdersSelected.Cache);
			var readOnly = cacheRight != PXCacheRights.Delete && cacheRight != PXCacheRights.Insert || currentOpenedOrder?.IsOpen == true;
			var editableOrder = currentOpenedOrder?.Released == false || currentOpenedOrder?.Hold == true || ((IsImport || IsContractBasedAPI)
				&& currentOpenedOrder?.Released == true && currentOpenedOrder?.Completed == false && currentOpenedOrder?.Canceled == false);
            var firmSchedule = currentOpenedOrder?.FirmSchedule == true;
			var userDates = currentOpenedOrder?.SchedulingMethod == ScheduleMethod.UserDates;
			PXUIFieldAttribute.SetEnabled<AMProdItem.constDate>(this.ProdItemPopup.View.Cache, null, !userDates && editableOrder && !firmSchedule && !readOnly);
			PXUIFieldAttribute.SetEnabled<AMProdItem.schPriority>(this.ProdItemPopup.View.Cache, null, editableOrder && !readOnly);
			PXUIFieldAttribute.SetEnabled<AMProdItem.schedulingMethod>(this.ProdItemPopup.View.Cache, null, editableOrder && !firmSchedule && !readOnly);

			if(currentOpenedOrder != null)
			{
				bool schedulable = !PX.Common.EnumerableExtensions.IsIn(true, currentOpenedOrder.LastOperationID == null, currentOpenedOrder.Canceled, currentOpenedOrder.Completed, currentOpenedOrder.Locked, currentOpenedOrder.Closed);
				bool firmable = !PX.Common.EnumerableExtensions.IsIn(true, currentOpenedOrder.Canceled, currentOpenedOrder.Completed, currentOpenedOrder.Locked, currentOpenedOrder.Closed);
				bool isFirmed = currentOpenedOrder.FirmSchedule.GetValueOrDefault();
				bool isScheduled = currentOpenedOrder.ScheduleStatus == ProductionScheduleStatus.Scheduled;
				bool canSchedule = schedulable && !isFirmed;
				this.SaveOrder.SetEnabled(this.ProdItemPopup.Cache.IsDirty);
				this.ScheduleOrder.SetEnabled(canSchedule);
				this.FirmOrder.SetEnabled(firmable && (isScheduled || isFirmed));
				this.FirmOrder.SetCaption(isFirmed? Messages.UndoFirm:Messages.Firm);
				bool isFeatureEnabled = Features.AdvancedPlanningEnabled();
				this.ScheduleOrder.SetVisible(isFeatureEnabled);
				this.FirmOrder.SetVisible(isFeatureEnabled);
			}
		}
		protected virtual void _(Events.RowSelected<ProdOperMatl> e)
		{
			PXUIFieldAttribute.SetEnabled(this.OperationTemplate.View.Cache, null, false);
			PXUIFieldAttribute.SetEnabled(this.MaterialTemplate.View.Cache, null, false);
			this.MaterialTemplate.View.Cache.AdjustUI()
				.For<ProdOperMatl.materialUOM>(t => { t.Visible = true; t.Visibility = PXUIVisibility.Visible; })
					.SameFor<ProdOperMatl.materialType>()
					.SameFor<ProdOperMatl.materialMarkFor>()
					.SameFor<ProdOperMatl.matlSubcontractSource>()
					.SameFor<ProdOperMatl.matlPOLineDescr>()
					.SameFor<ProdOperMatl.matlPOUOM>()
					.SameFor<ProdOperMatl.matlPOVendorID>()
					.SameFor<ProdOperMatl.matlPOOrderQty>()
					.SameFor<ProdOperMatl.matlPOOpenQty>()
					.SameFor<ProdOperMatl.matlPOPromiseDate>()
					.SameFor<ProdOperMatl.materialSiteID>()
					.SameFor<ProdOperMatl.materialLocationID>()
					.SameFor<ProdOperMatl.matlDescr>()
				.For<ProdOperMatl.matlPOOrderNbr>(t => { t.Visible = true; t.DisplayName = "PO Nbr."; t.Visibility = PXUIVisibility.SelectorVisible; })
				.For<ProdOperMatl.materialID>(t => t.DisplayName = "Inventory ID")
				.For<ProdOperMatl.materialScheduledStart>(t => t.DisplayName = "Scheduled Start")
				.For<ProdOperMatl.materialScheduledEnd>(t => t.DisplayName = "Scheduled End");

			this.OperationTemplate.View.Cache.AdjustUI()
				.For<ProdOperMatl.operUOM>(t => { t.Visible = true; t.Visibility = PXUIVisibility.Visible; })
					.SameFor<ProdOperMatl.pOOrderNbr>()
					.SameFor<ProdOperMatl.vendorID>()
					.SameFor<ProdOperMatl.shippedQuantity>()
					.SameFor<ProdOperMatl.descr>()
					.SameFor<ProdOperMatl.statusID>()
					.SameFor<ProdOperMatl.pOPromiseDate>()
					.SameFor<ProdOperMatl.shipRemainingQty>()
					.SameFor<ProdOperMatl.atVendorQuantity>();
		}
		#endregion
	}

	[PXHidden]
	public class ProdOrdersDiagramFilter : PXBqlTable, IBqlTable
	{
		#region OrderType
		[PXDefault(typeof(orderTypeSelected.FromCurrent.IfNullThen<AMPSetup.defaultOrderType.FromCurrent>))]
        [PXString]
		[PXUIField(DisplayName = "Order Type")]
        [AMOrderTypeSelector]
		[PXRestrictor(typeof(Where<AMOrderType.function, In3<OrderTypeFunction.regular, OrderTypeFunction.disassemble>>), Messages.IncorrectOrderTypeFunction)]
		public virtual string OrderType { get; set; }

		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		#endregion
		#region ProdOrdID
		[PXDefault(typeof(prodOrdIDSelected.FromCurrent))]
		[PXString]
    	[PXUIField(DisplayName = "Production Nbr.")]
		[PXSelector(typeof(SearchFor<AMProdItem.prodOrdID>
			.In<SelectFrom<AMProdItem>
				.Where<AMProdItem.productOrdID.IsNull
					.And<AMProdItem.function.IsIn<OrderTypeFunction.regular, OrderTypeFunction.disassemble>>
					.And<AMProdItem.hold.IsEqual<True>
						.Or<AMProdItem.statusID.IsIn<ProductionOrderStatus.planned, ProductionOrderStatus.released, ProductionOrderStatus.inProcess>>>
					.And<AMProdItem.orderType.IsEqual<ProdOrdersDiagramFilter.orderType.FromCurrent>>>
				.OrderBy<AMProdItem.prodOrdID.Desc>>))]
		public virtual string ProdOrdID { get; set; }

		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion
		#region OrderTypeSelected
		[PXString]
		public virtual String OrderTypeSelected { get; set; }

		public abstract class orderTypeSelected : PX.Data.BQL.BqlString.Field<orderTypeSelected> { }

		#endregion
		#region ProdOrdIDSelected
		[PXString]
		public virtual String ProdOrdIDSelected { get; set; }

		public abstract class prodOrdIDSelected : PX.Data.BQL.BqlString.Field<prodOrdIDSelected> { }
		#endregion
		#region PeriodKind
		[PXInt]
		public virtual int? PeriodKind { get; set; }
		public abstract class periodKind : PX.Data.BQL.BqlInt.Field<periodKind> { }
		#endregion
		#region DisplayMatlRemaining
		public abstract class displayMatlRemaining : BqlBool.Field<displayMatlRemaining> { }

		[PXBool]
		[PXUnboundDefault(true)]
		[PXUIField(DisplayName = "Display Remaining Materials")]
		public virtual bool? DisplayMatlRemaining { get; set; }
		#endregion
		#region PopupOrderType
		[PXString]
		public virtual string PopupOrderType { get; set; }

		public abstract class popupOrderType : PX.Data.BQL.BqlString.Field<popupOrderType> { }
		#endregion
		#region PopupProdOrdID
		[PXString]
		public virtual string PopupProdOrdID { get; set; }

		public abstract class popupProdOrdID : PX.Data.BQL.BqlString.Field<popupProdOrdID> { }
		#endregion
		#region PopupOperMatlLineID
		[PXInt]
		public virtual int? PopupOperMatlLineID { get; set; }

		public abstract class popupOperMatlLineID : PX.Data.BQL.BqlInt.Field<popupOperMatlLineID> { }
		#endregion
		#region PopupEventType
		[PXString]
		public virtual string? PopupEventType { get; set; }

		public abstract class popupEventType : BqlString.Field<popupEventType> { }
		#endregion
		#region ActiveMatlPOOrderNbr
        [PXString]
        public virtual string ActiveMatlPOOrderNbr { get; set; }
        public abstract class activeMatlPOOrderNbr : PX.Data.BQL.BqlString.Field<activeMatlPOOrderNbr> { }
        #endregion
	}
}

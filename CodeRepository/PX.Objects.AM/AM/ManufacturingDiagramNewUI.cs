using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AR;
using PX.Objects.EP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.TM;
using PX.Objects.GL;
using PX.Objects.FS;
using System.Drawing;
using PX.Objects.FS.Services;
using PX.Api;
using static PX.Objects.AM.AMSchdOper.FK;
using System.Windows.Forms;
using PX.Objects.Common;
using PX.Objects.AM.GraphExtensions;

namespace PX.Objects.AM
{
	partial class ManufacturingDiagram
    {
		// TODO: Sort it out - seems like not the best way to organize it
		private const String sessionKeyFilters = "ManufacturingDiagram_Filters";
		private const String sessionKeyHighlightFilters = "ManufacturingDiagram_HighlightFilters";
		private const String sessionKeyOrderResourcesExpandStates = "ManufacturingDiagram_OrderResourcesExpandStates";
		private class ManufacturingDiagramStoredFilters
		{
			public PXFilterRow[] Filters;
		}
		private class ManufacturingDiagramSession : PXSessionState
		{
			internal Indexer<ManufacturingDiagramStoredFilters> StoredFilters = new Indexer<ManufacturingDiagramStoredFilters>();
			internal Indexer<ManufacturingDiagramStoredFilters> StoredHighlightFilters = new Indexer<ManufacturingDiagramStoredFilters>();
			internal Indexer<Dictionary<string, bool?>> OrderResourcesExpandStates = new Indexer<Dictionary<string, bool?>>();
		}

		private enum PeriodKind
		{
			Day = 1,
			Week = 2,
			Month = 3,
		}

		public PXFilter<ManufacturingDiagramSelectionFilter> SelectionFilter;
		public PXFilter<ManufacturingDiagramDatesFilter> DatesFilter;

		protected virtual void _(Events.RowUpdated<ManufacturingDiagramSelectionFilter> e)
		{
			// TODO: Workaround for the time-zone issue introduced in the fix of AC-295418,AC-295424 (PR#66542)
			SelectionFilter.Current.DateFrom = SelectionFilter.Current.DateFrom?.ToUniversalTime();
			SelectionFilter.Current.DateTo = SelectionFilter.Current.DateTo?.ToUniversalTime();
		}

		protected virtual void _(Events.RowInserted<ManufacturingDiagramDatesFilter> e)
		{
			DatesFilter.Current.DateFrom = Accessinfo.BusinessDate;
			DatesFilter.Current.DateTo = Accessinfo.BusinessDate?.AddDays(120);
			DatesFilter.Current.PickerDateFrom = DatesFilter.Current.DateFrom;
			DatesFilter.Current.PickerDateTo = DatesFilter.Current.DateTo;
			DatesFilter.Current.PeriodKind = (int)PeriodKind.Day;
			DatesFilter.Current.DatePickerMode = false;
		}

		protected virtual void _(Events.RowUpdated<ManufacturingDiagramDatesFilter> e)
		{
			if(DatesFilter.Current.DatePickerMode == true) return;

			// TODO: Workaround for the time-zone issue introduced in the fix of AC-295418,AC-295424 (PR#66542)
			DatesFilter.Current.DateFrom = DatesFilter.Current.DateFrom?.ToUniversalTime();
			DatesFilter.Current.DateTo = DatesFilter.Current.DateTo?.ToUniversalTime();
		}

		protected virtual void _(Events.FieldUpdated<SchedulerProductionOrder.isEventExpanded> e)
		{
			var row = (SchedulerProductionOrder)e.Row;
			var stateDic = PXContext.SessionTyped<ManufacturingDiagramSession>().OrderResourcesExpandStates[sessionKeyOrderResourcesExpandStates];
			if(stateDic == null)
			{
				stateDic = new Dictionary<string, bool?>();
				PXContext.SessionTyped<ManufacturingDiagramSession>().OrderResourcesExpandStates[sessionKeyOrderResourcesExpandStates] = stateDic;
			}
			if(row.Id != null) stateDic[row.Id] = row.IsEventExpanded;
		}

		#region Buttons

		public PXAction<ManufacturingDiagramSelectionFilter> CalendarSaveProdItem;
		[PXUIField(DisplayName = "Save Production Order", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable calendarSaveProdItem(PXAdapter adapter)
		{
			var entryGraph = CreateInstance<ProdMaint>();
			entryGraph.ProdMaintRecords.Update(SelectedProdItem.Current);
			entryGraph.Save.Press();
			return adapter.Get();
		}

		public PXAction<ManufacturingDiagramSelectionFilter> CalendarSchedule;
		[PXUIField(DisplayName = "Schedule", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable calendarSchedule(PXAdapter adapter)
		{
			return CalendarProcess(adapter, APSRoughCutProcessActions.Schedule);
		}

		public PXAction<ManufacturingDiagramSelectionFilter> CalendarFirm;
		[PXUIField(DisplayName = "Firm", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable calendarFirm(PXAdapter adapter)
		{
			return CalendarProcess(adapter, APSRoughCutProcessActions.Firm);
		}

		public PXAction<ManufacturingDiagramSelectionFilter> CalendarUndoFirm;
		[PXUIField(DisplayName = "Undo Firm", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable calendarUndoFirm(PXAdapter adapter)
		{
			return CalendarProcess(adapter, APSRoughCutProcessActions.UndoFirm);
		}

		public PXAction<ManufacturingDiagramSelectionFilter> CalendarToggleSelection;
		[PXUIField(DisplayName = "Toggle Selection", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable calendarToggleSelection(PXAdapter adapter)
		{
			var schdItem = SelectedSchdItem.SelectSingle();
			if (schdItem == null)
			{
				throw new PXException(Messages.RecordMissing, Common.Cache.GetCacheName(typeof(AMSchdItem)));
			}
			var cached = SelectedSchdItem.Cache.Locate(schdItem) as AMSchdItem;
			schdItem.Selected = !(cached?.Selected ?? false);
			SelectedSchdItem.Cache.Remove(schdItem);
			SelectedSchdItem.Cache.SetStatus(schdItem, PXEntryStatus.Held); // Pushing the order into Cache
			return adapter.Get();
		}

		[PXHidden]
		public SelectFrom<SchedulerProductionOrder>
			.InnerJoin<AMSchdItem>.On<AMSchdItem.prodOrdID.IsEqual<SchedulerProductionOrder.prodOrdID>
				.And<AMSchdItem.orderType.IsEqual<SchedulerProductionOrder.orderType>
				.And<AMSchdItem.schdID.IsEqual<SchedulerProductionOrder.schdID>>>>
			.Where<SchedulerProductionOrder.function.IsNotEqual<OrderTypeFunction.planning>
				.And<SchedulerProductionOrder.locked.IsEqual<False>>
				.And<SchedulerProductionOrder.scheduleStatus.IsNotEqual<ProductionScheduleStatus.unscheduled>>>
			.View.ReadOnly CalendarProcessProductionOrders;

		protected IEnumerable CalendarProcess(PXAdapter adapter, string roughCutProcessAction)
		{
			var filter = SelectionFilter.SelectSingle();
			if (filter.ProdOrdID != "0")
			{
				var schdItem = SelectedSchdItem.SelectSingle();
				if (schdItem == null)
				{
					throw new PXException(Messages.RecordMissing, Common.Cache.GetCacheName(typeof(AMSchdItem)));
				}
				CalendarProcessList(new List<AMSchdItem>() { schdItem }, roughCutProcessAction);
			}
			else
			{
				var filters = RestoreHighlightFilters();

				var (parameters, view) = AddSelectedOnlyClause(filters, CalendarProcessProductionOrders.View, typeof(SchedulerProductionOrder), true);
				var aplicableFilters = filters?.Where(x => !IsSelectedFilter(x)).ToArray();

				(int startRow, int totalRows) = (0, 0);
				var orders = view.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
						aplicableFilters, ref startRow, 1000, ref totalRows).RowCast<AMSchdItem>();
				CalendarProcessList(orders.ToList(), roughCutProcessAction);
			}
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

		public PXAction<ManufacturingDiagramDatesFilter> openDatePicker;

		[PXButton]
		[PXUIField(Visible = false)]
		public virtual IEnumerable OpenDatePicker(PXAdapter adapter)
		{
			var curFilter = this.DatesFilter.Current;
			curFilter.DatePickerMode = true;
			if (this.DatesFilter.AskExt() == WebDialogResult.OK)
			{
				curFilter.DatePickerMode = false;
				if (curFilter != null &&
					!(curFilter?.DateFrom == curFilter?.PickerDateFrom
					&& curFilter?.DateTo == curFilter?.PickerDateTo))
				{
					DateTime startDate = curFilter.PickerDateFrom.GetValueOrDefault();
					DatesFilter.SetValueExt<ManufacturingDiagramDatesFilter.dateFrom>(curFilter, startDate.Date);

					DateTime endDate = curFilter.PickerDateTo.GetValueOrDefault();
					DatesFilter.SetValueExt<ManufacturingDiagramDatesFilter.dateTo>(curFilter, endDate.Date);
				}
			}
			return adapter.Get();
		}

		#endregion


		public SelectFrom<SchedulerWCOperation>
			.Where<SchedulerWCOperation.id.IsEqual<ManufacturingDiagramSelectionFilter.operationID.FromCurrent>>
			.View.ReadOnly SelectedWCOperation;

		public SelectFrom<AMProdItem>
			.LeftJoin<SchedulerProductionOrder>.On<AMProdItem.orderType.IsEqual<SchedulerProductionOrder.orderType>
				.And<AMProdItem.prodOrdID.IsEqual<SchedulerProductionOrder.prodOrdID>>>
			.Where<AMProdItem.orderType.IsEqual<ManufacturingDiagramSelectionFilter.orderType.FromCurrent>
				.And<AMProdItem.prodOrdID.IsEqual<ManufacturingDiagramSelectionFilter.prodOrdID.FromCurrent>>>
			.View SelectedProdItem;
		protected virtual IEnumerable selectedProdItem()
		{
			var view = new PXView(this, false, SelectedProdItem.View.BqlSelect);
			var item = view.SelectSingle(this.Filter?.Current?.OrderType, this.Filter?.Current?.ProdOrdId);
			AMProdItem order = item as AMProdItem;

			// We're doing this in the delegate (and not in a <AMProdItem> Selected event handler) so that we don't mess with the old UI
			var cacheRight = PXAccess.Provider.GetRights(ProductionOrderResourceView.Cache);
			var readOnly = cacheRight != PXCacheRights.Delete && cacheRight != PXCacheRights.Insert
				|| order?.IsOpen == true;

			PXUIFieldAttribute.SetEnabled<AMProdItem.constDate>(Caches[typeof(AMProdItem)], null, !readOnly);
			PXUIFieldAttribute.SetEnabled<AMProdItem.schedulingMethod>(Caches[typeof(AMProdItem)], null, !readOnly);
			PXUIFieldAttribute.SetEnabled<AMProdItem.schPriority>(Caches[typeof(AMProdItem)], null, !readOnly);
			PXUIFieldAttribute.SetEnabled<AMProdItem.startDate>(Caches[typeof(AMProdItem)], null, false);
			PXUIFieldAttribute.SetEnabled<AMProdItem.endDate>(Caches[typeof(AMProdItem)], null, false);

			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			delegateResult.Add(item);
			return delegateResult;
		}

		public SelectFrom<AMSchdItem>
			.Where<AMSchdItem.orderType.IsEqual<ManufacturingDiagramSelectionFilter.orderType.FromCurrent>
				.And<AMSchdItem.prodOrdID.IsEqual<ManufacturingDiagramSelectionFilter.prodOrdID.FromCurrent>>
				.And<AMSchdItem.schdID.IsEqual<ManufacturingDiagramSelectionFilter.schdID.FromCurrent>>>
			.View.ReadOnly SelectedSchdItem;

		public SelectFrom<AMProdOper>
			.Where<AMProdOper.orderType.IsEqual<ManufacturingDiagramSelectionFilter.orderType.FromCurrent>
				.And<AMProdOper.prodOrdID.IsEqual<ManufacturingDiagramSelectionFilter.prodOrdID.FromCurrent>>
				.And<AMProdOper.operationID.IsEqual<ManufacturingDiagramSelectionFilter.operationID.FromCurrent>>>
			.View.ReadOnly SelectedProdOper;

		public SelectFrom<AMSchdOper>
			.Where<AMSchdOper.orderType.IsEqual<ManufacturingDiagramSelectionFilter.orderType.FromCurrent>
				.And<AMSchdOper.prodOrdID.IsEqual<ManufacturingDiagramSelectionFilter.prodOrdID.FromCurrent>>
				.And<AMSchdOper.schdID.IsEqual<ManufacturingDiagramSelectionFilter.schdID.FromCurrent>>
				.And<AMSchdOper.operationID.IsEqual<ManufacturingDiagramSelectionFilter.operationID.FromCurrent>>>
			.View.ReadOnly SelectedSchdOper;

		public SelectFrom<AMShift>
			.InnerJoin<AMWC>.On<AMShift.FK.WorkCenter>
			.Where<AMWCSchdDetail.shiftCD.IsEqual<ManufacturingDiagramSelectionFilter.shiftCD.FromCurrent>
				.And<AMWCSchdDetail.wcID.IsEqual<ManufacturingDiagramSelectionFilter.wcID.FromCurrent>>>
			.View.ReadOnly SelectedWC;

		public SelectFrom<AMMach>
			.Where<AMMach.machID.IsEqual<ManufacturingDiagramSelectionFilter.machID.FromCurrent>>
			.View.ReadOnly SelectedMach;

		protected void StoreFilters(PXFilterRow[] filters)
		{
			PXContext.SessionTyped<ManufacturingDiagramSession>().StoredFilters[sessionKeyFilters] =
				new ManufacturingDiagramStoredFilters { Filters = filters.Select(x => x.Clone()).ToArray<PXFilterRow>() };
		}
		protected void StoreHighlightFilters(PXFilterRow[] filters)
		{
			PXContext.SessionTyped<ManufacturingDiagramSession>().StoredHighlightFilters[sessionKeyHighlightFilters] =
				new ManufacturingDiagramStoredFilters { Filters = filters.Select(x => x.Clone()).ToArray<PXFilterRow>() };
		}

		protected PXFilterRow[] RestoreFilters()
		{
			var storedFilters = PXContext.SessionTyped<ManufacturingDiagramSession>().StoredFilters[sessionKeyFilters];
			return storedFilters?.Filters.Select(x => x.Clone()).ToArray<PXFilterRow>() ?? new PXFilterRow[0];
		}
		protected PXFilterRow[] RestoreHighlightFilters()
		{
			var storedFilters = PXContext.SessionTyped<ManufacturingDiagramSession>().StoredHighlightFilters[sessionKeyHighlightFilters];
			return storedFilters?.Filters.Select(x => x.Clone()).ToArray<PXFilterRow>() ?? new PXFilterRow[0];
		}


		#region SearchOrders
		[PXFilterable]
		public SelectFrom<SchedulerProductionOrder>
			.Where<SchedulerProductionOrder.function.IsNotEqual<OrderTypeFunction.planning>
				.And<SchedulerProductionOrder.locked.IsEqual<False>>
				.And<SchedulerProductionOrder.scheduleStatus.IsNotEqual<ProductionScheduleStatus.unscheduled>>
				.And<SchedulerProductionOrder.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
			.View.ReadOnly SearchOrders;

		[Obsolete]
		protected virtual bool isOrderSelected(SchedulerFilterable entity)
		{
			var item = new AMSchdItem() {
				ProdOrdID = entity.ProdOrdID,
				OrderType = entity.OrderType,
				SchdID = entity.SchdID,
			};
			var cached = SelectedSchdItem.Cache.Locate(item) as AMSchdItem;
			return cached?.Selected ?? false;
		}

		/// <summary>
		/// Is Production Order Event Selected?
		/// </summary>
		protected virtual bool isOrderSelected(SchedulerProductionOrder entity)
		{
			var item = new AMSchdItem() {
				ProdOrdID = entity.ProdOrdID,
				OrderType = entity.OrderType,
				SchdID = entity.SchdID,
			};
			var cached = SelectedSchdItem.Cache.Locate(item) as AMSchdItem;
			return cached?.Selected ?? false;
		}

		/// <summary>
		/// Is Work Center Event Selected?
		/// </summary>
		protected virtual bool isWCSelected(SchedulerWCOperation entity)
		{
			var item = new AMSchdItem() {
				ProdOrdID = entity.ProdOrdID,
				OrderType = entity.OrderType,
				SchdID = entity.SchdID,
			};
			var cached = SelectedSchdItem.Cache.Locate(item) as AMSchdItem;
			return cached?.Selected ?? false;
		}

		/// <summary>
		/// Is Machine Event Selected?
		/// </summary>
		protected virtual bool isMachineSelected(SchedulerMachineOperation entity)
		{
			var item = new AMSchdItem() {
				ProdOrdID = entity.ProdOrdID,
				OrderType = entity.OrderType,
				SchdID = entity.SchdID,
			};
			var cached = SelectedSchdItem.Cache.Locate(item) as AMSchdItem;
			return cached?.Selected ?? false;
		}

		protected virtual IEnumerable searchOrders()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			var filters = PXView.Filters.ToArray<PXFilterRow>();
			var baseFilters = filters.Where(x => !IsWcFilter(x)).ToArray();
			StoreHighlightFilters(baseFilters);

			var (parameters, view) = AddSelectedOnlyClause(baseFilters, SearchOrders.View, typeof(SchedulerProductionOrder), true);
			var aplicableFilters = baseFilters?.Where(x => !IsSelectedFilter(x)).ToArray();

			(int startRow, int totalRows) = (PXView.StartRow, 0);
			var orders = view.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					aplicableFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<SchedulerProductionOrder>();
			var graphExt = FindImplementation<AMProdOrderViewExt<ManufacturingDiagram>>();
			foreach (var order in orders)
			{
				order.Selected = isOrderSelected(order);
				if (graphExt != null) {
					order.LackOfMaterials = graphExt.CalculateLackOfMaterialsSign(order);
					graphExt.ToggleProductionDueDateIcons(order);
				}	
				delegateResult.Add(order);
			}
			return delegateResult;
		}

		#endregion

		protected bool IsSelectedFilter(PXFilterRow row)
		{
			if(row?.DataField?.ToLower()?.IsIn(
				nameof(SchedulerProductionOrder.Selected).ToLower(),
				nameof(SchedulerWCOperation.Selected).ToLower(),
				nameof(SchedulerMachineOperation.Selected).ToLower()) == true) return true;
			return false;
		}

		protected (object[] parameters, PXView viewRes) AddSelectedOnlyClause(PXFilterRow[] filters, PXView view, Type type, bool applySelectedFilter)
		{
			var command = view.BqlSelect;
			var viewRes = new PXView(this, true, command);

			var parameters = new object[] { };
			var filter = filters?.Where(x => IsSelectedFilter(x)).FirstOrDefault();
			if (filter == null || !applySelectedFilter) return (parameters, viewRes);
			var selectedOn = filter.Value.ToString() == "True";

			foreach(AMSchdItem schdItem in SelectedSchdItem.Cache.Cached)
			{
				if (!schdItem.Selected ?? true) continue;
				parameters = parameters.Append(schdItem.NoteID);
			}
			//if (parameters.Length == 0)
			//{
			//	return (parameters, viewRes);
			//}

			if (type == typeof(SchedulerProductionOrder))
			{
				command = selectedOn
					? command.WhereAnd<Where<SchedulerProductionOrder.schdItemNoteID.IsIn<@P.AsGuid>>>()
					: command.WhereAnd<Where<SchedulerProductionOrder.schdItemNoteID.IsNotIn<@P.AsGuid>>>();
			}
			else if (type == typeof(SchedulerWCOperation))
			{
				command = selectedOn
					? command.WhereAnd<Where<SchedulerWCOperation.schdItemNoteID.IsIn<@P.AsGuid>>>()
					: command.WhereAnd<Where<SchedulerWCOperation.schdItemNoteID.IsNotIn<@P.AsGuid>>>();
			}
			else if (type == typeof(SchedulerMachineOperation))
			{
				command = selectedOn
					? command.WhereAnd<Where<SchedulerMachineOperation.schdItemNoteID.IsIn<@P.AsGuid>>>()
					: command.WhereAnd<Where<SchedulerMachineOperation.schdItemNoteID.IsNotIn<@P.AsGuid>>>();
			}

			viewRes = new PXView(this, true, command);
			return (new object[] { parameters }, viewRes);
		}

		#region UnscheduledOrders
		[PXFilterable]
		public SelectFrom<SchedulerProductionOrder>
			.Where<SchedulerProductionOrder.locked.IsEqual<False>
				.And<SchedulerProductionOrder.statusID.IsNotEqual<ProductionOrderStatus.completed>>
				.And<SchedulerProductionOrder.statusID.IsNotEqual<ProductionOrderStatus.closed>>
				.And<SchedulerProductionOrder.statusID.IsNotEqual<ProductionOrderStatus.cancel>>
				.And<SchedulerProductionOrder.statusID.IsNotEqual<ProductionOrderStatus.locked>>
				.And<SchedulerProductionOrder.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>
				.And<SchedulerProductionOrder.scheduleStatus.IsEqual<ProductionScheduleStatus.unscheduled>>>
			.View UnscheduledOrders;

		protected virtual IEnumerable unscheduledOrders() {
			var view = new PXView(this, true, UnscheduledOrders.View.BqlSelect);

			(int startRow, int totalRows) = (0, 0);
			var graphExt = FindImplementation<AMProdOrderViewExt<ManufacturingDiagram>>();
			foreach (SchedulerProductionOrder order in view.Select(PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					null, ref startRow, PXView.MaximumRows, ref totalRows)) {
				if(graphExt != null) graphExt.ToggleProductionDueDateIcons(order);
				yield return order;
			}
		}
		#endregion

		#region WCResources
		public SelectFrom<SchedulerWCResource>.View WCResources;

		protected virtual IEnumerable wCResources()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			var view = new PXView(this, true, WCResources.View.BqlSelect);

			var filters = RestoreFilters();
			var appicableFilters = filters.Where(x => IsWcFilter(x)).ToArray();

			(int startRow, int totalRows) = (0, 0);
			var resources = view.Select(PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					appicableFilters, ref startRow, PXView.MaximumRows, ref totalRows);
			delegateResult.AddRange(resources);
			return delegateResult;
		}

		protected bool IsWcFilter(PXFilterRow row)
		{
			if (nameof(SchedulerWCResource.wcID).ToLower() == row.DataField.ToLower()) return true;
			if (nameof(SchedulerWCResource.shift).ToLower() == row.DataField.ToLower()) return true;
			return false;
		}
		#endregion

		#region ProductionOrders
		[PXFilterable]
		public SelectFrom<SchedulerProductionOrder>.LeftJoin<AMSchdOper>
			.On<AMSchdOper.orderType.IsEqual<SchedulerProductionOrder.orderType>
				.And<AMSchdOper.prodOrdID.IsEqual<SchedulerProductionOrder.prodOrdID>>
				.And<AMSchdOper.schdID.IsEqual<SchedulerProductionOrder.schdID>>>
			.Where<SchedulerProductionOrder.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>
			.AggregateTo<GroupBy<SchedulerProductionOrder.orderType>,
				GroupBy<SchedulerProductionOrder.prodOrdID>,
				GroupBy<SchedulerProductionOrder.schdID>,
				GroupBy<SchedulerProductionOrder.customerID>,
				Max<AMSchdOper.endDate>>
			.OrderBy<Asc<SchedulerProductionOrder.startDate>>.View
			OrdersFiltered, OrdersHighlighted;

		protected virtual IEnumerable ordersFiltered()
		{
			var filters = PXView.Filters.ToArray<PXFilterRow>();
			StoreFilters(filters);
			filters = filters.Where(x => !IsWcFilter(x)).ToArray();
			return GetOrders(OrdersFiltered.View, filters);
		}

		protected virtual IEnumerable ordersHighlighted()
		{
			var filters = RestoreHighlightFilters();
			filters = filters.Where(x => !IsWcFilter(x)).ToArray();
			return GetOrders(OrdersHighlighted.View, filters, true);
		}

		/// <summary>
		/// Apply filter for product production orders only
		/// </summary>
		protected virtual PXFilterRow[] ApplyFiltersForTopLevel(PXFilterRow[] filters)
		{
			if(!filters.Any()) return filters;

			var filtersConsolidated = new List<PXFilterRow>();
			foreach(var filtergroup in filters.GroupBy(t => t.DataField))
			{
				var productConditionWrapperOpen = new PXFilterRow()
					{
						DataField = nameof(SchedulerProductionOrder.ProductOrdID),
						Condition = PXCondition.ISNULL,
						OpenBrackets = 1,
						CloseBrackets = 0
					};
				var group = filtergroup.Select(t => { t.OpenBrackets++; t.CloseBrackets++; return t; }).ToList();
				group.Last().OrOperator = true;
				var productConditionWrapperClose = new PXFilterRow()
					{
						DataField = nameof(SchedulerProductionOrder.ProductOrdID),
						Condition = PXCondition.ISNOTNULL,
						OpenBrackets = 0,
						CloseBrackets = 1
					};
				filtersConsolidated.Add(productConditionWrapperOpen);
				filtersConsolidated.AddRange(group);
				filtersConsolidated.Add(productConditionWrapperClose);
			}
			return filtersConsolidated.ToArray();
		}

		protected IEnumerable GetOrders(PXView originalView, PXFilterRow[] filters, bool applySelectedFilter = false)
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			var command = originalView.BqlSelect
				.WhereAnd<Where<SchedulerProductionOrder.function.IsNotEqual<OrderTypeFunction.planning>
					.And<SchedulerProductionOrder.locked.IsEqual<False>>>>();
			var view = new PXView(this, true, command);
			var (parameters, viewFiltered) = AddSelectedOnlyClause(filters, view, typeof(SchedulerProductionOrder), applySelectedFilter);
			var aplicableFilters = filters?.Where(x => !IsSelectedFilter(x)).ToArray();			
			(int startRow, int totalRows) = (0, 0);
			var orders = viewFiltered.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					ApplyFiltersForTopLevel(aplicableFilters), ref startRow, PXView.MaximumRows, ref totalRows);
			var productChildren = new Map<string, List<PXResult<SchedulerProductionOrder, AMSchdOper>>>();
			var filter = this.DatesFilter.Current;
			var graphExt = FindImplementation<AMProdOrderViewExt<ManufacturingDiagram>>();
			foreach (PXResult<SchedulerProductionOrder, AMSchdOper> entry in orders)
			{
				SchedulerProductionOrder order = entry;
				AMSchdOper oper = entry;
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
				order.Selected = isOrderSelected(order);
				if (graphExt != null) {
					order.LackOfMaterials = graphExt.CalculateLackOfMaterialsSign(order);
					graphExt.ToggleProductionDueDateIcons(order);
				}
				
				List<PXResult<SchedulerProductionOrder, AMSchdOper>> children = null;
				if(productChildren.TryGetValue(order.ProductID, out children) == false && order.ProductID != null)
				{
					children = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
					productChildren.Add(order.ProductID, children);
				}
				
				if(children != null)
				{
					children.Add(entry);
				}

				if(order.IsProduct.GetValueOrDefault())
				{
					var key = string.Format("{0}-{1}", order.OrderType, order.ProdOrdID);
					if(productChildren.TryGetValue(key, out children) == false)
					{
						children = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
						productChildren.Add(key, children);
					}						
					children.Add(entry);
				}
			}
			
			List<PXResult<SchedulerProductionOrder, AMSchdOper>> filteredOrders = new List<PXResult<SchedulerProductionOrder, AMSchdOper>>();
			var expandStateDic = PXContext.SessionTyped<ManufacturingDiagramSession>().OrderResourcesExpandStates[sessionKeyOrderResourcesExpandStates];
			foreach(KeyValuePair<string, List<PXResult<SchedulerProductionOrder, AMSchdOper>>> productChild in productChildren)
			{
				DateTime? minDate = null;
				DateTime? maxDate = null;
				SchedulerProductionOrder product = null;
				foreach(PXResult<SchedulerProductionOrder, AMSchdOper> entry in productChild.Value)
				{
					SchedulerProductionOrder order = entry;
					if(order.IsProduct.GetValueOrDefault()) product = order;
					minDate = minDate < order.StartDate ?  minDate : order.StartDate ;
					maxDate = maxDate > order.EndDate? maxDate : order.EndDate;
					if (expandStateDic?.TryGetValue(order.Id, out bool? isExpanded) == true) order.IsEventExpanded = isExpanded;
				}
				
				if(product == null) continue;
				product.ChildMinStartDate = minDate;
				product.ChildMaxEndDate = maxDate;

				if((filter?.DateTo == null && filter?.DateFrom == null) || 
					minDate <= filter?.DateTo && maxDate >= filter?.DateFrom) filteredOrders.AddRange(productChild.Value.OrderByDescending(a => ((SchedulerProductionOrder) a).IsProduct));
			}
			
			delegateResult.AddRange(filteredOrders);
			return delegateResult;
		}
		#endregion

		#region WCOperations
		[PXFilterable]
		public SelectFrom<SchedulerWCOperation>.View WCOperationsAll;
		public SelectFrom<SchedulerWCOperation>
			.Where<SchedulerWCOperation.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>.View WCOperationsFiltered;
		public SelectFrom<SchedulerWCOperation>
			.Where<SchedulerWCOperation.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>.View WCOperationsHighlighted;

		protected virtual IEnumerable wCOperationsAll()
		{
			//var filters = RestoreFilters();
			//filters = filters.Where(x => IsWcFilter(x)).ToArray();
			//return GetWCOperations(WCOperationsAll.View, filters);
			return GetWCOperations(WCOperationsAll.View, null);
		}

		protected virtual IEnumerable wCOperationsFiltered()
		{
			var filters = RestoreFilters();
			return GetWCOperations(WCOperationsFiltered.View, filters);
		}

		protected virtual IEnumerable wCOperationsHighlighted()
		{
			var filters = RestoreHighlightFilters();
			return GetWCOperations(WCOperationsHighlighted.View, filters, true);
		}

		protected IEnumerable GetWCOperations(PXView originalView, PXFilterRow[] filters, bool applySelectedFilter = false)
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			var command = originalView.BqlSelect
				.WhereAnd<Where<SchedulerWCOperation.function.IsNotEqual<OrderTypeFunction.planning>
					.And<SchedulerWCOperation.locked.IsEqual<False>
					.And<Brackets<ManufacturingDiagramDatesFilter.dateTo.FromCurrent.IsNull
						.Or<SchedulerWCOperation.schdDate.IsLessEqual<ManufacturingDiagramDatesFilter.dateTo.FromCurrent>>>
					.And<Brackets<ManufacturingDiagramDatesFilter.dateFrom.FromCurrent.IsNull
						.Or<SchedulerWCOperation.schdDate.IsGreaterEqual<ManufacturingDiagramDatesFilter.dateFrom.FromCurrent>>>>>>>>();
			var view = new PXView(this, true, command);

			var (parameters, viewFiltered) = AddSelectedOnlyClause(filters, view, typeof(SchedulerWCOperation), applySelectedFilter);
			var aplicableFilters = filters?.Where(x => !IsSelectedFilter(x)).ToArray();

			(int startRow, int totalRows) = (0, 0);
			var operations = viewFiltered.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					aplicableFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<SchedulerWCOperation>();
			foreach (var operation in operations)
			{
				operation.OperationStart = operation.SchdDate.GetValueOrDefault().Date + operation.StartTime.GetValueOrDefault().TimeOfDay;
				var endTime = operation.EndTime.GetValueOrDefault();
				if (endTime < operation.StartTime.GetValueOrDefault())
				{
					endTime = endTime.AddDays(1);
				}

				var timeDiff = endTime - operation.StartTime.GetValueOrDefault();
				operation.OperationEnd = operation.OperationStart + timeDiff;
				
				operation.Selected = isWCSelected(operation);
			}
			delegateResult.AddRange(operations);
			return delegateResult;
		}
		#endregion

		#region MachineOperations
		[PXFilterable]
		public SelectFrom<SchedulerMachineOperation>.View MachineOperationsAll;
		public SelectFrom<SchedulerMachineOperation>
			.Where<SchedulerMachineOperation.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>.View MachineOperationsFiltered;
		public SelectFrom<SchedulerMachineOperation>
			.Where<SchedulerMachineOperation.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>.View MachineOperationsHighlighted;

		protected virtual IEnumerable machineOperationsAll()
		{
			return GetMachineOperations(MachineOperationsAll.View, null);
		}

		protected virtual IEnumerable machineOperationsFiltered()
		{
			var filters = RestoreFilters();
			var appicableFilters = filters.Where(x => !IsWcFilter(x)).ToArray();
			return GetMachineOperations(MachineOperationsFiltered.View, appicableFilters);
		}

		protected virtual IEnumerable machineOperationsHighlighted()
		{
			var filters = RestoreHighlightFilters();
			var appicableFilters = filters.Where(x => !IsWcFilter(x)).ToArray();
			return GetMachineOperations(MachineOperationsHighlighted.View, appicableFilters, true);
		}

		protected IEnumerable GetMachineOperations(PXView originalView, PXFilterRow[] filters, bool applySelectedFilter = false)
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			var command = originalView.BqlSelect
				.WhereAnd<Where<SchedulerMachineOperation.function.IsNotEqual<OrderTypeFunction.planning>
					.And<SchedulerMachineOperation.locked.IsEqual<False>
					.And<Brackets<ManufacturingDiagramDatesFilter.dateTo.FromCurrent.IsNull
						.Or<SchedulerMachineOperation.schdDate.IsLessEqual<ManufacturingDiagramDatesFilter.dateTo.FromCurrent>>>
					.And<Brackets<ManufacturingDiagramDatesFilter.dateFrom.FromCurrent.IsNull
						.Or<SchedulerMachineOperation.schdDate.IsGreaterEqual<ManufacturingDiagramDatesFilter.dateFrom.FromCurrent>>>>>>>>();
			var view = new PXView(this, true, command);

			var (parameters, viewFiltered) = AddSelectedOnlyClause(filters, view, typeof(SchedulerMachineOperation), applySelectedFilter);
			var aplicableFilters = filters?.Where(x => !IsSelectedFilter(x)).ToArray();

			(int startRow, int totalRows) = (0, 0);
			var operations = viewFiltered.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					aplicableFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<SchedulerMachineOperation>();
			foreach (var operation in operations)
			{
				operation.OperationStart = operation.SchdDate.GetValueOrDefault().Date + operation.StartTime.GetValueOrDefault().TimeOfDay;
				operation.OperationEnd = operation.SchdDate.GetValueOrDefault().Date + operation.EndTime.GetValueOrDefault().TimeOfDay;
				operation.Selected = isMachineSelected(operation);
			}
			delegateResult.AddRange(operations);
			return delegateResult;
		}
		#endregion

		#region MachineResources
		public SelectFrom<SchedulerMachineResource>.View machineResources;
		// Note: we're not supposed to filter this view - hence no delegate for it
		#endregion

		#region WCShiftCalendarResources
		public SelectFrom<CalendarResource>.View WCShiftCalendarResources;

		protected IEnumerable wCShiftCalendarResources()
		{
			ActualizeWorkCenterCaches();
			var newItems = new List<CalendarResource>();
			var calendar = WorkCenterShiftCalendarResourceView.Cache.Cached.RowCast<WorkCenterShiftCalendarResource>();
			foreach (var item in calendar)
			{
				foreach (var interval in item.Intervals)
				{
					var newItem = new CalendarResource
					{
						Id = item.Id,
						Name = item.Name,
						UnspecifiedTimeIsWorking = item.UnspecifiedTimeIsWorking,
						IsWorking = interval.IsWorking,
						RecurrentEndDate = interval.RecurrentEndDate,
						RecurrentStartDate = interval.RecurrentStartDate,
					};
					newItems.Add(newItem);
				}
			}
			return newItems;
		}
		#endregion

		#region MachineCalendarResources
		public SelectFrom<CalendarResource>.View MachineCalendarResources;

		protected IEnumerable machineCalendarResources()
		{
			ActualizeMachineCaches();
			var newItems = new List<CalendarResource>();
			var calendar = MachineCalendarResourceView.Cache.Cached.RowCast<MachineCalendarResource>();
			foreach (var item in calendar)
			{
				foreach (var interval in item.Intervals)
				{
					var newItem = new CalendarResource
					{
						Id = item.Id,
						Name = item.Name,
						UnspecifiedTimeIsWorking = item.UnspecifiedTimeIsWorking,
						IsWorking = interval.IsWorking,
						RecurrentEndDate = interval.RecurrentEndDate,
						RecurrentStartDate = interval.RecurrentStartDate,
					};
					newItems.Add(newItem);
				}
			}
			return newItems;
		}
		#endregion

		#region SchdDetailsForShiftAndPeriod
		public SelectFrom<AMWCSchdDetail>
			.LeftJoin<AMSchdOperDetail>.On<AMWCSchdDetail.schdKey.IsEqual<AMSchdOperDetail.schdKey>>
			.LeftJoin<AMProdOper>.On<AMSchdOperDetail.FK.Operation>
			.LeftJoin<AMProdItem>.On<AMSchdOperDetail.FK.ProductionOrder>
			.InnerJoin<Branch>.On<AMProdItem.branchID.IsEqual<Branch.branchID>.And<Branch.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
			.LeftJoin<AMSchdItem>.On<AMProdItem.orderType.IsEqual<AMSchdItem.orderType>
				.And<AMProdItem.prodOrdID.IsEqual<AMSchdItem.prodOrdID>>>
			.Where<AMProdItem.function.IsNotEqual<OrderTypeFunction.planning>
				.And<AMSchdItem.startDate.IsLessEqual<ManufacturingDiagramSelectionFilter.dateTo.FromCurrent>>
				.And<AMSchdItem.endDate.IsGreaterEqual<ManufacturingDiagramSelectionFilter.dateFrom.FromCurrent>>
				.And<AMWCSchdDetail.shiftCD.IsEqual<ManufacturingDiagramSelectionFilter.shiftCD.FromCurrent>>
				.And<AMWCSchdDetail.wcID.IsEqual<ManufacturingDiagramSelectionFilter.wcID.FromCurrent>>>
			.AggregateTo<GroupBy<AMProdItem.prodOrdID>>
			.View.ReadOnly SchdDetailsForShiftAndPeriod;
		#endregion

		#region SchdDetailsForMachine
		public SelectFrom<AMMachSchdDetail>
			.LeftJoin<AMSchdOperDetail>.On<AMMachSchdDetail.schdKey.IsEqual<AMSchdOperDetail.schdKey>>
			.LeftJoin<AMProdOper>.On<AMSchdOperDetail.FK.Operation>
			.LeftJoin<AMProdItem>.On<AMSchdOperDetail.FK.ProductionOrder>
			.InnerJoin<Branch>.On<AMProdItem.branchID.IsEqual<Branch.branchID>.And<Branch.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
			.LeftJoin<AMSchdItem>.On<AMProdItem.orderType.IsEqual<AMSchdItem.orderType>
				.And<AMProdItem.prodOrdID.IsEqual<AMSchdItem.prodOrdID>>>
			.Where<AMProdItem.function.IsNotEqual<OrderTypeFunction.planning>
				.And<AMSchdItem.startDate.IsLessEqual<ManufacturingDiagramSelectionFilter.dateTo.FromCurrent>>
				.And<AMSchdItem.endDate.IsGreaterEqual<ManufacturingDiagramSelectionFilter.dateFrom.FromCurrent>>
				.And<AMMachSchdDetail.machID.IsEqual<ManufacturingDiagramSelectionFilter.machID.FromCurrent>>>
			.View.ReadOnly SchdDetailsForMachine;
		#endregion
	}

	[PXHidden]
	public class ManufacturingDiagramSelectionFilter : PXBqlTable, IBqlTable
	{
		#region ProdOrdID
		[PXString]
		public virtual string ProdOrdID { get; set; }

		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion

		#region OrderType
		[PXString]
		public virtual string OrderType { get; set; }

		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		#endregion

		#region OperationID
		[PXInt]
		public virtual int? OperationID { get; set; }

		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		#endregion

		#region SchdID
		[PXInt]
		public virtual int? SchdID { get; set; }

		public abstract class schdID : PX.Data.BQL.BqlInt.Field<schdID> { }
		#endregion

		#region WcID
		[PXString]
		[PXUIField(DisplayName = "Work Center")]
		public virtual string WcID { get; set; }

		public abstract class wcID : PX.Data.BQL.BqlString.Field<wcID> { }
		#endregion

		#region ShiftCD
		[PXString]
		[PXUIField(DisplayName = "Shift")]
		public virtual string ShiftCD { get; set; }

		public abstract class shiftCD : PX.Data.BQL.BqlString.Field<shiftCD> { }
		#endregion

		#region MachID
		[PXString]
		[PXUIField(DisplayName = "Machine")]
		public virtual string MachID { get; set; }

		public abstract class machID : PX.Data.BQL.BqlString.Field<machID> { }
		#endregion

		#region DateFrom
		[PXDateAndTime(UseTimeZone = true)]
		[PXUIField(DisplayName = "From")]
		public virtual DateTime? DateFrom { get; set; }
		public abstract class dateFrom : PX.Data.BQL.BqlDateTime.Field<dateFrom> { }
		#endregion

		#region DateTo
		[PXDateAndTime(UseTimeZone = true)]
		[PXUIField(DisplayName = "To")]
		public virtual DateTime? DateTo { get; set; }
		public abstract class dateTo : PX.Data.BQL.BqlDateTime.Field<dateTo> { }
		#endregion

		#region Allocated
		[PXInt]
		[PXUIField(DisplayName = "Allocated")]
		public virtual int? Allocated { get; set; }

		public abstract class allocated : PX.Data.BQL.BqlInt.Field<allocated> { }
		#endregion

		#region MaxAllocation
		[PXInt]
		[PXUIField(DisplayName = "Max. Allocation")]
		public virtual int? MaxAllocation { get; set; }

		public abstract class maxAllocation : PX.Data.BQL.BqlInt.Field<maxAllocation> { }
		#endregion
	}

	[PXHidden]
	public class ManufacturingDiagramDatesFilter : PXBqlTable, IBqlTable
	{
		#region DateFrom
		[PXDate()]
		public virtual DateTime? DateFrom { get; set; }
		public abstract class dateFrom : PX.Data.BQL.BqlDateTime.Field<dateFrom>
		{ }
		#endregion

		#region DateTo
		[PXDate()]
		public virtual DateTime? DateTo { get; set; }
		public abstract class dateTo : PX.Data.BQL.BqlDateTime.Field<dateTo>
		{ }
		#endregion

		#region DateSelected
		[Obsolete]
		[PXDate()]
		public virtual DateTime? DateSelected { get; set; }
		public abstract class dateSelected : PX.Data.BQL.BqlDateTime.Field<dateSelected>
		{ }
		#endregion
		
		#region DateSelectedEnd
		/// <summary>
		/// To Date Selected in the Picker
		/// </summary>
		[Obsolete]
		[PXDate()]
		public virtual DateTime? DateSelectedEnd { get; set; }
		public abstract class dateSelectedEnd : PX.Data.BQL.BqlDateTime.Field<dateSelectedEnd>
		{ }
		#endregion

		#region PickerDateFrom
		[PXDate(UseTimeZone = false)]
		[PXUIField(DisplayName = "From:")]
		public virtual DateTime? PickerDateFrom { get; set; }
		public abstract class pickerDateFrom : PX.Data.BQL.BqlDateTime.Field<pickerDateFrom>
		{ }
		#endregion

		#region PickerDateTo
		[PXDate(UseTimeZone = false)]
		[PXUIField(DisplayName = "To:")]
		[PXVerifyEndDate(typeof(pickerDateFrom))]
		public virtual DateTime? PickerDateTo { get; set; }
		public abstract class pickerDateTo : PX.Data.BQL.BqlDateTime.Field<pickerDateTo>
		{ }
		#endregion

		#region DatePickerMode
		public abstract class datePickerMode : PX.Data.BQL.BqlBool.Field<datePickerMode> { }

		[PXBool]
		public virtual bool? DatePickerMode { get; set; }
		#endregion

		#region PeriodKind
		[PXInt]
		public virtual int? PeriodKind { get; set; }
		public abstract class periodKind : PX.Data.BQL.BqlInt.Field<periodKind> { }
		#endregion

		#region FilterBusinessHours
		public abstract class filterBusinessHours : PX.Data.BQL.BqlBool.Field<filterBusinessHours> { }

		[PXBool]
		public virtual bool? FilterBusinessHours { get; set; }
		#endregion
	}
}

using PX.Api;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO.Models.OrderOrchestration;
using PX.Web.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class SOOrchestration : PXGraphExtension<SOOrderEntry>
	{
		protected virtual int LimitNumberOfWarehousesInAlgorithm => 15;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.orderOrchestration>();

		#region Views

		[PXCopyPasteHiddenView]
		public PXFilter<SOOrderOrchestrationSettings> OrderOrchestrationSettingsView;

		[PXCopyPasteHiddenView]
		public SelectFrom<SOOrderOrchestrationSummaryLine>.View OrderOrchestrationSummariesView;

		[PXCopyPasteHiddenView]
		public SelectFrom<SOOrderOrchestrationLine>.View OrderOrchestrationDetailLineView;

		#endregion

		#region View Delegates

		public virtual IEnumerable orderOrchestrationDetailLineView()
		{
			IEnumerable<SOOrderOrchestrationLine> datalist = Base.Caches<SOOrderOrchestrationLine>().Rows.Inserted;

			SOOrderOrchestrationSummaryLine currentSummaryLine = OrderOrchestrationSummariesView.Cache.Current as SOOrderOrchestrationSummaryLine;

			if (currentSummaryLine != null)
				datalist = datalist.Where(i => i.InventoryID == currentSummaryLine.InventoryID && i.OrderLineNbr == currentSummaryLine.OrderLineNbr && (i.IsSplitLine == true || i.IsAllocated == true));

			return datalist;
		}

		public virtual IEnumerable orderOrchestrationSummariesView()
		{
			IEnumerable<SOOrderOrchestrationSummaryLine> datalist = Base.Caches<SOOrderOrchestrationSummaryLine>().Rows.Inserted;

			if (datalist == null || !datalist.Any())
			{
				ComputeOrchestrationLines(silent: true);
				ComputeOrchestrationSummaryLines();

				datalist = Base.Caches<SOOrderOrchestrationSummaryLine>().Rows.Inserted;
			}

			return datalist.Where(line => line.LineNbr != null && line.OrderLineNbr != null);
		}

		#endregion

		#region Actions

		protected class ShowOrchestrationDialog : IPXCustomInfo
		{
			protected int _recordsCount;

			public ShowOrchestrationDialog(int recordsCount)
			{
				_recordsCount = recordsCount;
			}

			public void Complete(PXLongRunStatus status, PXGraph graph)
			{
				graph.LongOperationManager.ClearStatus();
				if (_recordsCount == 0)
					return;

				var orderEntryGraph = (SOOrderEntry)graph;
				var orderEntryGraphExt = orderEntryGraph.GetExtension<SOOrchestration>();

				orderEntryGraphExt.OrderOrchestrationSettingsView.AskExt(true);
			}
		}

		public PXAction<SOOrder> orchestrateOrder;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = Messages.OrchestrateOrder, MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable OrchestrateOrder(PXAdapter adapter)
		{
			List<SOOrder> list = adapter.Get<SOOrder>().ToList();

			if (OrderOrchestrationSettingsView.View.Answer != WebDialogResult.OK)
			{
				Base.Caches<SOOrderOrchestrationLine>().Clear();
				Base.Caches<SOOrderOrchestrationSummaryLine>().Clear();

				if (Base.Document.Current != null)
				{
					OrderOrchestrationSettingsView.Current.OrchestrationStrategy = Base.Document.Current.OrchestrationStrategy;
					OrderOrchestrationSettingsView.Current.LimitWarehouse = Base.Document.Current.LimitWarehouse;
					OrderOrchestrationSettingsView.Current.NumberOfWarehouses = Base.Document.Current.NumberOfWarehouses;
					OrderOrchestrationSettingsView.Current.ShippingZoneID = FindAltWarehouseZoneID();
				}
			}

			Base.Save.Press();

			if (!adapter.MassProcess)
			{
				bool anyProcessedLines = Base.Transactions.Select().RowCast<SOLine>().AsEnumerable()
					.Where(l => l.IsOrchestratedLine == true).Any();
				if (anyProcessedLines && Base.GetExtension<SOOrchestration>().OrderOrchestrationSettingsView.View.Answer != WebDialogResult.OK)
				{
					if (Base.Transactions.View.Ask(nameof(orchestrateOrder),
							Messages.Warning, Messages.SomeLinesOrchestratedWarning,
							MessageButtons.OKCancel, MessageIcon.Warning) != WebDialogResult.OK)
						return adapter.Get();
				}

				SOOrderEntry orderEntryGraph = Base.Clone();
				var orderEntryGraphExt = orderEntryGraph.GetExtension<SOOrchestration>();

				if (orderEntryGraphExt.OrderOrchestrationSettingsView.View.Answer == WebDialogResult.OK)
				{
					PXLongOperation.StartOperation(Base, () => orderEntryGraphExt.Orchestrate());
				}
				else
				{
					PXLongOperation.StartOperation(Base, () =>
					{
						var currentOrder = orderEntryGraph.Document.Current;
						try
						{
							orderEntryGraphExt.ValidateOrderForOrchestration();
							int recordsCount = orderEntryGraphExt.ComputeOrchestrationLines();

							if (recordsCount == 0)
								throw new PXException(Messages.NoOrchestrationLinesFound, currentOrder.OrderType, currentOrder.OrderNbr);
							else
								PXLongOperation.SetCustomInfo(new ShowOrchestrationDialog(recordsCount));
						}
						catch
						{
							currentOrder.OrchestrationStatus = OrchestrationStatus.Unsuccessful;
							currentOrder.KeepOrchestrationStatus = true;
							orderEntryGraph.Document.UpdateCurrent();
							orderEntryGraph.Save.Press();

							throw;
						}
					});
				}
			}
			else
			{
				PXLongOperation.StartOperation(Base, () =>
				{
					SOOrderEntry orderEntryGraph = PXGraph.CreateInstance<SOOrderEntry>();

					foreach (SOOrder order in list)
					{
						orderEntryGraph.Clear();
						orderEntryGraph.Document.Current = orderEntryGraph.Document.Search<SOOrder.orderNbr>(order.OrderNbr, order.OrderType);
						var orderEntryGraphExt = orderEntryGraph.GetExtension<SOOrchestration>();

						if (PX.SM.WorkflowAction.HasWorkflowActionEnabled(orderEntryGraph,
								g => g.GetExtension<SOOrchestration>().orchestrateOrder, orderEntryGraph.Document.Current) == false)
						{
							throw new PXInvalidOperationException(Messages.ActionNotAvailableInCurrentState,
								orderEntryGraphExt.orchestrateOrder.GetCaption(), orderEntryGraph.Document.Cache.GetRowDescription(orderEntryGraph.Document.Current));
						}

						PXProcessing<SOOrder>.SetCurrentItem(order);
						bool isProcesedNoChangeError = false;

						try
						{
							orderEntryGraph.GetExtension<SOOrchestration>().OrchestrateFromTransactions();
							PXProcessing<SOOrder>.SetProcessed();
						}
						catch (PXException ex)
						{
							isProcesedNoChangeError = ex.Message.Equals(Messages.NoOrchestrationLinesFound);
							PXProcessing<SOOrder>.SetWarning(ex);
						}

						if (isProcesedNoChangeError)
						{
							order.OrchestrationStatus = OrchestrationStatus.Unsuccessful;
							order.KeepOrchestrationStatus = true;
							orderEntryGraph.Document.Update(order);
							orderEntryGraph.Save.Press();
						}
					}
				});
			}

			return list;
		}

		#endregion

		#region Events

		public void _(Events.FieldDefaulting<SOOrder, SOOrder.isOrchestrationAllowed> e)
		{
			if (e.Row?.OrderType == null)
				return;

			e.NewValue = e.Row.IsOrchestrationAllowed ?? GetOrchestrationAllowedStatus(e.Row.OrderType);
		}

		protected virtual bool GetOrchestrationAllowedStatus(string orderType)
		{
			bool isAllowed = SelectFrom<SOOrderTypeOperation>
								.InnerJoin<SOOrderType>
									.On<SOOrderTypeOperation.FK.OrderType>
								.Where<SOOrderTypeOperation.orderType.IsEqual<@P.AsString.ASCII>
									.And<SOOrderTypeOperation.operation.IsEqual<SOOperation.issue>>
									.And<SOOrderTypeOperation.active.IsEqual<True>>
									.And<SOOrderTypeOperation.iNDocType.IsIn<INTranType.issue, INTranType.invoice>>
									.And<SOOrderType.requireShipping.IsEqual<True>>
									.And<SOOrderType.behavior.IsIn<SOBehavior.rM, SOBehavior.sO>>
									.And<SOOrderType.defaultOperation.IsEqual<SOOperation.issue>>>
							.View.ReadOnly.Select(Base, orderType).Any();

			return isAllowed;
		}

		public void _(Events.RowSelected<SOOrder> e)
		{
			if (e.Row == null)
				return;

			bool isOrchestrationAllowed = e.Row.IsOrchestrationAllowed == true;
			bool createShipmentEnabled = e.Row.OpenSiteCntr > 0;
			bool canOrchestrate = e.Row.OrchestrationStrategy != null
										&& e.Row.OrchestrationStrategy != OrchestrationStrategies.DoNotOrchestrate
										&& e.Row.OrchestrationStatus != OrchestrationStatus.Processed
										&& Base.Document.Cache.GetStatus(Base.Document.Current) != PXEntryStatus.Inserted
										&& isOrchestrationAllowed;

			orchestrateOrder.SetEnabled(createShipmentEnabled && canOrchestrate);

			bool isOrderOrchestrationAllowed = isOrchestrationAllowed && e.Row.WillCall != true;
			e.Cache.Adjust<PXUIFieldAttribute>(e.Row).For<SOOrder.orchestrationStatus>(a => { a.Visible = isOrchestrationAllowed; });
			e.Cache.Adjust<PXUIFieldAttribute>(e.Row).For<SOOrder.orchestrationStrategy>(a => { a.Enabled = isOrderOrchestrationAllowed; a.Visible = isOrchestrationAllowed; });

			bool isOrderOrchestrationEnabled = isOrderOrchestrationAllowed && e.Row.OrchestrationStrategy != OrchestrationStrategies.DoNotOrchestrate;
			e.Cache.Adjust<PXUIFieldAttribute>(e.Row).For<SOOrder.limitWarehouse>(a => { a.Enabled = isOrderOrchestrationEnabled; a.Visible = isOrchestrationAllowed; });
			e.Cache.Adjust<PXUIFieldAttribute>(e.Row).For<SOOrder.numberOfWarehouses>(a =>
			{
				a.Enabled = isOrderOrchestrationEnabled && e.Row.LimitWarehouse == true;
				a.Visible = isOrchestrationAllowed;
			});
		}

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.inventoryID> e)
			=> ResetLineOrchestration(e.Cache, e.Row);

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.uOM> e)
			=> ResetLineOrchestration(e.Cache, e.Row);

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.orderQty> e)
			=> ResetLineOrchestration(e.Cache, e.Row);

		protected virtual void ResetLineOrchestration(PXCache cache, SOLine line)
		{
			if (line.IsOrchestratedLine == true)
			{
				cache.SetValueExt<SOLine.isOrchestratedLine>(line, false);
				cache.SetValueExt<SOLine.orchestrationPlanID>(line, null);
			}
		}

		#endregion

		#region Methods Overrides

		public override void Initialize()
		{
			base.Initialize();
			Base.OnBeforePersist += BeforePersist;
		}

		protected virtual void BeforePersist(PXGraph obj)
		{
			var currentOrder = Base.Document.Current;
			if (currentOrder == null || currentOrder.KeepOrchestrationStatus == true)
				return;

			if (currentOrder.IsOrchestrationAllowed != true && currentOrder.OrchestrationStatus != OrchestrationStatus.None)
			{
				currentOrder.OrchestrationStatus = OrchestrationStatus.None;
				Base.Document.Update(currentOrder);
				return;
			}

			if (currentOrder.OrchestrationStatus == OrchestrationStatus.NewOrchestration)
				return;

			var linesToExclude = new Lazy<ICollection<SOLine>>(() => GetLinesToExclude());
			bool hasNewNotRestrictedLines = Base.Caches<SOLine>().Rows.Inserted.Union(Base.Caches<SOLine>().Rows.Updated)
											.Where(line => !IsRestrictedForOrchestration(line))
											.Except(linesToExclude.Value, Base.Caches<SOLine>().GetKeyComparer())
											.Any();

			if (currentOrder.IsOrchestrationAllowed == true && hasNewNotRestrictedLines)
			{
				currentOrder.OrchestrationStatus = OrchestrationStatus.NewOrchestration;
				Base.Document.Update(currentOrder);
			}
		}

		#endregion

		#region Protected Methods

		protected virtual void ValidateOrderForOrchestration()
		{
			if (Base.Document.Current.IsOrchestrationAllowed != true)
				throw new PXException(Messages.UnableToOrchestrateOrderForOrderType);
		}

		protected virtual int ComputeOrchestrationLines(bool silent = false)
		{
			int iRecordCounter = 0;

			Base.Caches<SOOrderOrchestrationLine>().Clear();
			Base.Caches<SOOrderOrchestrationSummaryLine>().Clear();

			var orchestrationLines = GetOrchestrationLines(silent);

			if (orchestrationLines.Count == 0)
				return iRecordCounter;

			foreach (SOOrderOrchestrationLine orchestrationLine in orchestrationLines)
			{
				orchestrationLine.RecordID = ++iRecordCounter;
				var line = OrderOrchestrationDetailLineView.Insert(orchestrationLine);
			}

			OrderOrchestrationDetailLineView.Cache.IsDirty = false;

			return iRecordCounter;
		}

		protected virtual void ComputeOrchestrationSummaryLines()
		{
			List<SOOrderOrchestrationLine> results = Base.Caches<SOOrderOrchestrationLine>().Rows.Inserted.ToList();

			if (results.Count == 0)
				return;

			int iRecordCounter = 0;

			foreach (SOOrderOrchestrationLine result in results.Where(r => r.SitePriority == 0 && r.IsSplitLine == false).Distinct(w => w.OrderLineNbr))
			{
				var orchestrationSplitLines = results.Where(r => r.OrderLineNbr == result.OrderLineNbr && (r.IsSplitLine == true || r.IsAllocated == true)).ToList();

				SOOrderOrchestrationSummaryLine line = new SOOrderOrchestrationSummaryLine
				{
					LineNbr = ++iRecordCounter,
					OrderLineNbr = result.OrderLineNbr,
					InventoryID = result.InventoryID,
					InventoryDescr = result.InventoryDescr,
					SiteCD = result.AltSiteCD,
					SiteDescr = result.AltSiteDescr,
					BaseUOM = result.BaseUOM,
					SalesUOM = result.SalesUOM,
					OrderQty = result.OrderQty,
					SplitQty = orchestrationSplitLines.Where(bl => bl.IsAllocated == false).Sum(bl => bl.LineQty),
					Splits = orchestrationSplitLines.Count,
					SplitDetails = string.Concat(orchestrationSplitLines.Select(bl => bl.AltSiteCD + " : " + bl.LineQty.ToFormattedString() + ", ")).TrimEnd(new char[] { ',', ' ' })
				};

				line = OrderOrchestrationSummariesView.Insert(line);
			}

			OrderOrchestrationSummariesView.Cache.IsDirty = false;
		}

		protected virtual List<SOOrderOrchestrationLine> GetOrchestrationLines(bool silent)
		{
			List<WarehouseInfo> warehouseInfo;
			List<OrderInventoryInfo> orderInventoryInfo = GetOrderInventoryInfo();

			if (!orderInventoryInfo.Where(i => i.IsAllocated == false).Any())
			{
				PXTrace.WriteInformation(Messages.NoOrderlinesFoundWithOpenUnallocatedQuantities);
				return new List<SOOrderOrchestrationLine>();
			}

			SOOrder order = Base.Document.Current;

			if (order.OrchestrationStrategy.Equals(OrchestrationStrategies.DestinationPriority))
				warehouseInfo = GetWarehouseInfoByZone(orderInventoryInfo, silent);
			else
				warehouseInfo = GetWarehouseInfo(orderInventoryInfo, silent);

			if (!warehouseInfo.Any() || !orderInventoryInfo.Any()
				|| order.LimitWarehouse == true && order.NumberOfWarehouses == 0)
				return new List<SOOrderOrchestrationLine>();

			var combos = GetWarehouseCombinations(warehouseInfo);

			List<WarehouseInfo> warehouse = FindSingleWarehouse(combos, warehouseInfo, orderInventoryInfo);

			if (warehouse.Any())
				return AssignAltWarehouses(warehouse);

			var warehouses = FindWarehouses(combos, warehouseInfo, orderInventoryInfo, order.NumberOfWarehouses);
			if (warehouses.Count == 0)
			{
				if (!silent)
					throw new PXException(Messages.InventoryInsufficientInAlternateWarehouse);

				PXTrace.WriteInformation(Messages.InventoryInsufficientInAlternateWarehouse);
				return new List<SOOrderOrchestrationLine>();
			}

			return AssignAltWarehouses(warehouses);
		}

		protected virtual List<SOOrderOrchestrationLine> AssignAltWarehouses(List<WarehouseInfo> warehouseInfo)
		{
			List<SOOrderOrchestrationLine> sOOrderOrchestrationLines = new List<SOOrderOrchestrationLine>();

			if (!warehouseInfo.Any())
				return sOOrderOrchestrationLines;

			foreach (SOLine soLine in GetAvailableSOLines())
			{
				IEnumerable<SOLineSplit> lineSplits = SelectSplits(soLine);
				IEnumerable<SOLineSplit> unAllocatedLineSplits = lineSplits.Where(i => i.IsAllocated == false);

				decimal? unAllocatedQty = unAllocatedLineSplits.Sum(i => i.BaseQty);

				if (unAllocatedQty == null || unAllocatedQty <= 0)
					continue;

				INUnit unit = INUnit.UK.ByInventory.Find(Base, soLine.InventoryID, soLine.UOM);

				//Add allocated lines
				foreach (SOLineSplit split in lineSplits.Where(l => l.IsAllocated == true))
				{
					sOOrderOrchestrationLines.Add(new SOOrderOrchestrationLine
					{
						OrderLineNbr = soLine.LineNbr,
						InventoryID = soLine.InventoryID,
						InventoryDescr = soLine.TranDesc,
						OrderQty = soLine.OpenQty,
						LineQty = split.OpenQty,
						AltSiteID = split.SiteID,
						SitePriority = 0,
						IsSplitLine = false,
						SalesUOM = soLine.UOM,
						IsAllocated = true
					});
				}

				decimal? balanceQty = unAllocatedQty;

				foreach (WarehouseInfo altWarehouse in warehouseInfo)
				{
					if (balanceQty <= 0)
						break;

					WarehouseInventoryDetails warehouseInventory = altWarehouse.InventoryDetails
																		.Where(x => x.InventoryID == soLine.InventoryID)
																		.FirstOrDefault();

					if (warehouseInventory == null
							|| warehouseInventory.QtyHardAvail <= 0
							|| (warehouseInventory.MaintainSafetyStock == true
								&& warehouseInventory.SafetyStock >= warehouseInventory.QtyHardAvail))
						continue;

					decimal? qtyAvailable = (warehouseInventory.MaintainSafetyStock == false)
													? warehouseInventory.QtyHardAvail
													: (warehouseInventory.QtyHardAvail - warehouseInventory.SafetyStock);

					decimal? newQty = (qtyAvailable >= balanceQty)
											? balanceQty
											: (qtyAvailable <= 0 ? 0 : qtyAvailable);

					if (newQty <= 0)
						continue;

					sOOrderOrchestrationLines.Add(new SOOrderOrchestrationLine
					{
						OrderLineNbr = soLine.LineNbr,
						InventoryID = soLine.InventoryID,
						InventoryDescr = soLine.TranDesc,
						OrderQty = soLine.OpenQty,
						LineQty = INUnitAttribute.ConvertValue(newQty.Value, unit, INPrecision.QUANTITY, viceVersa: true),
						AltSiteID = altWarehouse.SiteID,
						SitePriority = altWarehouse.SitePriority,
						IsSplitLine = true,
						SalesUOM = soLine.UOM,
						IsAllocated = false,
						PlanID = altWarehouse.PlanID
					});

					balanceQty -= newQty;

					altWarehouse.InventoryDetails.Where(i => i.InventoryID == soLine.InventoryID).ForEach(i => i.QtyHardAvail -= newQty);

					if (balanceQty <= 0)
						break;
				}

				sOOrderOrchestrationLines.Insert(0, new SOOrderOrchestrationLine
				{
					OrderLineNbr = soLine.LineNbr,
					InventoryID = soLine.InventoryID,
					InventoryDescr = soLine.TranDesc,
					OrderQty = soLine.OpenQty,
					LineQty = INUnitAttribute.ConvertValue(((soLine.BaseQty - unAllocatedQty) + balanceQty).Value, unit, INPrecision.QUANTITY, viceVersa: true),
					AltSiteID = soLine.SiteID,
					SitePriority = 0,
					IsSplitLine = false,
					SalesUOM = soLine.UOM,
					IsAllocated = false
				});
			}

			return sOOrderOrchestrationLines.OrderBy(line => line.OrderLineNbr).ToList();
		}

		protected virtual List<OrderInventoryInfo> GetOrderInventoryInfo()
		{
			IEnumerable<SOLine> orderLines = GetAvailableSOLines();

			List<OrderInventoryInfo> orderInventoryInfo = new List<OrderInventoryInfo>();

			if (orderLines == null || !orderLines.Any())
				return orderInventoryInfo;

			foreach (SOLine soLine in orderLines)
			{
				string baseUOM = InventoryItem.PK.Find(Base, soLine.InventoryID)?.BaseUnit;

				decimal? allocatedQty = SelectSplits(soLine).Where(i => i.IsAllocated == true).Sum(i => i.BaseQty);
				if (allocatedQty > 0)
				{
					orderInventoryInfo.Add(new OrderInventoryInfo
					{
						InventoryID = soLine.InventoryID,
						LineQty = allocatedQty,
						BaseUOM = baseUOM,
						IsAllocated = true
					});
				}

				decimal? unAllocatedQty = soLine.BaseQty - allocatedQty;

				if (unAllocatedQty == null || unAllocatedQty <= 0)
					continue;

				if (orderInventoryInfo.Exists(i => i.InventoryID == soLine.InventoryID && i.IsAllocated == false))
				{
					orderInventoryInfo.Where(i => i.InventoryID == soLine.InventoryID).ForEach(i => i.LineQty += unAllocatedQty);
				}
				else
				{
					orderInventoryInfo.Add(new OrderInventoryInfo
					{
						InventoryID = soLine.InventoryID,
						LineQty = unAllocatedQty,
						BaseUOM = baseUOM,
						IsAllocated = false
					});
				}
			}

			return orderInventoryInfo;
		}

		protected virtual void Orchestrate()
		{
			decimal orderTotal = Base.Document.Current.OrderTotal.Value;

			var summaryLines = OrderOrchestrationSummariesView.Select().AsEnumerable()
				.RowCast<SOOrderOrchestrationSummaryLine>()
				.OrderBy(o => o.LineNbr);
			foreach (SOOrderOrchestrationSummaryLine summaryLine in summaryLines)
			{
				SOLine soLine = GetAvailableSOLines().Select<SOLine>()
					.Where(l => l.LineNbr == summaryLine.OrderLineNbr)
					.FirstOrDefault();

				OrchestrateOrderLine(soLine);
			}

			decimal newOrderTotal = Base.Document.Current.OrderTotal.Value;

			if (orderTotal != newOrderTotal)
			{
				PXTrace.WriteInformation(Messages.OrderTotalMismatch, newOrderTotal, orderTotal);
				throw new PXException(Messages.OrderTotalMismatchCancelOrchestration);
			}

			Base.Document.Current.OrchestrationStatus = OrchestrationStatus.Processed;
			Base.Document.Current.KeepOrchestrationStatus = true;
			Base.Document.UpdateCurrent();
			Base.Save.Press();
		}

		protected virtual void OrchestrateFromTransactions()
		{
			int resultsCount = ComputeOrchestrationLines();
			if (resultsCount == 0)
				throw new PXException(Messages.NoOrchestrationLinesFound, Base.Document.Current.OrderType, Base.Document.Current.OrderNbr);

			IEnumerable<SOLine> soLines = GetAvailableSOLines();

			decimal orderTotal = Base.Document.Current.OrderTotal.Value;

			foreach (SOLine soLine in soLines)
				OrchestrateOrderLine(soLine);

			decimal newOrderTotal = Base.Document.Current.OrderTotal.Value;

			if (orderTotal != newOrderTotal)
				throw new PXException(Messages.OrderTotalMismatchCancelOrchestration);

			Base.Document.Current.OrchestrationStatus = OrchestrationStatus.Processed;
			Base.Document.Current.KeepOrchestrationStatus = true;
			Base.Document.UpdateCurrent();
			Base.Save.Press();
		}

		protected virtual void OrchestrateOrderLine(SOLine soLine)
		{
			List<SOOrderOrchestrationLine> orchestrationLines = Base.Caches<SOOrderOrchestrationLine>().Rows.Inserted
																	.Where(l => l.OrderLineNbr == soLine.LineNbr)
																	.OrderBy(l => l.RecordID)
																	.ToList();
			if (!orchestrationLines.Any())
				return;

			IEnumerable<SOLineSplit> unAllocatedLineSplits = SelectSplits(soLine).Where(i => i.IsAllocated == false);
			decimal? unallocatedTotalQty = unAllocatedLineSplits.Sum(i => i.Qty);

			if (unallocatedTotalQty == 0)
				return;

			decimal? qtyToBeSplit = unallocatedTotalQty;
			decimal? originalOrderQty = soLine.OpenQty;

			foreach (SOOrderOrchestrationLine line in orchestrationLines)
			{
				if (line.IsSplitLine == false)
					continue;

				SOLine newLine = PXCache<SOLine>.CreateCopy(soLine);
				newLine.OrderType = null;
				newLine.OrderNbr = null;
				newLine.LineNbr = null;
				newLine.Qty = 0;
				newLine.BaseQty = 0;
				newLine.OpenQty = 0;
				newLine.ShippedQty = 0;
				newLine.ClosedQty = 0;

				//Blanket-order/child order-specific fields
				newLine.BlanketType = null;
				newLine.BlanketNbr = null;
				newLine.BlanketLineNbr = null;
				newLine.BlanketSplitLineNbr = null;
				newLine.QtyOnOrders = 0m;
				newLine.BaseQtyOnOrders = 0m;
				newLine.ChildLineCntr = 0;
				newLine.OpenChildLineCntr = 0;

				newLine.SiteID = line.AltSiteID;
				newLine = Base.Transactions.Insert(newLine);

				newLine.OrderQty = line.LineQty;

				newLine = Base.Transactions.Update(newLine);

				newLine.IsOrchestratedLine = true;
				newLine.OrchestrationOriginalLineNbr = soLine.LineNbr;
				newLine.OrchestrationOriginalSiteID = soLine.OrchestrationOriginalSiteID ?? soLine.SiteID;
				newLine.OrchestrationPlanID = line.PlanID;

				newLine = Base.Transactions.Update(newLine);

				Base.Caches<SOLineSplit>().Rows.Inserted
						.Where(s => s.LineNbr == newLine.LineNbr)
						.ForEach(split =>
						{
							split.IsAllocated = true;
							split.IsOrchestratedLine = true;
							Base.splits.Update(split);
						});

				qtyToBeSplit -= line.LineQty;
			}

			if (qtyToBeSplit == 0 && originalOrderQty == unallocatedTotalQty)
			{
				Base.Transactions.Delete(soLine);
			}
			else
			{
				decimal? originAllocatedQty = originalOrderQty - unallocatedTotalQty;

				soLine.OrderQty = qtyToBeSplit == 0 ?
								originAllocatedQty :
								originAllocatedQty + qtyToBeSplit;

				if (soLine.OrderQty == originAllocatedQty)
				{
					soLine.IsOrchestratedLine = true;
				}

				Base.Transactions.Update(soLine);

				if (qtyToBeSplit > 0)
					throw new PXException(Messages.OrderOrchestrationFailed);
			}
		}

		protected virtual List<WarehouseInfo> GetWarehouseInfoByZone(List<OrderInventoryInfo> orderInventoryInfo, bool silent)
		{
			string zoneID = FindAltWarehouseZoneID();

			List<SOOrchestrationPlanLine> planDetails = SelectFrom<SOOrchestrationPlanLine>
														.InnerJoin<SOOrchestrationPlan>.On<SOOrchestrationPlan.planID.IsEqual<SOOrchestrationPlanLine.planID>>
														.InnerJoin<INSite>.On<INSite.siteID.IsEqual<SOOrchestrationPlanLine.targetSiteID>>
														.Where<SOOrchestrationPlan.isActive.IsEqual<True>
																.And<SOOrchestrationPlan.shippingZoneID.IsEqual<@P.AsString>>
																.And<INSite.active.IsEqual<True>>>.View.Select(Base, zoneID)
														.RowCast<SOOrchestrationPlanLine>().OrderBy(i => i.Priority).ToList();

			if (!planDetails.Any())
			{
				if (!silent)
					throw new PXException(Messages.NoOrchestrationPlanFound);

				PXTrace.WriteInformation(Messages.NoOrchestrationPlanFound);
				return new List<WarehouseInfo>();
			}

			return AllocateWarehousesFromPlan(orderInventoryInfo, planDetails);
		}

		protected virtual List<WarehouseInfo> GetWarehouseInfo(List<OrderInventoryInfo> orderInventoryInfo, bool silent)
		{
			List<WarehouseInfo> altWarehouseDetails = new List<WarehouseInfo>();
			Dictionary<int, SOOrchestrationPlanLine> uniquePlanLines = new Dictionary<int, SOOrchestrationPlanLine>();

			foreach (SOLine soLine in GetAvailableSOLines().Distinct(l => l.SiteID))
			{
				List<SOOrchestrationPlanLine> planLines = SelectFrom<SOOrchestrationPlanLine>
															.InnerJoin<SOOrchestrationPlan>.On<SOOrchestrationPlan.planID.IsEqual<SOOrchestrationPlanLine.planID>>
															.InnerJoin<INSite>.On<INSite.siteID.IsEqual<SOOrchestrationPlanLine.targetSiteID>>
															.Where<SOOrchestrationPlan.isActive.IsEqual<True>
																	.And<SOOrchestrationPlan.sourceSiteID.IsEqual<@P.AsInt>>
																	.And<INSite.active.IsEqual<True>>>.View.Select(Base, soLine.SiteID)
															.RowCast<SOOrchestrationPlanLine>().ToList();

				foreach (var line in planLines)
				{
					if (uniquePlanLines.TryGetValue(line.TargetSiteID.Value, out var existingLine))
					{
						existingLine.Priority = Math.Min(existingLine.Priority.Value, line.Priority.Value);
						existingLine.MaintainSaftyStock = existingLine.MaintainSaftyStock.Value || line.MaintainSaftyStock.Value;
					}
					else
					{
						uniquePlanLines.Add(line.TargetSiteID.Value, line);
					}
				}
			}

			if (!uniquePlanLines.Any())
			{
				if (!silent)
					throw new PXException(Messages.NoOrchestrationPlanFound);

				PXTrace.WriteInformation(Messages.NoOrchestrationPlanFound);
				return new List<WarehouseInfo>();
			}

			if (uniquePlanLines.Count > 0)
				altWarehouseDetails.AddRange(AllocateWarehousesFromPlan(orderInventoryInfo, uniquePlanLines.Values.OrderBy(i => i.Priority).ToList()));

			return altWarehouseDetails.OrderBy(w => w.SitePriority).ToList();
		}

		protected virtual List<WarehouseInfo> AllocateWarehousesFromPlan(List<OrderInventoryInfo> orderInventoryInfo, List<SOOrchestrationPlanLine> planDetails)
		{
			HashSet<string> seletedOrchestrationPlans = new HashSet<string>();
			List<WarehouseInfo> altWarehouseDetails = new List<WarehouseInfo>();
			foreach (SOOrchestrationPlanLine siteDetail in planDetails)
			{
				WarehouseInfo warehouseInfo = new WarehouseInfo
				{
					SiteID = siteDetail.TargetSiteID,
					SitePriority = siteDetail.Priority,
					InventoryDetails = new List<WarehouseInventoryDetails>(),
					PlanID = siteDetail.PlanID,
				};

				foreach (OrderInventoryInfo lineInfo in orderInventoryInfo.Where(i => i.IsAllocated == false))
				{
					if (altWarehouseDetails.Exists(i => i.SiteID == siteDetail.TargetSiteID &&
														i.InventoryDetails.Exists(l => l.InventoryID == lineInfo.InventoryID)))
						continue;

					var qtyHardAvail = SelectFrom<INSiteStatusByCostCenter>
											.Where<INSiteStatusByCostCenter.inventoryID.IsEqual<@P.AsInt>
												.And<INSiteStatusByCostCenter.siteID.IsEqual<@P.AsInt>>
												.And<INSiteStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>
												.And<INSiteStatusByCostCenter.qtyHardAvail.IsGreater<decimal0>>>
											 .View.Select(Base, lineInfo.InventoryID, siteDetail.TargetSiteID)
											 .RowCast<INSiteStatusByCostCenter>()
											 .FirstOrDefault()?.QtyHardAvail ?? 0;

					if (qtyHardAvail <= 0)
						continue;

					var safetyStock = SelectFrom<INItemSite>
											.Where<INItemSite.inventoryID.IsEqual<@P.AsInt>
												.And<INItemSite.siteID.IsEqual<@P.AsInt>>>
											.View.Select(Base, lineInfo.InventoryID, siteDetail.TargetSiteID)
											.RowCast<INItemSite>()
											.FirstOrDefault()?.SafetyStock ?? 0;

					if (siteDetail.MaintainSaftyStock == true && (qtyHardAvail - safetyStock) <= 0)
						continue;

					warehouseInfo.InventoryDetails.Add(new WarehouseInventoryDetails
					{
						SiteID = siteDetail.TargetSiteID,
						BaseUOM = lineInfo.BaseUOM,
						InventoryID = lineInfo.InventoryID,
						QtyHardAvail = qtyHardAvail,
						SafetyStock = safetyStock,
						MaintainSafetyStock = siteDetail.MaintainSaftyStock,
					});
				}

				if (warehouseInfo.InventoryDetails.Count > 0)
					altWarehouseDetails.Add(warehouseInfo);

				seletedOrchestrationPlans.Add(siteDetail.PlanID);
			}

			PXTrace.WriteInformation(Messages.SelectedOrchestrationPlans, string.Join(", ", seletedOrchestrationPlans));
			
			return altWarehouseDetails.OrderBy(w => w.SitePriority).ToList();
		}

		protected virtual string FindAltWarehouseZoneID()
		{
			string zoneID = Base.CurrentDocument.Current.ShipZoneID?.ToString();

			if (string.IsNullOrEmpty(zoneID))
			{
				SOShippingAddress shippingAddress = Base.Shipping_Address.Select();
				string countryID = shippingAddress?.CountryID;
				string stateID = shippingAddress?.State;

				if (countryID == null && stateID == null)
				{
					PXTrace.WriteInformation(Messages.MissingCountryState);
					return null;
				}

				if (stateID != null)
				{
					zoneID = SelectFrom<ShippingZoneLine>
								.Where<ShippingZoneLine.countryID.IsEqual<@P.AsString.ASCII>
									.And<ShippingZoneLine.stateID.IsEqual<@P.AsString>>>
								.View.Select(Base, countryID, stateID).RowCast<ShippingZoneLine>()
								?.FirstOrDefault()?.ZoneID;
				}

				if (zoneID == null && countryID != null)
				{
					zoneID = SelectFrom<ShippingZoneLine>
							   .Where<ShippingZoneLine.countryID.IsEqual<@P.AsString.ASCII>
								.And<ShippingZoneLine.stateID.IsNull>>
							   .View.Select(Base, countryID).RowCast<ShippingZoneLine>()
							   ?.FirstOrDefault()?.ZoneID;
				}

				if (zoneID == null && countryID != null)
				{
					if (stateID != null)
						PXTrace.WriteInformation(Messages.MissingShippingZoneForCountryState, countryID, stateID);
					else
						PXTrace.WriteInformation(Messages.MissingShippingZoneForCountry, countryID);
				}
			}

			return zoneID;
		}

		protected virtual IEnumerable<SOLine> GetAvailableSOLines()
		{
			if (Base.Document.Current == null)
				return Enumerable.Empty<SOLine>();

			bool anyRestricted = false;
			IEnumerable<SOLine> availableSOLines = Base.Transactions.Select().RowCast<SOLine>().AsEnumerable()
													.Where(line =>
													{
														bool restricted = IsRestrictedForOrchestration(line);
														if (restricted && !anyRestricted)
															PXTrace.WriteInformation(Messages.SkippedMarkedLines);

														anyRestricted |= restricted;
														return !restricted;
													});

			var linesToExclude = GetLinesToExclude();
			if (linesToExclude.Any())
				PXTrace.WriteInformation(Messages.SkippedLinkedLines);

			return availableSOLines.Except(linesToExclude, Base.Caches<SOLine>().GetKeyComparer());
		}

		protected virtual bool IsRestrictedForOrchestration(SOLine line)
		{
			return line.BaseQty == 0 || line.OpenQty == 0 || line.Operation != SOOperation.Issue
					|| line.IsStockItem != true || line.IsOrchestratedLine == true || line.BlanketNbr != null
					|| line.POCreate == true || line.IsSpecialOrder == true;
		}

		protected virtual ICollection<SOLine> GetLinesToExclude()
		{
			var linesToExclude = new SelectFrom<SOLineSplit>
					.Where<SOLineSplit.FK.Order.SameAsCurrent
						.And<SOLineSplit.shipmentNbr.IsNotNull
							.Or<SOLineSplit.pONbr.IsNotNull>
							.Or<SOLineSplit.pOReceiptNbr.IsNotNull>>>.View(Base)
					.Select<SOLineSplit>().AsEnumerable()
					.GroupBy(s => (s.OrderType, s.OrderNbr, s.LineNbr));

			return linesToExclude.Select(s => new SOLine { OrderType = s.Key.OrderType, OrderNbr = s.Key.OrderNbr, LineNbr = s.Key.LineNbr })
				.ToList();
		}

		protected virtual IEnumerable<SOLineSplit> SelectSplits(SOLine line)
		{
			return Base.splits.View.SelectMultiBound(new[] { line }).RowCast<SOLineSplit>().AsEnumerable().Where(i => i.PlanID != null);
		}

		#endregion

		#region Public Methods

		protected virtual List<WarehouseInfo> FindSingleWarehouse(List<List<int>> combos, List<WarehouseInfo> warehouseInfo, List<OrderInventoryInfo> orderInventoryInfo)
		{
			List<WarehouseInfo> candidate = new List<WarehouseInfo>();

			foreach (var combo in combos.Where(c => c.Count == 1).Select(w => w.FirstOrDefault()))
			{
				WarehouseInfo warehouse = warehouseInfo.Where(w => w.SiteID == combo).FirstOrDefault();

				int foundInventoryCount = 0;

				var unAllocatedOrders = orderInventoryInfo.Where(l => l.IsAllocated == false).ToList();
				foreach (OrderInventoryInfo orderInventoryitem in unAllocatedOrders)
				{
					WarehouseInventoryDetails invetoryItem = warehouse.InventoryDetails.Where(i => i.InventoryID == orderInventoryitem.InventoryID).FirstOrDefault();

					if (invetoryItem == null)
						break;

					var qty = invetoryItem.QtyHardAvail;

					if (invetoryItem.MaintainSafetyStock == true)
						qty -= invetoryItem.SafetyStock;

					if (qty >= orderInventoryitem.LineQty)
						foundInventoryCount++;
				}

				if (foundInventoryCount == unAllocatedOrders.Count)
				{
					candidate.Add(warehouse);
					break;
				}
			}

			return candidate;
		}

		protected virtual List<WarehouseInfo> FindWarehouses(List<List<int>> combos, List<WarehouseInfo> warehouseInfo, List<OrderInventoryInfo> orderInventoryInfo, int? warehouseLimit)
		{
			List<WarehouseInfo> candidates = new List<WarehouseInfo>();
			List<OrderInventoryInfo> unAllocOrderInventoryInfo = orderInventoryInfo.Where(x => x.IsAllocated == false).ToList();

			if (combos.Count == 0 || warehouseInfo.Count == 0 || unAllocOrderInventoryInfo.Count == 0)
				return candidates;

			if (warehouseLimit == null || warehouseLimit.GetValueOrDefault(0) == 0) warehouseLimit = 9999;

			foreach (var combo in combos.Where(c => c.Count > 1 && c.Count <= warehouseLimit))
			{
				int completedInventory = 0;

				for (int inventoryIndex = 0; inventoryIndex < unAllocOrderInventoryInfo.Count; inventoryIndex++)
				{
					decimal? lineQty = unAllocOrderInventoryInfo[inventoryIndex].LineQty;

					for (int wComboIndex = 0; wComboIndex < combo.Count; wComboIndex++)
					{
						WarehouseInfo warehouse = warehouseInfo.FirstOrDefault(w => w.SiteID == combo[wComboIndex]);
						WarehouseInventoryDetails invetoryItem = warehouse?.InventoryDetails.Where(i => i.InventoryID == unAllocOrderInventoryInfo[inventoryIndex].InventoryID).FirstOrDefault();

						if (invetoryItem == null || invetoryItem.QtyHardAvail == 0)
							continue;
						else
						{
							var qty = invetoryItem.QtyHardAvail;

							if (invetoryItem.MaintainSafetyStock == true)
								qty -= invetoryItem.SafetyStock;

							decimal? allocatedQty = qty <= lineQty ? qty : lineQty;
							lineQty -= allocatedQty;

							if (lineQty <= 0)
							{
								completedInventory++;
								break;
							}
						}
					}

					if (unAllocOrderInventoryInfo.Count == completedInventory)
					{
						candidates = warehouseInfo.Where(w => combo.Contains(w.SiteID.Value)).ToList();
						break;
					}
				}

				if (candidates.Any())
					break;
			}

			return candidates;
		}

		protected virtual List<List<int>> GetWarehouseCombinations(List<WarehouseInfo> warehouseInfo)
		{
			if (warehouseInfo.Count > LimitNumberOfWarehousesInAlgorithm)
				throw new PXException(Messages.LimitOfWarehousesInAlgorithmExceeded, LimitNumberOfWarehousesInAlgorithm);

			warehouseInfo = warehouseInfo.OrderByDescending(i => i.SitePriority).ToList();

			List<List<int>> results = new List<List<int>>();

			double count = Math.Pow(2, warehouseInfo.Count);

			for (int i = 1; i <= count - 1; i++)
			{
				string str = Convert.ToString(i, 2).PadLeft(warehouseInfo.Count, '0');

				List<int> result = new List<int>();

				for (int j = 0; j < str.Length; j++)
				{
					if (str[j] == '1')
						result.Add(warehouseInfo[j].SiteID.Value);
				}
				results.Add(result);
			}

			return results.OrderBy(x => x.Count).ToList();
		}

		#endregion
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;
using Counters = PX.Objects.IN.LSSelect.Counters;

using SiteLotSerial = PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.SiteLotSerial;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	[PXProtectedAccess(typeof(SOOrderLineSplittingExtension))]
	public abstract class SOOrderLineSplittingAllocatedExtension : PXGraphExtension<SOOrderLineSplittingExtension, SOOrderEntry>
	{
		protected virtual SOOrderItemAvailabilityExtension Availability => Base.FindImplementation<SOOrderItemAvailabilityExtension>();

		public bool IsAllocationEntryEnabled => Base.FindImplementation<SOOrderItemAvailabilityAllocatedExtension>().IsAllocationEntryEnabled;


		#region Protected Access
		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.LineCounters"/>
		[PXProtectedAccess] protected abstract Dictionary<SOLine, Counters> LineCounters { get; }

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.CurrentOperation"/>
		[PXProtectedAccess] protected abstract PXDBOperation CurrentOperation { get; }

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.LineCache"/>
		[PXProtectedAccess] protected abstract PXCache<SOLine> LineCache { get; }

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SplitCache"/>
		[PXProtectedAccess] protected abstract PXCache<SOLineSplit> SplitCache { get; }

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.OperationModeScope"/>
		[PXProtectedAccess] protected abstract IDisposable OperationModeScope(PXDBOperation alterCurrentOperation, bool restoreToNormal = false);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.ReadInventoryItem"/>
		[PXProtectedAccess] protected abstract PXResult<InventoryItem, INLotSerClass> ReadInventoryItem(int? inventoryID);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SetSplitQtyWithLine(TSplit, TLine)"/>
		[PXProtectedAccess] protected abstract void SetSplitQtyWithLine(SOLineSplit split, SOLine line);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SetLineQtyFromBase(TLine)"/>
		[PXProtectedAccess] protected abstract void SetLineQtyFromBase(SOLine line);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SelectLine(TSplit)"/>
		[PXProtectedAccess] protected abstract SOLine SelectLine(SOLineSplit split);

		/// Uses <seealso cref="SOOrderLineSplittingExtension.SelectAllSplits(SOLine, bool)"/>
		[PXProtectedAccess] protected abstract SOLineSplit[] SelectAllSplits(SOLine line, bool compareInventoryID = true);

		/// Uses <seealso cref="SOOrderLineSplittingExtension.SelectSplits(SOLineSplit, bool)"/>
		[PXProtectedAccess] protected abstract SOLineSplit[] SelectSplits(SOLineSplit split, bool excludeCompleted = true);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SelectSplitsReversed(TSplit)"/>
		[PXProtectedAccess] protected abstract SOLineSplit[] SelectSplitsReversed(SOLineSplit split);

		/// Uses <seealso cref="SOOrderLineSplittingExtension.SelectSplitsReversed(SOLineSplit, bool)"/>
		[PXProtectedAccess] protected abstract SOLineSplit[] SelectSplitsReversed(SOLineSplit split, bool excludeCompleted = true);

		/// Uses <seealso cref="SOOrderLineSplittingExtension.SelectSplitsReversedforTruncate(SOLineSplit, bool)"/>
		[PXProtectedAccess] protected abstract SOLineSplit[] SelectSplitsReversedforTruncate(SOLineSplit split, bool excludeCompleted = true);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.InvtMultModeScope(TLine)"/>
		[PXProtectedAccess] protected abstract IDisposable InvtMultModeScope(SOLine line);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.ForceLineSingleLotSerialPopulation(int?)"/>
		[PXProtectedAccess] protected abstract bool ForceLineSingleLotSerialPopulation(int? inventoryID);
		#endregion

		#region Event Handler Overrides
		#region SOOrder
		protected SOOrder _LastSelected;

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandler(AbstractEvents.IRowSelected{SOOrder})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowSelected<SOOrder> e,
			Action<AbstractEvents.IRowSelected<SOOrder>> base_EventHandler)
		{
			base_EventHandler(e);

			if (_LastSelected == null || !ReferenceEquals(_LastSelected, e.Row))
			{
				PXUIFieldAttribute.SetVisible<SOLineSplit.shipDate>(Base1.SplitCache, null, IsAllocationEntryEnabled && !Base1.IsBlanketOrder);
				PXUIFieldAttribute.SetVisible<SOLineSplit.isAllocated>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.completed>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.shippedQty>(SplitCache, null, IsAllocationEntryEnabled && !Base1.IsBlanketOrder);
				PXUIFieldAttribute.SetVisible<SOLineSplit.shipmentNbr>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.pOType>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.pONbr>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.pOReceiptNbr>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.pOSource>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.pOCreate>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.receivedQty>(SplitCache, null, IsAllocationEntryEnabled);
				PXUIFieldAttribute.SetVisible<SOLineSplit.refNoteID>(SplitCache, null, IsAllocationEntryEnabled);

				if (e.Row != null)
					_LastSelected = e.Row;
			}

			if (IsAllocationEntryEnabled)
				Base1.showSplits.SetEnabled(true);
		}
		#endregion
		#region SOLine
		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.EventHandlerInternal(AbstractEvents.IRowInserted{TLine})"/>
		[PXOverride]
		public void EventHandlerInternal(AbstractEvents.IRowInserted<SOLine> e,
			Action<AbstractEvents.IRowInserted<SOLine>> base_EventHandlerInternal)
		{
			if (e.Row == null)
				return;

			if (IsSplitRequired(e.Row))
			{
				base_EventHandlerInternal(e);
				return;
			}

			e.Cache.SetValue<SOLine.locationID>(e.Row, null);
			e.Cache.SetValue<SOLine.lotSerialNbr>(e.Row, null);
			e.Cache.SetValue<SOLine.expireDate>(e.Row, null);

			if (IsAllocationEntryEnabled && e.Row != null && e.Row.BaseOpenQty != 0m)
			{
				PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(e.Row.InventoryID);

				if (item != null && (e.Row.LineType.IsIn(SOLineType.Inventory, SOLineType.NonInventory) || Base1.IsBlanketOrder))
				{
					IssueAvailable(e.Row);
					Base1.UpdateParent(e.Row);
				}
			}

			Availability.Check(e.Row, e.Row.CostCenterID);
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.EventHandlerInternal(AbstractEvents.IRowUpdated{TLine})"/>
		[PXOverride]
		public void EventHandlerInternal(AbstractEvents.IRowUpdated<SOLine> e,
			Action<AbstractEvents.IRowUpdated<SOLine>> base_EventHandlerInternal)
		{
			if (e.Row == null)
				return;

			if (IsSplitRequired(e.Row, out InventoryItem ii)) //check condition
			{
				base_EventHandlerInternal(e);

				if (ii != null && (ii.KitItem == true || ii.StkItem == true))
					Availability.Check(e.Row, e.Row.CostCenterID);
			}
			else
			{
				e.Cache.SetValue<SOLine.locationID>(e.Row, null);
				e.Cache.SetValue<SOLine.lotSerialNbr>(e.Row, null);
				e.Cache.SetValue<SOLine.expireDate>(e.Row, null);

				if (IsAllocationEntryEnabled)
				{
					PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(e.Row.InventoryID);

					if (e.OldRow != null && (!e.Cache.ObjectsEqual<SOLine.inventoryID, SOLine.subItemID, SOLine.invtMult, SOLine.uOM, SOLine.projectID, SOLine.taskID, SOLine.costCenterID>(e.Row, e.OldRow)
						|| (e.Row.SiteID != e.OldRow.SiteID && (e.Row.Operation == SOOperation.Issue || e.OldRow.SiteID == null))))
					{
						Base1.RaiseRowDeleted(e.OldRow);
						Base1.RaiseRowInserted(e.Row);
					}
					else if (e.OldRow != null && e.Row.SiteID != e.OldRow.SiteID && e.Row.Operation == SOOperation.Receipt)
					{
						foreach (SOLineSplit split in SelectSplits(SOLineSplit.FromSOLine(e.Row)))
						{
							split.SiteID = e.Row.SiteID;
							SplitCache.Update(split);
						}
					}
					else if (item != null && (e.Row.LineType.IsIn(SOLineType.Inventory, SOLineType.NonInventory) || Base1.IsBlanketOrder))
					{
						// prevent setting null to quantity from mobile app
						if (Base.IsMobile && e.Row.OrderQty == null)
						{
							e.Row.OrderQty = e.OldRow.OrderQty;
						}

						//ConfirmShipment(), CorrectShipment() use SuppressedMode and never end up here.
						//OpenQty is calculated via formulae, ExternalCall is used to eliminate duplicating formula arguments here
						//direct OrderQty for AddItem()
						if (!e.Cache.ObjectsEqual<SOLine.orderQty, SOLine.completed>(e.Row, e.OldRow))
						{
							e.Row.BaseOpenQty = INUnitAttribute.ConvertToBase(e.Cache, e.Row.InventoryID, e.Row.UOM, e.Row.OpenQty.Value, e.Row.BaseOpenQty, INPrecision.QUANTITY);

							//mimic behavior of Shipment Confirmation where at least one schedule will always be present for processed line
							//but additional schedules will never be created and thus should be truncated when ShippedQty > 0
							if (e.Row.Completed == true && e.OldRow.Completed == false)
							{
								CompleteSchedules(e.Row);
								Base1.UpdateParent(e.Row);
							}
							else if (e.Row.Completed == false && e.OldRow.Completed == true)
							{
								UncompleteSchedules(e.Row);
								Base1.UpdateParent(e.Row);
							}
							else if (e.Row.BaseOpenQty > e.OldRow.BaseOpenQty)
							{
								IssueAvailable(e.Row, e.Row.BaseOpenQty.Value - e.OldRow.BaseOpenQty.Value);
								Base1.UpdateParent(e.Row);
							}
							else if (e.Row.BaseOpenQty < e.OldRow.BaseOpenQty)
							{
								TruncateSchedules(e.Row, e.OldRow.BaseOpenQty.Value - e.Row.BaseOpenQty.Value);
								Base1.UpdateParent(e.Row);
							}
						}

						if (!e.Cache.ObjectsEqual<SOLine.pOCreate, SOLine.pOSource, SOLine.vendorID, SOLine.pOSiteID>(e.Row, e.OldRow))
						{
							foreach (SOLineSplit split in SelectSplits(SOLineSplit.FromSOLine(e.Row)))
							{
								if (split.IsAllocated == false && split.Completed == false && split.PONbr == null)
								{
									SOLineSplit splitUpd = PXCache<SOLineSplit>.CreateCopy(split);
									splitUpd.POCreate = e.Row.POCreate;
									splitUpd.POSource = e.Row.POSource;
									splitUpd.VendorID = e.Row.VendorID;
									splitUpd.POSiteID = e.Row.POSiteID;

									SplitCache.Update(splitUpd);
								}
							}
						}

						if (e.Row.ShipDate != e.OldRow.ShipDate ||
							(e.Row.ShipComplete != e.OldRow.ShipComplete && e.Row.ShipComplete != SOShipComplete.BackOrderAllowed))
						{
							foreach (SOLineSplit split in SelectSplits(SOLineSplit.FromSOLine(e.Row)))
							{
								split.ShipDate = e.Row.ShipDate;

								SplitCache.Update(split);
							}
						}
					}
				}
				else if (e.OldRow != null && e.OldRow.InventoryID != e.Row.InventoryID)
					Base1.RaiseRowDeleted(e.OldRow);

				Availability.Check(e.Row, e.Row.CostCenterID);
			}
		}

		protected virtual void SOLine_SiteID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			SOLine row = (SOLine)e.Row;
			if (row.POCreated == true && (e.NewValue as int?) != row.SiteID)
			{
				foreach (SOLineSplit split in SelectSplits(SOLineSplit.FromSOLine(row)))
				{
					if (split != null && (split.ReceivedQty > 0 || split.PONbr != null))
					{
						INSite inSite = INSite.PK.Find(Base, row.SiteID);
						e.NewValue = inSite.SiteCD;
						throw new PXSetPropertyException<SOLine.siteID>(Messages.ReceivedLineWarehouseUpdating, split.PONbr);
					}
				}
			}
		}
		#endregion
		#region SOLineSplit
		protected virtual void SOLineSplit_SiteID_Updated(Events.FieldUpdated<SOLineSplit, SOLineSplit.siteID> e)
		{
			if (e.Row.Operation == SOOperation.Receipt)
			{
				e.Row.ToSiteID = e.Row.SiteID;
			}
		}

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandler(AbstractEvents.IRowSelected{SOLineSplit})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowSelected<SOLineSplit> e,
			Action<AbstractEvents.IRowSelected<SOLineSplit>> base_EventHandler)
		{
			base_EventHandler(e);

			if (e.Row != null)
			{
				var soline = PXParentAttribute.SelectParent<SOLine>(e.Cache, e.Row);
				PXUIFieldAttribute.SetEnabled<SOLineSplit.isAllocated>(e.Cache, e.Row, AllowToManualAllocate(soline, e.Row));
			}
		}

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandler(AbstractEvents.IRowInserting{SOLineSplit})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowInserting<SOLineSplit> e,
			Action<AbstractEvents.IRowInserting<SOLineSplit>> base_EventHandler)
		{
			base_EventHandler(e);

			if (!Base1.IsLSEntryEnabled && IsAllocationEntryEnabled)
			{
				if (!e.ExternalCall && CurrentOperation == PXDBOperation.Update)
				{
					bool isDropShipNotLegacy = IsDropShipNotLegacy(e.Row);
					if (isDropShipNotLegacy)
					{
						var linksExt = Base.FindImplementation<PurchaseSupplyBaseExt>();
						linksExt.FillInsertingSchedule(e.Cache, e.Row);
					}

					SOLineSplit sameSplit = TryUpdateSameSchedule(e.Cache, e.Row);
					if (sameSplit != null)
					{
						e.Cancel = true;
						e.Cache.Adjust<PXLineNbrAttribute>().For<SOLineSplit.splitLineNbr>(a => a.ClearLastDefaultValue());
					}
				}

				if (e.Row.InventoryID == null || string.IsNullOrEmpty(e.Row.UOM))
				{
					e.Cancel = true;
					e.Cache.Adjust<PXLineNbrAttribute>().For<SOLineSplit.splitLineNbr>(a => a.ClearLastDefaultValue());
				}
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.EventHandler(AbstractEvents.IRowInserted{TSplit})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowInserted<SOLineSplit> e,
			Action<AbstractEvents.IRowInserted<SOLineSplit>> base_EventHandler)
		{
			base_EventHandler(e);

			if (IsAllocationEntryEnabled)
			{
				if (Base1.SuppressedMode == false && e.Row.IsAllocated == true || !string.IsNullOrEmpty(e.Row.LotSerialNbr) && e.Row.IsAllocated != true)
				{
					AllocatedUpdated(e.Row, e.ExternalCall);

					e.Cache.RaiseExceptionHandling<SOLineSplit.qty>(e.Row, null, null);

					Availability.Check(e.Row, e.Row.CostCenterID);
				}
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.EventHandler(AbstractEvents.IRowUpdated{TSplit})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowUpdated<SOLineSplit> e,
			Action<AbstractEvents.IRowUpdated<SOLineSplit>> base_EventHandler)
		{
			base_EventHandler(e);

			if (Base1.SuppressedMode == false && IsAllocationEntryEnabled)
			{
				if (e.Row.IsAllocated != e.OldRow.IsAllocated || e.Row.POLineNbr != e.OldRow.POLineNbr && e.Row.POLineNbr == null && e.Row.IsAllocated == false)
				{
					if (e.Row.IsAllocated == true)
					{
						AllocatedUpdated(e.Row, e.ExternalCall);

						e.Cache.RaiseExceptionHandling<SOLineSplit.qty>(e.Row, null, null);

						Availability.Check(e.Row, e.Row.CostCenterID);
					}
					else
					{
						SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(e.Row);
						//clear link to created transfer
						e.Row.ClearSOReferences();
						e.Row.LotSerialNbr = null;
						using (Base1.SuppressedModeScope(true))
						{
							e.Cache.RaiseRowUpdated(e.Row, copy);

							MergeSplitsWhenDeallocated(e.Row);
						}
					}
				}

				if (!string.Equals(e.Row.LotSerialNbr, e.OldRow.LotSerialNbr, StringComparison.OrdinalIgnoreCase))
				{
					if (e.Row.LotSerialNbr != null)
					{
						LotSerialNbrUpdated(e.Row, e.ExternalCall);

						e.Cache.RaiseExceptionHandling<SOLineSplit.qty>(e.Row, null, null);

						Availability.Check(e.Row, e.Row.CostCenterID); //???
					}
					else
					{
						foreach (SOLineSplit siblingSplit in SelectSplitsReversed(e.Row))
						{
							if (siblingSplit.SplitLineNbr == e.Row.SplitLineNbr && SchedulesEqual(siblingSplit, e.Row, PXDBOperation.Update))
							{
								SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(siblingSplit);
								e.Row.IsAllocated = false;
								e.Cache.RaiseFieldUpdated<SOLineSplit.isAllocated>(e.Row, e.Row.IsAllocated);
								e.Cache.RaiseRowUpdated(siblingSplit, copy);
							}
						}
					}
				}
			}
		}

		private void MergeSplitsWhenDeallocated(SOLineSplit mainSplit)
		{
			if (!MergeEqualSplits(mainSplit)) return;

			// try to convert to sales UOM if needed and then start new iteration of merging
			SOLine line = SelectLine(mainSplit);
			if (line == null || string.Equals(mainSplit.UOM, line.UOM, StringComparison.OrdinalIgnoreCase)) return;

			var item = ReadInventoryItem(mainSplit.InventoryID);
			INUnit salesUnit = INUnit.UK.ByInventory.Find(Base, mainSplit.InventoryID, line.UOM);
			if (!Base1.UseBaseUnitInSplit(mainSplit, line, item) && UseBaseUnitRemainder(item, salesUnit)
				&& string.Equals(mainSplit.UOM, ((InventoryItem)item).BaseUnit, StringComparison.OrdinalIgnoreCase)
				&& mainSplit.Qty % salesUnit.UnitRate == 0m)
			{
				SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(mainSplit);
				mainSplit.UOM = line.UOM;
				SetSplitQtyWithLine(mainSplit, line);
				SplitCache.RaiseFieldUpdated<SOLineSplit.uOM>(mainSplit, copy.UOM);
				SplitCache.RaiseFieldUpdated<SOLineSplit.qty>(mainSplit, copy.Qty);
				SplitCache.RaiseRowUpdated(mainSplit, copy);

				MergeEqualSplits(mainSplit);
			}
		}

		private bool MergeEqualSplits(SOLineSplit mainSplit)
		{
			bool merged = false;
			foreach (SOLineSplit siblingSplit in SelectSplitsReversed(mainSplit)
				.Where(siblingSplit => siblingSplit.SplitLineNbr != mainSplit.SplitLineNbr
									&& SchedulesEqual(siblingSplit, mainSplit, PXDBOperation.Update)))
			{
				SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(mainSplit);

				mainSplit.BaseQty += siblingSplit.BaseQty;
				SetSplitQtyWithLine(mainSplit, null);

				SplitCache.Delete(siblingSplit);

				SplitCache.RaiseFieldUpdated<SOLineSplit.qty>(mainSplit, copy.Qty);
				SplitCache.RaiseRowUpdated(mainSplit, copy);

				RefreshViewOf(SplitCache);
				merged = true;
			}
			return merged;
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.EventHandlerQty(AbstractEvents.IFieldVerifying{TSplit, IBqlField, decimal?})"/>
		[PXOverride]
		public void EventHandlerQty(AbstractEvents.IFieldVerifying<SOLineSplit, IBqlField, decimal?> e,
			Action<AbstractEvents.IFieldVerifying<SOLineSplit, IBqlField, decimal?>> base_EventHandlerQty)
		{
			if (IsAllocationEntryEnabled)
				e.NewValue = Base1.VerifySNQuantity(e.Cache, e.Row, e.NewValue, nameof(SOLineSplit.qty));
			else
				base_EventHandlerQty(e);
		}

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandlerUOM(AbstractEvents.IFieldDefaulting{SOLineSplit, IBqlField, string})"/>
		[PXOverride]
		public void EventHandlerUOM(AbstractEvents.IFieldDefaulting<SOLineSplit, IBqlField, string> e,
			Action<AbstractEvents.IFieldDefaulting<SOLineSplit, IBqlField, string>> base_EventHandlerUOM)
		{
			if (!IsAllocationEntryEnabled)
			{
				base_EventHandlerUOM(e);
			}
			else
			{
				PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(e.Row.InventoryID);
				if (item != null && ((INLotSerClass)item).LotSerTrack == INLotSerTrack.SerialNumbered
					&& Base.Transactions.Current?.IsSpecialOrder != true)
				{
					e.NewValue = ((InventoryItem)item).BaseUnit;
					e.Cancel = true;
				}
			}
		}


		protected virtual bool AllocatedUpdated(SOLineSplit split, bool externalCall)
		{
			INLotSerClass lotSerClass = ReadInventoryItem(split.InventoryID);
			if (INLotSerialNbrAttribute.IsTrack(lotSerClass, split.TranType, split.InvtMult)
				&& split.LotSerialNbr != null)
			{
				LotSerialNbrUpdated(split, externalCall);
				return true;
			}
			else
			{
				var accum = new SiteStatusByCostCenter
				{
					InventoryID = split.InventoryID,
					SiteID = split.SiteID,
					SubItemID = split.SubItemID,
					CostCenterID = split.CostCenterID
				};
				accum = PXCache<SiteStatusByCostCenter>.Insert(Base, accum);
				accum = PXCache<SiteStatusByCostCenter>.CreateCopy(accum);

				var stat = INSiteStatusByCostCenter.PK.Find(Base, split.InventoryID, split.SubItemID, split.SiteID, split.CostCenterID);
				if (stat != null)
				{
					accum.QtyAvail += stat.QtyAvail;
					accum.QtyHardAvail += stat.QtyHardAvail;
				}
				if (accum.QtyHardAvail < 0m)
				{
					BreakupAllocatedSplit(split, accum.QtyHardAvail, false);
					return true;
				}
			}
			return false;
		}

		protected virtual bool UseBaseUnitRemainder(InventoryItem item, INUnit unit)
			=> !Base1.IsBlanketOrder && item.DecimalSalesUnit == false
				&& unit?.UnitMultDiv == MultDiv.Multiply && unit.UnitRate > 1m;

		public virtual void BreakupAllocatedSplit(SOLineSplit split, decimal? negQtyHardAvail, bool lotSerialUpdate, SOLineSplit splitCopy = null)
		{
			if (Blanket.ChildOrderCreationFromBlanketScope.IsActive)
				return;

			SOLineSplit copy = splitCopy ?? PXCache<SOLineSplit>.CreateCopy(split);
			decimal? allocQty = split.BaseQty + negQtyHardAvail;

			if (allocQty <= 0m)
			{
				split.IsAllocated = false;
				if (!lotSerialUpdate)
				{
					SplitCache.RaiseExceptionHandling<SOLineSplit.isAllocated>(split, true,
						new PXSetPropertyException<SOLineSplit.isAllocated>(IN.Messages.Inventory_Negative2));
				}
				SplitCache.RaiseFieldUpdated<SOLineSplit.isAllocated>(split, copy.IsAllocated);

				if (lotSerialUpdate)
				{
					split.LotSerialNbr = null;
					UpdateParentAfterLotSerialNbrCleared(split);
					SplitCache.RaiseExceptionHandling<SOLineSplit.lotSerialNbr>(split, null,
						new PXSetPropertyException<SOLineSplit.lotSerialNbr>(IN.Messages.Inventory_Negative2));
					SplitCache.RaiseFieldUpdated<SOLineSplit.lotSerialNbr>(split, copy.LotSerialNbr);
				}

				using (Base1.SuppressedModeScope(true))
				{
					SplitCache.RaiseRowUpdated(split, copy);
				}
				return;
			}
			decimal? notAllocQty = -negQtyHardAvail;
			InventoryItem item = ReadInventoryItem(split.InventoryID);
			INUnit unit = INUnit.UK.ByInventory.Find(Base, split.InventoryID, split.UOM);
			bool useBaseUomRemainder = !string.Equals(split.UOM, item.BaseUnit, StringComparison.OrdinalIgnoreCase)
				&& UseBaseUnitRemainder(item, unit) && allocQty % unit.UnitRate != 0m;

			if (useBaseUomRemainder)
			{
				decimal allocSalesUomQty = Math.Floor(allocQty / unit.UnitRate ?? 0m);
				if (allocSalesUomQty == 0m)
				{
					// if we can allocate zero in sales uom we convert the allocation to base uom
					split.UOM = item.BaseUnit;
					split.BaseQty = allocQty;
				}
				else
				{
					// else we allocate in sales uom
					split.BaseQty = allocSalesUomQty * unit.UnitRate;
				}

				SetSplitQtyWithLine(split, null);
				SplitCache.RaiseFieldUpdated<SOLineSplit.qty>(split, copy.Qty);
				SplitCache.RaiseFieldUpdated<SOLineSplit.isAllocated>(split, copy.IsAllocated);

				using (Base1.SuppressedModeScope(true))
				{
					SplitCache.RaiseRowUpdated(split, copy);
					decimal? allocQtyRemainder = allocQty - split.BaseQty;
					if (allocQtyRemainder != 0m)
					{
						// and then allocate remainder in base uom
						SOLineSplit allocBaseUomSplit = PXCache<SOLineSplit>.CreateCopy(copy);
						allocBaseUomSplit.UOM = item.BaseUnit;
						allocBaseUomSplit = InsertAllocationRemainder(allocBaseUomSplit, allocQtyRemainder, true);
					}

					decimal notAllocSalesUomQty = Math.Floor(notAllocQty / unit.UnitRate ?? 0m);
					if (notAllocSalesUomQty != 0m)
					{
						// then insert not allocated remainder in sales uom
						SOLineSplit notAllocSalesUomSplit = PXCache<SOLineSplit>.CreateCopy(copy);
						if (lotSerialUpdate)
						{
							notAllocSalesUomSplit.LotSerialNbr = null;
						}
						notAllocSalesUomSplit = InsertAllocationRemainder(notAllocSalesUomSplit, notAllocSalesUomQty * unit.UnitRate, false);
					}
					decimal? notAllocQtyRemainder = notAllocQty - notAllocSalesUomQty * unit.UnitRate;
					if (notAllocQtyRemainder != 0m)
					{
						// then insert not allocated remainder in base uom
						SOLineSplit notAllocBaseUomSplit = PXCache<SOLineSplit>.CreateCopy(copy);
						notAllocBaseUomSplit.UOM = item.BaseUnit;
						if (lotSerialUpdate)
						{
							notAllocBaseUomSplit.LotSerialNbr = null;
						}
						notAllocBaseUomSplit = InsertAllocationRemainder(notAllocBaseUomSplit, notAllocQtyRemainder, false);
					}
				}
			}
			else
			{
				split.BaseQty = allocQty;
				SetSplitQtyWithLine(split, null);
				SplitCache.RaiseFieldUpdated<SOLineSplit.qty>(split, copy.Qty);
				SplitCache.RaiseFieldUpdated<SOLineSplit.isAllocated>(split, copy.IsAllocated);

				using (Base1.SuppressedModeScope(true))
				{
					SplitCache.RaiseRowUpdated(split, copy);

					if (split.IsAllocated == true)
					{
						if (lotSerialUpdate)
							copy.LotSerialNbr = null;

						copy = InsertAllocationRemainder(copy, notAllocQty, false);
					}
				}
			}

			RefreshViewOf(SplitCache);
		}

		protected virtual bool LotSerialNbrUpdated(SOLineSplit split, bool externalCall)
		{
			var accum = new SiteLotSerial
			{
				InventoryID = split.InventoryID,
				SiteID = split.SiteID,
				LotSerialNbr = split.LotSerialNbr
			};
			accum = PXCache<SiteLotSerial>.Insert(Base, accum);
			accum = PXCache<SiteLotSerial>.CreateCopy(accum);

			PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(split.InventoryID);

			var siteLotSerial = INSiteLotSerial.PK.Find(Base, split.InventoryID, split.SiteID, split.LotSerialNbr);
			if (siteLotSerial != null)
			{
				accum.QtyAvail += siteLotSerial.QtyAvail;
				accum.QtyHardAvail += siteLotSerial.QtyHardAvail;
			}

			//Serial-numbered items
			if (INLotSerialNbrAttribute.IsTrackSerial(item, split.TranType, split.InvtMult) && split.LotSerialNbr != null)
			{
				SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(split);
				if (siteLotSerial != null && siteLotSerial.QtyAvail > 0 && siteLotSerial.QtyHardAvail > 0)
				{
					if (split.Operation != SOOperation.Receipt)
					{
						split.BaseQty = 1;
						SetSplitQtyWithLine(split, null);
						split.IsAllocated = true;
					}
					else
					{
						split.IsAllocated = false;
						SplitCache.RaiseExceptionHandling<SOLineSplit.lotSerialNbr>(split, null,
							new PXSetPropertyException(PXMessages.LocalizeFormatNoPrefixNLA(IN.Messages.SerialNumberAlreadyReceived,
								((InventoryItem)item).InventoryCD,
								split.LotSerialNbr)));
					}
				}
				else
				{
					if (split.Operation != SOOperation.Receipt)
					{
						if (externalCall)
						{
							split.IsAllocated = false;
							split.LotSerialNbr = null;
							UpdateParentAfterLotSerialNbrCleared(split);
							SplitCache.RaiseExceptionHandling<SOLineSplit.lotSerialNbr>(split, null,
								new PXSetPropertyException(IN.Messages.Inventory_Negative2));

							if (split.IsAllocated == true)
								return false;
						}
					}
					else
					{
						split.BaseQty = 1;
						SetSplitQtyWithLine(split, null);
					}
				}
				SplitCache.RaiseFieldUpdated<SOLineSplit.qty>(split, copy.Qty);
				SplitCache.RaiseFieldUpdated<SOLineSplit.isAllocated>(split, copy.IsAllocated);

				bool needNewSplit = copy.BaseQty > 1m;
				using (Base1.SuppressedModeScope(needNewSplit))
				{
					SplitCache.RaiseRowUpdated(split, copy);

					if (needNewSplit)
					{
						if (split.IsAllocated == true || (split.IsAllocated != true && split.Operation == SOOperation.Receipt))
						{
							copy.LotSerialNbr = null;
							copy = InsertAllocationRemainder(copy, copy.BaseQty - split.BaseQty, false);

							if (Base1.IsLotSerialRequired)
							{
								//because we are now using SuppressedMode need to adjust Unassigned Quantity
								SOLine parent = PXParentAttribute.SelectParent<SOLine>(SplitCache, copy);
								if (parent != null && IsLotSerialItem(parent))
								{
									parent.UnassignedQty += copy.BaseQty;
									LineCache.MarkUpdated(parent, assertError: true);
								}
							}
						}
					}
				}

				if (needNewSplit)
				{
					RefreshViewOf(SplitCache);
					return true;
				}
			}
			//Lot-numbered items
			else if (INLotSerialNbrAttribute.IsTrack(item, split.TranType, split.InvtMult) && split.LotSerialNbr != null && !INLotSerialNbrAttribute.IsTrackSerial(item, split.TranType, split.InvtMult))
			{
				if (split.BaseQty > 0m)
				{
					//Lot/Serial Nbr. selected on non-allocated line. Trying to allocate line first. Verification of Qty. available for allocation will be performed on the next pass-through
					if (split.IsAllocated == false)
					{
						if ((siteLotSerial == null || siteLotSerial.QtyHardAvail <= 0 || accum.QtyHardAvail <= 0m) && split.Operation != SOOperation.Receipt)
						{
							if (externalCall)
							{
								SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(split);
								bool res = NegativeInventoryError(split);
								using (Base1.SuppressedModeScope(true))
								{
									SplitCache.RaiseRowUpdated(split, copy);
								}
								return res;
							}
						}
						else
						{
							SOLineSplit copy = PXCache<SOLineSplit>.CreateCopy(split);
							split.IsAllocated = true;
							SplitCache.RaiseFieldUpdated<SOLineSplit.isAllocated>(split, copy.IsAllocated);
							SplitCache.RaiseRowUpdated(split, copy);
						}
						return true;
					}

					//Lot/Serial Nbr. selected on allocated line. Available Qty. verification procedure 
					if (split.IsAllocated == true)
					{
						if (split.Operation != SOOperation.Receipt && accum.QtyHardAvail < 0m)
						{
							BreakupAllocatedSplit(split, accum.QtyHardAvail, true);
						}
						return true;
					}
				}
			}
			return false;
		}

		private void UpdateParentAfterLotSerialNbrCleared(SOLineSplit split)
		{
			if (ForceLineSingleLotSerialPopulation(split.InventoryID))
			{
				var line = SelectLine(split);
				if (line != null)
				{
					LineCounters.Remove(line);
					Base1.UpdateParent(line);
				}
			}
		}

		#endregion
		#endregion

		#region Action Overrides
		/// Overrides <seealso cref="SOOrderLineSplittingExtension.ShowSplits(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ShowSplits(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ShowSplits)
		{
			SOLine currentSOLine = Base1.LineCurrent;

			if (IsAllocationEntryEnabled)
			{
				if (currentSOLine != null &&
					currentSOLine.POCreate == true &&
					currentSOLine.IsLegacyDropShip != true &&
					currentSOLine.POSource.IsIn(INReplenishmentSource.DropShipToOrder, INReplenishmentSource.BlanketDropShipToOrder))
				{
					if (!IsLotSerialsAllowedForDropShipLine(currentSOLine))
					{
						var inventory = InventoryItem.PK.Find(Base, currentSOLine.InventoryID);
						throw new PXSetPropertyException(Messages.BinLotSerialEntryDisabledDS, inventory.InventoryCD);
					}
				}
			}

			return base_ShowSplits(adapter);
		}
		#endregion

		#region Method Overrides
		#region UpdateParent helper
		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.UpdateParent(TLine)"/>
		[PXOverride]
		public void UpdateParent(SOLine line,
			Action<SOLine> base_UpdateParent)
		{
			if (line != null && line.RequireShipping == true && !IsSplitRequired(line))
			{
				Base1.UpdateParent(line, null, null, out _);
			}
			else
			{
				base_UpdateParent(line);
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.UpdateParent(TSplit, TSplit)"/>
		[PXOverride]
		public SOLine UpdateParent(SOLineSplit newSplit, SOLineSplit oldSplit,
			Func<SOLineSplit, SOLineSplit, SOLine> base_UpdateParent)
		{
			SOLineSplit anySplit = newSplit ?? oldSplit;
			SOLine line = (SOLine)LSParentAttribute.SelectParent(SplitCache, anySplit, typeof(SOLine));

			if (line != null && line.RequireShipping == true)
			{
				if (anySplit != null && anySplit.InventoryID == line.InventoryID)
				{
					SOLine oldLine = PXCache<SOLine>.CreateCopy(line);

					Base1.UpdateParent(
						line,
						newSplit?.Completed == false ? newSplit : null,
						oldSplit?.Completed == false ? oldSplit : null,
						out decimal baseQty);

					using (InvtMultModeScope(line))
					{
						if (Base1.IsLotSerialRequired && newSplit != null)
						{
							if (IsLotSerialItem(newSplit))
								line.UnassignedQty = SelectSplits(newSplit).Where(s => s.LotSerialNbr == null).Sum(s => s.BaseQty);
							else
								line.UnassignedQty = 0m;
						}

						line.BaseQty = baseQty + line.BaseClosedQty;
						SetLineQtyFromBase(line);
					}

					LineCache.MarkUpdated(line, assertError: true);

					if (line.Qty != oldLine.Qty)
						LineCache.RaiseFieldUpdated<SOLine.orderQty>(line, oldLine.Qty);

					if (line.LotSerialNbr != oldLine.LotSerialNbr)
						LineCache.RaiseFieldUpdated<SOLine.lotSerialNbr>(line, oldLine.LotSerialNbr);

					if (LineCache.RaiseRowUpdating(oldLine, line))
						LineCache.RaiseRowUpdated(line, oldLine);
					else
						PXCache<SOLine>.RestoreCopy(line, oldLine);
				}

				return line;
			}
			else
			{
				return base_UpdateParent(newSplit, oldSplit);
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.UpdateParent(TLine, TSplit, TSplit, out decimal)"/>
		[PXOverride]
		public void UpdateParent(SOLine line, SOLineSplit newSplit, SOLineSplit oldSplit, out decimal baseQty,
			UpdateParentDelegate base_UpdateParent)
		{
			ResetAvailabilityCounters(line);

			bool counted = LineCounters.ContainsKey(line);

			base_UpdateParent(line, newSplit, oldSplit, out baseQty);

			if (counted && oldSplit != null)
			{
				if (LineCounters.TryGetValue(line, out Counters counters))
				{
					if (oldSplit.POCreate == true || oldSplit.AMProdCreate == true)
					{
						counters.BaseQty += oldSplit.BaseReceivedQty.Value + oldSplit.BaseShippedQty.Value;
					}
					else if (oldSplit.Behavior == SOBehavior.BL)
					{
						counters.BaseQty += oldSplit.BaseShippedQty.Value;
					}
					baseQty = counters.BaseQty;
				}
			}
		}
		public delegate void UpdateParentDelegate(SOLine line, SOLineSplit newSplit, SOLineSplit oldSplit, out decimal baseQty);

		public static void ResetAvailabilityCounters(SOLine line)
		{
			line.LineQtyAvail = null;
			line.LineQtyHardAvail = null;
		}
		#endregion

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.UpdateCounters(Counters, SOLineSplit)"/>
		[PXOverride]
		public void UpdateCounters(Counters counters, SOLineSplit split,
			Action<Counters, SOLineSplit> base_UpdateCounters)
		{
			base_UpdateCounters(counters, split);

			SOOrderType ordertype = PXSetup<SOOrderType>.Select(Base);
			if (IsAllocationEntryEnabled && ordertype.RequireLotSerial != true && !ForceLineSingleLotSerialPopulation(split.InventoryID))
			{
				counters.LotSerNumbersNull = -1;
				counters.LotSerNumber = null;
				counters.LotSerNumbers.Clear();
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.DefaultLotSerialNbr(TSplit)"/>
		[PXOverride]
		public void DefaultLotSerialNbr(SOLineSplit row,
			Action<SOLineSplit> base_DefaultLotSerialNbr)
		{
			PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(row.InventoryID);

			if (item != null && !IsAllocationEntryEnabled || ((INLotSerClass)item).LotSerAssign != INLotSerAssign.WhenUsed)
				base_DefaultLotSerialNbr(row);
		}

		#endregion

		#region Schedules
		public virtual void UncompleteSchedules(SOLine line)
		{
			LineCounters.Remove(line);

			decimal? unshippedQty = line.BaseOpenQty;
			foreach (var split in SelectSplitsReversed(SOLineSplit.FromSOLine(line), false)
				.Where(s => ShouldUncompleteSchedule(line, s)))
			{
				unshippedQty -= split.BaseQty;

				var newSplit = PXCache<SOLineSplit>.CreateCopy(split);
				newSplit.Completed = false;

				SplitCache.Update(newSplit);
			}

			if (IsDropShipNotLegacy(line))
			{
				decimal shippedQty = UncompleteDropShipSchedules(line);
				unshippedQty -= shippedQty;
			}

			IssueAvailable(line, unshippedQty.Value, true);
		}

		protected virtual bool ShouldUncompleteSchedule(SOLine line, SOLineSplit split)
			=> split.ShipmentNbr == null;

		public virtual decimal UncompleteDropShipSchedules(SOLine line)
		{
			decimal shippedQty = 0;
			foreach (var split in SelectAllSplits(line).Where(s => s.Completed == true && s.PONbr != null && s.BaseQty != null))
			{
				shippedQty += split.BaseQty.Value;

				var newSplit = PXCache<SOLineSplit>.CreateCopy(split);
				newSplit.Completed = false;

				SplitCache.Update(newSplit);
			}

			return shippedQty;
		}

		public virtual void CompleteSchedules(SOLine line)
		{
			LineCounters.Remove(line);

			string lastShipmentNbr = null;
			decimal? lastUnshippedQty = 0m;
			var lastUnshippedSchedules = new HashSet<int?>();
			foreach (var split in SelectSplitsReversed(SOLineSplit.FromSOLine(line), false))
			{
				if (lastShipmentNbr == null && split.ShipmentNbr != null)
					lastShipmentNbr = split.ShipmentNbr;

				if (lastShipmentNbr != null && split.ShipmentNbr == lastShipmentNbr)
				{
					lastUnshippedQty += split.BaseOpenQty;
					lastUnshippedSchedules.Add(split.SplitLineNbr);
				}
			}

			TruncateSchedules(line, lastUnshippedQty.Value, lastUnshippedSchedules);

			foreach (var detail in SelectSplitsReversed(SOLineSplit.FromSOLine(line)))
			{
				var newSplit = PXCache<SOLineSplit>.CreateCopy(detail);
				newSplit.Completed = true;

				SplitCache.Update(newSplit);
			}
		}

		private void TruncateSchedules(SOLine line, decimal baseQty)
		{
			TruncateSchedules(line, baseQty, null);
		}

		public virtual void TruncateSchedules(SOLine line, decimal baseQty, HashSet<int?> lastUnshippedSchedules)
		{
			LineCounters.Remove(line);

			foreach (var split in SelectSplitsReversedforTruncate(SOLineSplit.FromSOLine(line))
				.OrderBy(_=> lastUnshippedSchedules != null && lastUnshippedSchedules.Contains(_.ParentSplitLineNbr)? 0 : 1))
			{
				if (baseQty >= split.BaseQty)
				{
					baseQty -= split.BaseQty.Value;
					SplitCache.Delete(split);
				}
				else
				{
					var newSplit = PXCache<SOLineSplit>.CreateCopy(split);
					newSplit.BaseQty -= baseQty;
					SetSplitQtyWithLine(newSplit, line);

					SplitCache.Update(newSplit);
					break;
				}
			}
		}

		public virtual bool SchedulesEqual(SOLineSplit a, SOLineSplit b, PXDBOperation operation)
		{
			if (a != null && b != null)
			{
				return
					a.InventoryID == b.InventoryID &&
					a.SubItemID == b.SubItemID &&
					a.SiteID == b.SiteID &&
					a.ToSiteID == b.ToSiteID &&
					a.ShipDate == b.ShipDate &&
					a.IsAllocated == b.IsAllocated &&
					a.IsMergeable != false && b.IsMergeable != false &&
					a.ShipmentNbr == b.ShipmentNbr &&
					(a.ParentSplitLineNbr == b.ParentSplitLineNbr
						|| a.SplitLineNbr == b.ParentSplitLineNbr
						|| b.SplitLineNbr == a.ParentSplitLineNbr) &&
					(string.Equals(a.LotSerialNbr, b.LotSerialNbr, StringComparison.OrdinalIgnoreCase)
						|| string.IsNullOrEmpty(a.LotSerialNbr)
							&& string.IsNullOrEmpty(b.LotSerialNbr)) &&
					a.Completed == b.Completed &&
					a.POCreate == b.POCreate &&
					(a.POCompleted != true) == (b.POCompleted != true) &&
					a.POType == b.POType &&
					a.PONbr == b.PONbr &&
					a.POLineNbr == b.POLineNbr &&
					a.SOOrderType == b.SOOrderType &&
					a.SOOrderNbr == b.SOOrderNbr &&
					a.SOLineNbr == b.SOLineNbr &&
					a.SOSplitLineNbr == b.SOSplitLineNbr &&
					string.Equals(a.UOM, b.UOM, StringComparison.OrdinalIgnoreCase);
			}
			else
			{
				return a != null;
			}
		}

		protected virtual SOLineSplit TryUpdateSameSchedule(PXCache cache, SOLineSplit row)
		{
			foreach (SOLineSplit siblingSplit in SelectSplits(row))
			{
				if (SchedulesEqual(row, siblingSplit, PXDBOperation.Insert))
				{
					var oldSiblingSplit = PXCache<SOLineSplit>.CreateCopy(siblingSplit);
					siblingSplit.BaseQty += row.BaseQty;
					SetSplitQtyWithLine(siblingSplit, null);

					cache.Current = siblingSplit;
					cache.RaiseFieldUpdated<SOLineSplit.qty>(siblingSplit, oldSiblingSplit.Qty);
					cache.RaiseRowUpdated(siblingSplit, oldSiblingSplit);
					cache.MarkUpdated(siblingSplit, assertError: true);
					PXDBQuantityAttribute.VerifyForDecimal(cache, siblingSplit);

					return siblingSplit;
				}
			}

			return null;
		}

		protected virtual void IssueAvailable(SOLine line) => IssueAvailable(line, line.BaseOpenQty);
		protected virtual void IssueAvailable(SOLine line, decimal? baseQty) => IssueAvailable(line, baseQty, false);
		protected virtual void IssueAvailable(SOLine line, decimal? baseQty, bool isUncomplete)
		{
			int? parentSplitLineNbr = null;

			LineCounters.Remove(line);
			PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(line.InventoryID);

			var avail = INSiteStatusByCostCenter.PK.Find(Base, line.InventoryID, line.SubItemID, line.SiteID, line.CostCenterID);
			if (avail != null)
			{
				SOLineSplit split = SOLineSplit.FromSOLine(line);
				if (Base1.UseBaseUnitInSplit(split, line, item))
					split.UOM = ((InventoryItem)item).BaseUnit;

				SetDefaultShippedQtyForSplit(split);

				split.SplitLineNbr = null;
				split.IsAllocated = line.RequireAllocation;
				split.SiteID = line.SiteID;
				AssignNewSplitFields(split, line);

				SplitCache.RaiseFieldDefaulting<SOLineSplit.allocatedPlanType>(split, out var defaultAllocatedPlanType);
				SplitCache.SetValue<SOLineSplit.allocatedPlanType>(split, defaultAllocatedPlanType);

				SplitCache.RaiseFieldDefaulting<SOLineSplit.backOrderPlanType>(split, out var defaultBackOrderPlanType);
				SplitCache.SetValue<SOLineSplit.backOrderPlanType>(split, defaultBackOrderPlanType);

				var signs = Availability.GetAvailabilitySigns<SiteStatusByCostCenter>(split);
				if (signs.SignQtyHardAvail.IsMinus)
				{
					SiteStatusByCostCenter accumavail = new SiteStatusByCostCenter();
					PXCache<INSiteStatusByCostCenter>.RestoreCopy(accumavail, avail);
					accumavail = PXCache<SiteStatusByCostCenter>.Insert(Base, accumavail);

					decimal? availableQty = avail.QtyHardAvail + accumavail.QtyHardAvail;

					if (availableQty > 0m)
					{
						if (availableQty < baseQty)
						{
							bool isAllocated = (split.IsAllocated == true);
							split.BaseQty = isAllocated ? baseQty : availableQty;
							SetSplitQtyWithLine(split, line);

							SOLineSplit sameSplit = null;
							if (!Base1.IsLSEntryEnabled && CurrentOperation == PXDBOperation.Update)
							{
								sameSplit = TryUpdateSameSchedule(SplitCache, split);
							}
							split = sameSplit ?? SplitCache.Insert(split);

							if (isAllocated)
							{
								BreakupAllocatedSplit(split, availableQty - baseQty, false);
								return;
							}

							parentSplitLineNbr = split?.SplitLineNbr;
							baseQty -= availableQty;
						}
						else
						{
							split.BaseQty = baseQty;
							SetSplitQtyWithLine(split, line);
							SplitCache.Insert(split);

							baseQty = 0m;
						}
					}
				}
			}

			if (baseQty > 0m && line.InventoryID != null
				&& (line.SiteID != null || line.LineType == SOLineType.MiscCharge)
				&& (line.SubItemID != null || (line.SubItemID == null && line.IsStockItem != true && line.IsKit == true) || line.LineType.IsIn(SOLineType.NonInventory, SOLineType.MiscCharge)))
			{
				SOLineSplit split = SOLineSplit.FromSOLine(line);
				SetDefaultShippedQtyForSplit(split);
				if (Base1.UseBaseUnitInSplit(split, line, item))
					split.UOM = ((InventoryItem)item).BaseUnit;

				split.SplitLineNbr = parentSplitLineNbr;
				split.IsAllocated = false;
				AssignNewSplitFields(split, line);
				split.BaseQty = baseQty;
				SetSplitQtyWithLine(split, line);

				if (isUncomplete)
				{
					split.POCreate = false;
					split.POSource = null;
				}

				InsertAllocationRemainder(split, baseQty, false);
			}

			void SetDefaultShippedQtyForSplit(SOLineSplit split)
			{
				SplitCache.SetDefaultExt<SOLineSplit.shipComplete>(split);
				SplitCache.SetDefaultExt<SOLineSplit.baseShippedQty>(split);
				SplitCache.SetDefaultExt<SOLineSplit.shippedQty>(split);
			}
		}
		#endregion

		protected virtual void AssignNewSplitFields(SOLineSplit split, SOLine line)
		{
		}

		protected virtual bool IsSplitRequired(SOLine line) => IsSplitRequired(line, out _);
		protected virtual bool IsSplitRequired(SOLine line, out InventoryItem item)
		{
			if (line == null)
			{
				item = null;
				return false;
			}

			bool skipSplitCreating = false;
			item = InventoryItem.PK.Find(Base, line.InventoryID);

			if (Base1.IsLocationEnabled && item != null && item.StkItem == false && item.KitItem == false && item.NonStockShip == false)
				skipSplitCreating = true;

			if (item != null && item.StkItem == false && item.KitItem == true && line.Behavior.IsNotIn(SOBehavior.CM, SOBehavior.IN, SOBehavior.MO))
				skipSplitCreating = true;

			return !skipSplitCreating && (Base1.IsLocationEnabled || ((Base1.IsLotSerialRequired || ForceLineSingleLotSerialPopulation(line.InventoryID)) && line.POCreate != true && IsLotSerialItem(line)));
		}

		protected virtual bool IsDropShipNotLegacy(SOLineSplit split)
		{
			SOLine soLine = split != null ? PXParentAttribute.SelectParent<SOLine>(Base1.SplitCache, split) : null;
			return IsDropShipNotLegacy(soLine);
		}

		protected virtual bool IsDropShipNotLegacy(SOLine line)
		{
			return line != null && line.POCreate == true && line.POSource == INReplenishmentSource.DropShipToOrder && line.IsLegacyDropShip != true;
		}

		protected virtual bool IsLotSerialItem(ILSMaster line)
		{
			PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(line.InventoryID);

			if (item == null)
				return false;

			return INLotSerialNbrAttribute.IsTrack(item, line.TranType, line.InvtMult);
		}

		protected virtual bool NegativeInventoryError(SOLineSplit split)
		{
			split.IsAllocated = false;
			split.LotSerialNbr = null;
			UpdateParentAfterLotSerialNbrCleared(split);
			SplitCache.RaiseExceptionHandling<SOLineSplit.lotSerialNbr>(split, null, new PXSetPropertyException(IN.Messages.Inventory_Negative2));
			return split.IsAllocated == true;
		}


		public virtual bool IsLotSerialsAllowedForDropShipLine(SOLine line)
		{
			return line.Operation == SOOperation.Receipt && ReadInventoryItem(line.InventoryID).GetItem<INLotSerClass>().RequiredForDropship == true;
		}

		public virtual SOLineSplit[] SelectSplitsForDropShip(SOLine line) => SelectAllSplits(line).Where(s => s.ShipmentNbr == null || s.ShippedQty != 0m).ToArray();

		public virtual bool HasMultipleSplitsOrAllocation(SOLine line)
		{
			var details = SelectSplitsForDropShip(line);
			return details.Length > 1 || details.FirstOrDefault()?.IsAllocated == true;
		}

		[Obsolete]
		protected virtual void SetUnreceivedQty(SOLineSplit split)
		{
			SOLine line = SelectLine(split);
			if (split.InventoryID == line?.InventoryID && split.BaseUnreceivedQty == line?.BaseQty && string.Equals(split.UOM, line?.UOM, StringComparison.OrdinalIgnoreCase))
				split.UnreceivedQty = line.Qty;
			else
				split.UnreceivedQty = INUnitAttribute.ConvertFromBase(SplitCache, split.InventoryID, split.UOM, split.BaseUnreceivedQty.Value, INPrecision.QUANTITY);
		}

		protected virtual void RefreshViewOf(PXCache cache)
		{
			foreach (var pair in Base.Views)
			{
				PXView view = pair.Value;
				if (view.IsReadOnly == false && view.GetItemType() == cache.GetItemType())
					view.RequestRefresh();
			}
		}

		protected virtual SOLineSplit InsertAllocationRemainder(SOLineSplit copy, decimal? baseQty, bool allocated)
		{
			var line = SelectLine(copy);
			if (line?.IsSpecialOrder == true && line.Operation == SOOperation.Issue && line.Behavior != SOBehavior.TR)
				copy.POCreate = true;

			copy.SplitLineNbr = null;
			copy.PlanID = null;
			copy.IsAllocated = allocated;
			copy.BaseQty = baseQty;
			SetSplitQtyWithLine(copy, line);
			copy.OpenQty = null;
			copy.BaseOpenQty = null;
			copy.UnreceivedQty = null;
			copy.BaseUnreceivedQty = null;
			copy = PXCache<SOLineSplit>.Insert(Base, copy);
			return copy;
		}

		public virtual SOLineSplit InsertShipmentRemainder(SOLineSplit copy)
		{
			using (OperationModeScope(PXDBOperation.Update))
			using (Base1.SuppressedModeScope(true))
				return (SOLineSplit)SplitCache.Insert(copy);
		}

		public virtual bool AllowToManualAllocate(SOLine line, SOLineSplit split)
		{
			return
				split.LineType == SOLineType.Inventory //isLineTypeInventory
				&& split.Operation == SOOperation.Issue //isIssue
				&& split.Completed != true //!isCompleted
				&& (split.POCreate != true || line.IsSpecialOrder == true) && split.POCompleted != true //!isPOSchedule
				&& split.ChildLineCntr == 0;
		}
	}
}

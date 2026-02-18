using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Common;
using PX.Common.Collection;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.CM;
using PX.Objects.Common.Discount;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;
using PX.Objects.SO.Models;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	/// <summary>
	/// An extension of the <see cref="SOShipmentEntry"/> graph that contains the common logic
	/// related to the <see cref="SOOrder"/> and <see cref="SOShipment"/> entities.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public partial class SOOrderExtension : PXGraphExtension<SOShipLineSplitPlanDefaultValuesExtension, SOShipmentEntry>
	{
		#region Views
		[PXViewName(Messages.SOOrderShipment)]
		public
			SelectFrom<SOOrderShipment>.
			LeftJoin<SOOrder>.On<
				SOOrder.orderType.IsEqual<SOOrderShipment.orderType>.
				And<SOOrder.orderNbr.IsEqual<SOOrderShipment.orderNbr>>>.
			LeftJoin<CurrencyInfo>.On<CurrencyInfo.curyInfoID.IsEqual<SOOrder.curyInfoID>>.
			LeftJoin<SOAddress>.On<SOAddress.addressID.IsEqual<SOOrder.billAddressID>>.
			LeftJoin<SOContact>.On<SOContact.contactID.IsEqual<SOOrder.billContactID>>.
			Where<
				SOOrderShipment.shipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>.
				And<SOOrderShipment.shipmentType.IsEqual<SOShipment.shipmentType.FromCurrent>>>.
			View OrderList;

		public
			SelectFrom<SOOrder>.
			Where<
				SOOrder.orderType.IsEqual<@P.AsString.ASCII>.
				And<SOOrder.orderNbr.IsEqual<@P.AsString>>>.
			View soorder;

		public
			PXSetup<SOOrderType>.
			Where<
				SOOrderType.orderType.IsEqual<SOOrder.orderType.AsOptional>>
			soordertype;

		public EPApprovalAutomation<SOOrder, SOOrder.approved, SOOrder.rejected, SOOrder.hold, SOSetupApproval> Approval;

		public
			SelectFrom<SOShipmentDiscountDetail>.
			Where<
				SOShipmentDiscountDetail.shipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>>.
			View DiscountDetails;

		public
			SelectFrom<SOOrderShipment>.
			Where<
				SOOrderShipment.shipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>.
				And<SOOrderShipment.shipmentType.IsEqual<SOShipment.shipmentType.FromCurrent>>>.
			View OrderListSimple;

		public SelectFrom<SOLine2>.View soline;
		public SelectFrom<SOLineSplit2>.View solinesplit;
		public SelectFrom<SOLine>.View dummy_soline; //will prevent collection was modified if no Select<SOLine> was executed prior to Persist()

		public PXFilter<AddSOFilter> addsofilter;

		[PXCopyPasteHiddenView()]
		public
			SelectFrom<SOOrderSite>.
			InnerJoin<SOOrderShipment>.On<SOOrderShipment.FK.OrderSite>.
			Where<
				SOOrderShipment.FK.Shipment.SameAsCurrent>.
			View OrderSite;

		public
			SelectFrom<SOShipmentPlan>.
			InnerJoin<SOLineSplit>.On<
				SOLineSplit.planID.IsEqual<SOShipmentPlan.planID>>.
			InnerJoin<SOLine>.On<
				SOLine.orderType.IsEqual<SOLineSplit.orderType>.
				And<SOLine.orderNbr.IsEqual<SOLineSplit.orderNbr>.
				And<SOLine.lineNbr.IsEqual<SOLineSplit.lineNbr>>>>.
			OrderBy<SOLine.sortOrder.Asc, SOLine.lineNbr.Asc, SOLineSplit.lineNbr.Asc>.
			View soshipmentplan;

		public
			SelectFrom<SOShipmentPlan>.
			InnerJoin<SOLineSplit>.On<SOLineSplit.planID.IsEqual<SOShipmentPlan.planID>>.
			LeftJoin<SOOrderShipment>.
				On<SOOrderShipment.orderType.IsEqual<SOShipmentPlan.orderType>.
					And<SOOrderShipment.orderNbr.IsEqual<SOShipmentPlan.orderNbr>>.
					And<SOOrderShipment.operation.IsEqual<SOLineSplit.operation>>.
					And<SOOrderShipment.siteID.IsEqual<SOShipmentPlan.siteID>>.
					And<SOOrderShipment.confirmed.IsEqual<False>>.
					And<SOOrderShipment.shipmentNbr.IsNotEqual<SOShipment.shipmentNbr.FromCurrent>>>.
			LeftJoin<SOLine>.
				On<SOLineSplit.orderType.IsEqual<SOLine.orderType>.
					And<SOLineSplit.orderNbr.IsEqual<SOLine.orderNbr>>.
					And<SOLineSplit.lineNbr.IsEqual<SOLine.lineNbr>>>.
			Where<
				SOShipmentPlan.orderType.IsEqual<AddSOFilter.orderType.FromCurrent>.
				And<SOShipmentPlan.orderNbr.IsEqual<AddSOFilter.orderNbr.FromCurrent>>.
				And<SOLine.lineNbr.IsEqual<AddSOFilter.orderLineNbr.FromCurrent>.
					Or<AddSOFilter.orderLineNbr.FromCurrent.IsNull>>.
				And<SOShipmentPlan.siteID.IsEqual<SOShipment.siteID.FromCurrent>>.
				And<SOOrderShipment.shipmentNbr.IsNull>.
				And<SOLineSplit.operation.IsEqual<AddSOFilter.operation.FromCurrent>>.
				And<SOShipment.destinationSiteID.FromCurrent.IsNull.
					Or<SOShipmentPlan.destinationSiteID.IsEqual<SOShipment.destinationSiteID.FromCurrent>>>.
				And<SOShipmentPlan.inclQtySOShipping.IsEqual<short1>.
					Or<SOShipmentPlan.inclQtySOShipped.IsEqual<short1>>.
					Or<SOShipmentPlan.requireAllocation.IsEqual<False>>.
					Or<SOLineSplit.operation.IsEqual<SOOperation.receipt>>.
					Or<SOLineSplit.lineType.IsEqual<SOLineType.nonInventory>>>.
				And<SOShipment.isManualPackage.FromCurrent.IsNull.
					Or<SOShipmentPlan.isManualPackage.IsEqual<SOShipment.isManualPackage.FromCurrent>>>>.
			View soshipmentplanSelect;

		public virtual IEnumerable SOShipmentPlan()
		{
			string shipmentFreightSrc = Base.Document.Current?.FreightAmountSource,
				orderFreightSrc = this.addsofilter.Current?.FreightAmountSource;
			if (!shipmentFreightSrc.IsIn(null, this.addsofilter.Current?.FreightAmountSource))
			{
				yield break;
			}

			var shipmentSOLineSplits = new Lazy<OrigSOLineSplitSet>(() => CollectShipmentOrigSOLineSplits());

			foreach (PXResult<SOShipmentPlan, SOLineSplit, SOOrderShipment, SOLine> res in soshipmentplanSelect.Select())
			{
				SOLineSplit sls = (SOLineSplit)res;
				if (!shipmentSOLineSplits.Value.Contains(sls))
				{
					yield return new PXResult<SOShipmentPlan, SOLineSplit, SOLine>((SOShipmentPlan)res, sls, (SOLine)res);
				}
			}
		}

		public
			SelectFrom<SOShipmentPlan>.
			InnerJoin<SOLineSplit>.On<SOLineSplit.planID.IsEqual<SOShipmentPlan.planID>>.
			InnerJoin<SOLine>.
				On<SOLine.orderType.IsEqual<SOLineSplit.orderType>.
					And<SOLine.orderNbr.IsEqual<SOLineSplit.orderNbr>.
					And<SOLine.lineNbr.IsEqual<SOLineSplit.lineNbr>>>>.
			InnerJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<SOShipmentPlan.inventoryID>>.
			LeftJoin<INLotSerClass>.On<InventoryItem.FK.LotSerialClass>.
			LeftJoin<INSite>.On<SOLine.FK.Site>.
			Where<
				SOShipmentPlan.siteID.IsEqual<SOOrderFilter.siteID.AsOptional>.
				And<SOShipmentPlan.planDate.IsLessEqual<SOOrderFilter.endDate.AsOptional>>.
				And<SOShipmentPlan.orderType.IsEqual<AddSOFilter.orderType.AsOptional>>.
				And<SOShipmentPlan.orderNbr.IsEqual<AddSOFilter.orderNbr.AsOptional>>.
				And<SOLine.lineNbr.IsEqual<AddSOFilter.orderLineNbr.AsOptional>.
					Or<AddSOFilter.orderLineNbr.AsOptional.IsNull>>.
				And<SOLine.operation.IsEqual<AddSOFilter.operation.AsOptional>>.
				And<NotExists<
					SelectFrom<SOShipLine>.
					Where<SOShipLine.origOrderType.IsEqual<SOLineSplit.orderType>.
						And<SOShipLine.origOrderNbr.IsEqual<SOLineSplit.orderNbr>>.
						And<SOShipLine.origLineNbr.IsEqual<SOLineSplit.lineNbr>>.
						And<SOShipLine.origSplitLineNbr.IsEqual<SOLineSplit.splitLineNbr>>.
						And<SOShipLine.shipmentNbr.IsNull.
							Or<SOShipLine.shipmentNbr.IsNotEqual<SOShipment.shipmentNbr.FromCurrent>>>>>>>.
			OrderBy<SOLineSplit.orderType.Asc,
				SOLineSplit.orderNbr.Asc,
				SOLineSplit.lineNbr.Asc,
				SOLineSplit.splitLineNbr.Asc>.
			View ShipmentScheduleSelect;
		#endregion

		#region Actions
		public PXAction<SOShipment> selectSO;
		[PXUIField(DisplayName = "Add Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable SelectSO(PXAdapter adapter)
		{
			if (Base.Document.Cache.AllowDelete)
			{
				WebDialogResult result = addsofilter.AskExt();
				if (result == WebDialogResult.OK)
				{
					AddSO(adapter);
				}
			}

			return adapter.Get();
		}

		public PXAction<SOShipment> addSO;
		[PXUIField(DisplayName = "Add", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable AddSO(PXAdapter adapter)
		{
			SOOrder order =
				PXSelect<SOOrder,
				Where<SOOrder.orderType, Equal<Optional<AddSOFilter.orderType>>,
					And<SOOrder.orderNbr, Equal<Optional<AddSOFilter.orderNbr>>>>>.
				Select(Base);

			bool selected = order != null &&
				(addsofilter.Current?.AddAllLines == true || AnySelected<SOShipmentPlan.selected>(soshipmentplan.Cache));

			if (selected)
			{
				try
				{
					using (Base.LineSplittingExt.ForceUnattendedModeScope(true))
						Base.GetExtension<CreateShipmentExtension>().CreateShipment(new CreateShipmentArgs
						{
							MassProcess = false,
							Order = order,
							OrderLineNbr = addsofilter.Current.OrderLineNbr,
							SiteID = Base.Document.Current.SiteID,
							ShipDate = Base.Document.Current.ShipDate,
							UseOptimalShipDate = false,
							Operation = addsofilter.Current.Operation,
							ShipmentList = addsofilter.Current.AddAllLines == true ? new DocumentList<SOShipment>(Base) : null,
						});
				}
				finally
				{
					addsofilter.Current.AddAllLines = false;
				}
			}

			if (addsofilter.Current != null && !Base.IsImport)
			{
				try
				{
					addsofilter.Cache.SetDefaultExt<AddSOFilter.orderType>(addsofilter.Current);
					addsofilter.Current.OrderNbr = null;
				}
				catch { }
			}

			soshipmentplan.Cache.Clear();
			soshipmentplan.View.Clear();
			soshipmentplan.Cache.ClearQueryCacheObsolete();
			soshipmentplanSelect.View.Clear();
			ShipmentScheduleSelect.View.Clear();

			return adapter.Get();
		}

		public PXAction<SOShipment> addSOCancel;
		[PXUIField(DisplayName = "Cancel", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable AddSOCancel(PXAdapter adapter)
		{
			addsofilter.Cache.SetDefaultExt<AddSOFilter.orderType>(addsofilter.Current);
			addsofilter.Current.OrderNbr = null;
			soshipmentplan.Cache.Clear();
			soshipmentplan.View.Clear();

			return adapter.Get();
		}
		#endregion

		#region Entity Event Handlers
		public PXWorkflowEventHandler<SOShipment, SOOrderShipment, SOInvoice> OnInvoiceLinked;
		public PXWorkflowEventHandler<SOShipment, SOOrderShipment, SOInvoice> OnInvoiceUnlinked;
		#endregion

		#region DAC Overrides
		#region SOShipLine
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(SOShipLine.FK.OrderShipment), LeaveChildren = true)]
		[PXFormula(null, typeof(CountCalc<SOOrderShipment.lineCntr>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.shipmentNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<SOOrderShipment.shipmentQty>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.shippedQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<SOOrderShipment.lineTotal>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.lineAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<SOOrderShipment.shipmentWeight>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.extWeight> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<SOOrderShipment.shipmentVolume>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.extVolume> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(SOShipLine.FK.Order))]
		protected virtual void _(Events.CacheAttached<SOShipLine.origOrderNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<SOLine2,
			Where<SOLine2.orderType, Equal<Current<SOShipLine.origOrderType>>,
			And<SOLine2.orderNbr, Equal<Current<SOShipLine.origOrderNbr>>,
			And<SOLine2.lineNbr, Equal<Current<SOShipLine.origLineNbr>>>>>>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.origLineNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<SOLineSplit2,
			Where<SOLineSplit2.orderType, Equal<Current<SOShipLine.origOrderType>>,
			And<SOLineSplit2.orderNbr, Equal<Current<SOShipLine.origOrderNbr>>,
			And<SOLineSplit2.lineNbr, Equal<Current<SOShipLine.origLineNbr>>,
			And<SOLineSplit2.splitLineNbr, Equal<Current<SOShipLine.origSplitLineNbr>>>>>>>))]
		protected virtual void _(Events.CacheAttached<SOShipLine.origSplitLineNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUnboundFormula(typeof(SOShipLine.baseShippedQty.Multiply<SOShipLine.sOLineSign>), typeof(SumCalc<SOLine2.baseShippedQty>), ValidateAggregateCalculation = true)]
		[PXFormula(null, typeof(SumCalc<SOLineSplit2.baseShippedQty>), ValidateAggregateCalculation = true)]
		protected virtual void _(Events.CacheAttached<SOShipLine.baseShippedQty> e) { }
		#endregion

		#region SOOrderShipment
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDBDefault(typeof(SOShipment.siteID), PersistingCheck = PXPersistingCheck.Nothing)]
		protected void _(Events.CacheAttached<SOOrderShipment.siteID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDefault(typeof(SOShipment.shipAddressID), DefaultForInsert = true, DefaultForUpdate = true)]
		protected void _(Events.CacheAttached<SOOrderShipment.shipAddressID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDefault(typeof(SOShipment.shipContactID), DefaultForInsert = true, DefaultForUpdate = true)]
		protected void _(Events.CacheAttached<SOOrderShipment.shipContactID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDefault(typeof(SOShipment.shipmentNbr), DefaultForInsert = true, DefaultForUpdate = true)]
		protected void _(Events.CacheAttached<SOOrderShipment.shipmentNbr> e) { }
		#endregion

		#region SOLine
		[PXDBBool()]
		[PXFormula(typeof(Switch<Case<Where<SOLine.requireShipping, Equal<True>, And<SOLine.lineType, NotEqual<SOLineType.miscCharge>, And<SOLine.completed, NotEqual<True>>>>, True>, False>))]
		[DirtyFormula(typeof(Switch<Case<Where<SOLine.openLine, Equal<True>, And<Where<SOLine.isFree, NotEqual<True>, Or<SOLine.manualDisc, Equal<True>>>>>, int1>, int0>),
			typeof(SumCalc<SOOrder.openLineCntr>), IsUnbound: true)]
		[PXUIField(DisplayName = "Open Line", Enabled = false)]
		public virtual void _(Events.CacheAttached<SOLine.openLine> e) { }
		#endregion

		#region SOLine2
		[PXDBString(TX.TaxCategory.taxCategoryID.Length, IsUnicode = true, BqlField = typeof(SOLine.taxCategoryID))]
		public virtual void _(Events.CacheAttached<SOLine2.taxCategoryID> e) { }
		#endregion
		#endregion

		#region AddSOFilter Events
		protected virtual void _(Events.RowSelected<AddSOFilter> e)
		{
			var doc = Base.Document.Current;
			PXUIFieldAttribute.SetEnabled<AddSOFilter.operation>(e.Cache, e.Row, doc?.Operation == null);

			var filter = e.Row;
			if (filter == null)
			{
				return;
			}

			var warningException =
				(doc?.FreightAmountSource == null || filter.FreightAmountSource == null || doc.FreightAmountSource == filter.FreightAmountSource) ?
				null :
				new PXSetPropertyException(filter, Messages.CantAddOrderWithFreightAmountSource, PXErrorLevel.Warning,
					e.Cache.GetValueExt<AddSOFilter.freightAmountSource>(filter));
			e.Cache.RaiseExceptionHandling<AddSOFilter.orderNbr>(e.Row, filter.FreightAmountSource, warningException);
		}
		#endregion

		#region SOShipment Events
		protected virtual void _(Events.RowUpdated<SOShipment> e)
		{
			if (!e.Cache.ObjectsEqual<SOShipment.shipDate>(e.Row, e.OldRow))
			{
				SyncShipDateWithLinks(e.Row);
			}
		}

		protected virtual void _(Events.RowSelected<SOShipment> e)
		{
			if (e.Row == null)
			{
				return;
			}
			selectSO.SetEnabled(e.Row.SiteID != null && e.Cache.AllowDelete);
			soline.Cache.Adjust<PXSelectorAttribute>().For<SOShipLine.operation>(a => a.ValidateValue = true);
		}
		#endregion

		#region SOShipLine Events
		protected virtual void _(Events.FieldDefaulting<SOShipLine, SOShipLine.orderUOM> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<SOLine2>(e.Cache, e.Row)?.UOM;
		}

		protected virtual void _(Events.FieldDefaulting<SOShipLine, SOShipLine.unitCost> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<SOLine2>(e.Cache, e.Row)?.UnitCost;
		}

		protected virtual void _(Events.FieldDefaulting<SOShipLine, SOShipLine.unitPrice> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<SOLine2>(e.Cache, e.Row)?.ActualUnitPrice;
		}

		protected virtual void _(Events.FieldDefaulting<SOShipLine, SOShipLine.discPct> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<SOLine2>(e.Cache, e.Row)?.DiscPct;
		}

		protected virtual void _(Events.RowSelected<SOShipLine> e)
		{
			if (e.Row == null)
			{
				return;
			}
			Base.splits.Cache.AllowInsert = e.Cache.AllowUpdate && SyncLineWithOrder(e.Row);
		}

		protected virtual void _(Events.RowUpdating<SOShipLine> e)
		{
			if (!SyncLineWithOrder(e.Row))
			{
				e.Cancel = true;
				var error = new PXSetPropertyException<SOShipLine.shippedQty>(Messages.CannotEditShipLineWithDiffSite, PXErrorLevel.Warning);
				if (e.Cache.RaiseExceptionHandling<SOShipLine.shippedQty>(e.NewRow, e.Row.ShippedQty, error))
				{
					throw error;
				}
			}
		}

		protected virtual void _(Events.RowUpdated<SOShipLine> e)
		{
			SOShipLine row = e.Row;

			if (row == null)
			{
				return;
			}

			if (row.IsFree != true && !e.Cache.ObjectsEqual<SOShipLine.shippedQty>(e.Row, e.OldRow))
			{
				PXSelectBase<SOShipmentDiscountDetail> selectDiscountDetailsByOrder =
					new PXSelect<SOShipmentDiscountDetail,
					Where<SOShipmentDiscountDetail.orderType, Equal<Required<SOShipmentDiscountDetail.orderType>>,
						And<SOShipmentDiscountDetail.orderNbr, Equal<Required<SOShipmentDiscountDetail.orderNbr>>,
						And<SOShipmentDiscountDetail.shipmentNbr, Equal<Required<SOShipmentDiscountDetail.shipmentNbr>>,
						And<SOShipmentDiscountDetail.type, Equal<DiscountType.LineDiscount>>>>>>(Base);

				foreach (SOShipmentDiscountDetail sdd in selectDiscountDetailsByOrder.Select(row.OrigOrderType, row.OrigOrderNbr, row.ShipmentNbr))
				{
					_discountEngine.DeleteDiscountDetail(e.Cache, DiscountDetails, sdd);
				}

				SOOrder order = soorder.Select(row.OrigOrderType, row.OrigOrderNbr);

				if (order != null && !e.Cache.Graph.UnattendedMode)
				{
					// Acuminator disable once PX1045 PXGraphCreateInstanceInEventHandlers - one of the graph methods is used to collect line-discount relations
					AllocateGroupFreeItems(order);
					AdjustFreeItemLines();
				}
			}
		}

		protected virtual void _(Events.RowDeleted<SOShipLine> e)
		{
			SOShipLine deleted = e.Row;
			if (deleted == null)
			{
				return;
			}

			var parentDeleted = Base.Document.Cache.GetStatus(Base.Document.Current) == PXEntryStatus.Deleted;
			if (parentDeleted)
			{
				return;
			}

			SOShipLine line =
				PXSelect<SOShipLine,
				Where<SOShipLine.shipmentType, Equal<Current<SOShipLine.shipmentType>>,
					And<SOShipLine.shipmentNbr, Equal<Current<SOShipLine.shipmentNbr>>,
					And<SOShipLine.origOrderType, Equal<Current<SOShipLine.origOrderType>>,
					And<SOShipLine.origOrderNbr, Equal<Current<SOShipLine.origOrderNbr>>>>>>>.
				SelectSingleBound(Base, new object[] { deleted });
			if (line == null)
			{
				SOOrderShipment oship =
					PXSelect<SOOrderShipment,
					Where<SOOrderShipment.shipmentType, Equal<Current<SOShipLine.shipmentType>>,
						And<SOOrderShipment.shipmentNbr, Equal<Current<SOShipLine.shipmentNbr>>,
						And<SOOrderShipment.orderType, Equal<Current<SOShipLine.origOrderType>>,
						And<SOOrderShipment.orderNbr, Equal<Current<SOShipLine.origOrderNbr>>>>>>>.
					SelectSingleBound(Base, new object[] { deleted });
				OrderList.Delete(oship);
			}

			SOOrder order = soorder.Select(deleted.OrigOrderType, deleted.OrigOrderNbr);

			if (order != null)
			{
				// Acuminator disable once PX1045 PXGraphCreateInstanceInEventHandlers - one of the graph methods is used to collect line-discount relations
				AllocateGroupFreeItems(order);
				AdjustFreeItemLines();
				deleted.KeepManualFreight = false;

				if (line == null)
				{
					Guid[] orderFileGuids = PXNoteAttribute.GetFileNotes(Base.Caches[typeof(SOOrder)], order);

					foreach (NoteDoc file in Base.Caches[typeof(NoteDoc)].Cached)
					{
						if (orderFileGuids.Contains(file.FileID ?? Guid.Empty) && file.NoteID == Base.Document.Current.NoteID)
						{
							Base.Caches[typeof(NoteDoc)].Delete(file);
						}
					}
				}
			}
		}
		#endregion

		#region SOOrderShipment Events
		protected virtual void _(Events.RowInserted<SOOrderShipment> e)
		{
			UpdateShipmentCntr(e.Cache, e.Row, 1);
			UpdateManualFreightCost(Base.Document.Current, e.Row, 0m, e.Row.ShipmentQty, true);
		}

		protected virtual void _(Events.RowUpdated<SOOrderShipment> e)
		{
			//during correct shipment this will eliminate overwrite of SOOrder in SOShipmentEntry.Persist()
			if (!object.ReferenceEquals(e.Row, e.OldRow))
			{
				UpdateShipmentCntr(e.Cache, e.OldRow, -1);
				UpdateShipmentCntr(e.Cache, e.Row, 1);
				if (e.Row.ShipmentQty - e.OldRow.ShipmentQty != 0m)
				{
					UpdateManualFreightCost(Base.Document.Current, e.Row, e.OldRow.ShipmentQty, e.Row.ShipmentQty);
				}
			}
		}

		protected virtual void _(Events.RowDeleted<SOOrderShipment> e)
		{
			UpdateShipmentCntr(e.Cache, e.Row, -1);

			SOOrderShipment.Events
				.Select(ev => ev.ShipmentUnlinked)
				.FireOn(Base, e.Row, Base.Document.Current);

			UpdateManualFreightCost(Base.Document.Current, e.Row, e.Row.ShipmentQty, 0m);

			RestoreCustomerOrderNbr();
			ResetManualPackageFlag();
		}

		protected virtual void _(Events.FieldVerifying<SOOrderShipment, SOOrderShipment.shipmentNbr> e)
		{
			e.Cancel = true;
		}

		protected virtual void _(Events.RowSelected<SOOrderShipment> e)
		{
			PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<SOOrderShipment.selected>(e.Cache, e.Row, true);
		}
		#endregion

		#region SOShipmentPlan Events
		public virtual void _(Events.RowSelected<SOShipmentPlan> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (Base.Document.Current.ShipDate < e.Row.PlanDate)
			{
				PXUIFieldAttribute.SetWarning<SOShipmentPlan.planDate>(e.Cache, e.Row, Messages.PlanDateGreaterShipDate);
			}
		}
		#endregion

		#region SOOrder Events
		protected virtual void _(Events.RowPersisting<SOOrder> e)
		{
			SOOrder order = e.Row;

			if (e.Operation == PXDBOperation.Update)
			{
				if (order.ShipmentCntr < 0 ||
					order.OpenShipmentCntr < 0 ||
					(order.ShipmentCntr == 0 || order.OpenShipmentCntr == 0) &&
						((IEnumerable<SOOrderShipment>)OrderList.Cache.Inserted).Any(a => a.OrderType == order.OrderType && a.OrderNbr == order.OrderNbr) ||
					order.ShipmentCntr == 0 &&
						((IEnumerable<SOOrderShipment>)OrderList.Cache.Updated).Any(a => a.OrderType == order.OrderType && a.OrderNbr == order.OrderNbr))
				{
					throw new Exceptions.InvalidShipmentCountersException();
				}
			}
		}
		#endregion

		/// Overrides <seealso cref="SOShipmentEntry.ValidateShipComplete(SOShipment)"/>
		[PXOverride]
		public void ValidateShipComplete(SOShipment shipment,
			Action<SOShipment> base_ValidateShipComplete)
		{
			base_ValidateShipComplete(shipment);

			string orderType = null, orderNbr = null;

			ValidateLineShipComplete(shipment, ref orderType, ref orderNbr);
			ValidateOrderShipComplete(shipment, ref orderType, ref orderNbr);

			if (orderType != null)
			{
				throw new PXException(Messages.CannotShipCompleteTraced, orderType, orderNbr);
			}
		}

		/// Overrides <seealso cref="SOShipmentEntry.CreateOrigDocumentGraph(string)"/>
		[PXOverride]
		public PXGraph CreateOrigDocumentGraph(string origDocumentType,
			Func<string, PXGraph> base_CreateOrigDocumentGraph)
		{
			return PXGraph.CreateInstance<SOOrderEntry>();
		}

		/// Overrides <seealso cref="SOShipmentEntry.InitOrigDocumentGraph(PXGraph)"/>
		[PXOverride]
		public void InitOrigDocumentGraph(PXGraph graph,
			Action<PXGraph> base_InitOrigDocumentGraph)
		{
			base_InitOrigDocumentGraph(graph);

			PXCache cache = graph.Caches[typeof(SOShipLineSplit)];
			cache = graph.Caches[typeof(INTranSplit)];
		}

		/// Overrides <seealso cref="SOShipmentEntry.UpdateOrigDocumentOnCorrectShipment(CorrectShipmentArgs)"/>
		[PXOverride]
		public void UpdateOrigDocumentOnCorrectShipment(CorrectShipmentArgs args,
			Action<CorrectShipmentArgs> base_UpdateOrigDocumentOnCorrectShipment)
		{
			base_UpdateOrigDocumentOnCorrectShipment(args);

			if (args.OrigDocumentGraph is not SOOrderEntry soOrderEntry)
			{
				return;
			}

			using (soOrderEntry.LineSplittingExt.SuppressedModeScope(true))
				foreach (PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact> ordres in OrderList.Select())
				{
					SOOrderShipment orderShip = ordres;
					SOOrder soorder = ordres;
					SOOrderType ordertype = soordertype.Select(orderShip.OrderType);

					if (soorder.Hold == true)
					{
						throw new PXException(Messages.CannotCorrectShipmentBecauseOnHoldOrderExist, orderShip.OrderNbr);
					}
					if (!string.IsNullOrEmpty(orderShip.InvoiceNbr) && ordertype?.ARDocType != AR.ARDocType.NoUpdate || !string.IsNullOrEmpty(orderShip.InvtRefNbr))
					{
						throw new PXException(Messages.ShipmentInvoicedCannotReopen, orderShip.OrderType, orderShip.OrderNbr);
					}
					if (soorder.Cancelled == true)
					{
						throw new PXException(Messages.ShipmentCancelledCannotReopen, orderShip.OrderType, orderShip.OrderNbr);
					}

					soOrderEntry.Clear();

					soOrderEntry.Document.Current = soOrderEntry.Document.Search<SOOrder.orderNbr>(orderShip.OrderNbr, orderShip.OrderType);
					soOrderEntry.Document.Current.OpenShipmentCntr++;
					soOrderEntry.Document.Current.Completed = false;
					soOrderEntry.Document.Cache.MarkUpdated(soOrderEntry.Document.Current, assertError: true);

					var orderSite = soOrderEntry.OrderSite.SelectSingle(orderShip.OrderType, orderShip.OrderNbr, orderShip.SiteID);
					orderSite.OpenShipmentCntr++;
					orderSite = soOrderEntry.OrderSite.Update(orderSite);

					soOrderEntry.soordertype.Current.RequireControlTotal = false;
					soOrderEntry.RecalculateExternalTaxesSync = true;

					orderShip.CreateINDoc = false;
					orderShip.Confirmed = false;
					OrderList.Cache.Update(orderShip);

					if (soOrderEntry.Document.Current.OpenShipmentCntr > 1)
					{
						foreach (SOOrderShipment shipment2 in
							PXSelect<SOOrderShipment,
							Where<SOOrderShipment.orderType, Equal<Current<SOOrderShipment.orderType>>,
								And<SOOrderShipment.orderNbr, Equal<Current<SOOrderShipment.orderNbr>>,
								And<SOOrderShipment.siteID, Equal<Current<SOOrderShipment.siteID>>,
								And<SOOrderShipment.shipmentNbr, NotEqual<Current<SOOrderShipment.shipmentNbr>>,
								And<SOOrderShipment.shipmentType, NotEqual<SOShipmentType.dropShip>>>>>>>.
							SelectSingleBound(Base, new object[] { orderShip }))
						{
							throw new PXException(Messages.ShipmentExistsForSiteCannotReopen, orderShip.OrderType, orderShip.OrderNbr);
						}
					}

					Dictionary<int?, List<INItemPlan>> demand = new Dictionary<int?, List<INItemPlan>>();

					foreach (PXResult<SOShipLineSplit, INItemPlan> res in
						PXSelectReadonly2<SOShipLineSplit,
						InnerJoin<INItemPlan, On<INItemPlan.supplyPlanID, Equal<SOShipLineSplit.planID>>>,
						Where<SOShipLineSplit.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
							And<SOShipLineSplit.origOrderType, Equal<Required<SOOrderShipment.orderType>>,
							And<SOShipLineSplit.origOrderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>>.
						Select(soOrderEntry, orderShip.ShipmentNbr, orderShip.OrderType, orderShip.OrderNbr))
					{
						SOShipLineSplit line = res;
						INItemPlan plan = res;

						demand.Ensure(line.LineNbr, () => new List<INItemPlan>()).Add(plan);
					}

					HashSet<int?> toSkipReopen = new HashSet<int?>();
					var lineOpenQuantities = new Dictionary<int?, (SOLine Line, decimal? BaseOpenQty, decimal? OpenQty)>();
					SOLine prev_line = null;

					//no Misc lines will be selected because of SiteID constraint
					foreach (PXResult<SOLine, SOShipLine> res in
						PXSelectJoin<SOLine,
							LeftJoin<SOShipLine,
								On<SOShipLine.origOrderType, Equal<SOLine.orderType>,
								And<SOShipLine.origOrderNbr, Equal<SOLine.orderNbr>,
								And<SOShipLine.origLineNbr, Equal<SOLine.lineNbr>,
								And<SOShipLine.shipmentType, Equal<Current<SOOrderShipment.shipmentType>>,
								And<SOShipLine.shipmentNbr, Equal<Current<SOOrderShipment.shipmentNbr>>>>>>>>,
							Where<SOLine.orderType, Equal<Current<SOOrderShipment.orderType>>,
								And<SOLine.orderNbr, Equal<Current<SOOrderShipment.orderNbr>>,
								And<SOLine.operation, Equal<Current<SOOrderShipment.operation>>,
								And<SOLine.lineType, NotEqual<SOLineType.miscCharge>,
								And<Where<SOLine.siteID, Equal<Current<SOOrderShipment.siteID>>, Or<SOShipLine.shipmentNbr, IsNotNull>>>>>>>>.
							SelectMultiBound(soOrderEntry, new[] { orderShip }))
					{
						(SOLine line, SOShipLine shipline) = res;

						if (shipline.InventoryID != null)
						{
							var item = InventoryItem.PK.Find(Base, shipline.InventoryID);
							if (item?.IsConverted == true && shipline.IsStockItem != null && shipline.IsStockItem != item.StkItem)
							{
								throw new PXException(Messages.CannotCorrectShipmentItemConverted);
							}
						}

						if (shipline.SiteID != null && line.SiteID != shipline.SiteID)
						{
							if (shipline.ShippedQty == 0)
							{
								var shipLineCache = Base.Transactions.Cache;
								shipline = (SOShipLine)shipLineCache.Locate(shipline) ?? shipline;
								shipline.Confirmed = false;
								shipline.InvoiceGroupNbr = null;
								shipLineCache.MarkUpdated(shipline, assertError: true);
								shipLineCache.IsDirty = true;
							}
							continue;
						}

						bool cancelRemainder =
							line.ShipComplete == SOShipComplete.CancelRemainder &&
							soorder.ShipComplete == SOShipComplete.CancelRemainder &&
							soorder.SiteCntr == 1;

						if (shipline.ShipmentNbr == null &&
							(line.Completed == false || line.LineSign * line.ShippedQty > 0m || (line.ShipDate > orderShip.ShipDate && !cancelRemainder)))
						{
							toSkipReopen.Add(line.LineNbr);
							continue;
						}

						bool lineSwitched = prev_line == null || prev_line.LineNbr != line.LineNbr;
						prev_line = soOrderEntry.CorrectSingleLine(line, shipline, lineSwitched, lineOpenQuantities);
					}

					decimal? unallocatedQty = 0m;
					SOLineSplit prev_split = null;

					PXResultset<SOLineSplit> allocations =
						PXSelectJoin<SOLineSplit,
						LeftJoin<SOShipLine, On<SOShipLine.origOrderType, Equal<SOLineSplit.orderType>,
							And<SOShipLine.origOrderNbr, Equal<SOLineSplit.orderNbr>,
							And<SOShipLine.origLineNbr, Equal<SOLineSplit.lineNbr>,
							And<SOShipLine.origSplitLineNbr, Equal<SOLineSplit.splitLineNbr>,
							And<SOShipLine.shipmentType, Equal<Current<SOOrderShipment.shipmentType>>,
							And<SOShipLine.shipmentNbr, Equal<Current<SOOrderShipment.shipmentNbr>>>>>>>>>,
						Where<SOLineSplit.orderType, Equal<Current<SOOrderShipment.orderType>>,
							And<SOLineSplit.orderNbr, Equal<Current<SOOrderShipment.orderNbr>>,
							And<SOLineSplit.siteID, Equal<Current<SOOrderShipment.siteID>>,
							And<SOLineSplit.operation, Equal<Current<SOOrderShipment.operation>>,
							And2<Where<SOLineSplit.pOReceiptNbr, IsNull, // We should not process DropShip splits.
								Or<SOLineSplit.pOSource, NotEqual<INReplenishmentSource.dropShipToOrder>,
								Or<SOLineSplit.pOSource, IsNull>>>,
							And2<Where<SOLineSplit.fixedSource, Equal<INReplenishmentSource.none>,
							Or<Where<SOLineSplit.fixedSource, Equal<INReplenishmentSource.purchased>, //marked for PO splits that are not received yet will be reopened
									And<SOLineSplit.completed, Equal<boolTrue>, And<SOLineSplit.pOCompleted, Equal<boolFalse>,
									And<SOLineSplit.pOCancelled, Equal<boolFalse>, And<SOLineSplit.pONbr, IsNull,
									And<SOLineSplit.pOReceiptNbr, IsNull, And<SOLineSplit.isAllocated, Equal<boolFalse>>>>>>>>>>,
							And<Where<SOLineSplit.shipmentNbr, IsNull, Or<SOLineSplit.shipmentNbr, Equal<Current<SOOrderShipment.shipmentNbr>>>>>>>>>>>,
						OrderBy<
							Asc<SOLineSplit.orderType,
							Asc<SOLineSplit.orderNbr,
							Asc<SOLineSplit.lineNbr,
							Desc<SOLineSplit.shipmentNbr,
							Asc<SOLineSplit.isAllocated,
							Desc<SOLineSplit.shipDate,
							Desc<SOLineSplit.pOCreate,
							Desc<SOLineSplit.splitLineNbr>>>>>>>>>>.
						SelectMultiBound(soOrderEntry, new object[] { orderShip });

					allocations.ForEach(_ => _.CreateCopy());

					foreach (PXResult<SOLineSplit, SOShipLine> res in allocations)
					{
						SOLineSplit split = PXCache<SOLineSplit>.CreateCopy(res);
						SOShipLine shipline = res;

						foreach (SOLineSplit sibling in PXParentAttribute.SelectSiblings(soOrderEntry.splits.Cache, split, typeof(SOLine)))
						{
							if (sibling.ShipmentNbr != null && split.ShipmentNbr != null && sibling.ParentSplitLineNbr == split.SplitLineNbr)
							{
								throw new PXException(Messages.OrderHasSubsequentShipments, split.ShipmentNbr, soOrderEntry.splits.Cache.GetValueExt<SOLineSplit.inventoryID>(split), orderShip.OrderType, orderShip.OrderNbr);
							}
						}

						if (toSkipReopen.Contains(split.LineNbr))
						{
							continue;
						}

						if (prev_split == null || prev_split.LineNbr != split.LineNbr)
						{
							unallocatedQty = 0m;

							if (lineOpenQuantities.TryGetValue(split.LineNbr, out (SOLine Line, decimal? BaseOpenQty, decimal? OpenQty) lineQty))
							{
								if (lineQty.Line.UOM == split.UOM)
								{
									unallocatedQty = lineQty.OpenQty;
								}
								else
								{
									unallocatedQty = INUnitAttribute.ConvertFromBase(soOrderEntry.splits.Cache, split.InventoryID, split.UOM, (decimal)lineQty.BaseOpenQty, INPrecision.QUANTITY);
								}
							}
						}

						prev_split = split;
						if (split.ShipmentNbr == orderShip.ShipmentNbr)
						{
							decimal? qtyToAllocate = 0m;

							if (split.IsAllocated == true)
							{
								decimal? siteStatusQtyHardAvail = GetQtyHardAvailFromSiteStatus(soOrderEntry, split);

								decimal? prevAllocatedQty = allocations.AsEnumerable()
									.RowCast<SOLineSplit>()
									.TakeWhile(_ => !soOrderEntry.splits.Cache.ObjectsEqual(_, split))
									.Where(_ => _.InventoryID == split.InventoryID && _.SubItemID == split.SubItemID && _.SiteID == split.SiteID && _.ShipmentNbr == orderShip.ShipmentNbr && _.IsAllocated == true)
									.Sum(_ => _.BaseQty);

								decimal? nextAllocatedQty = allocations.AsEnumerable()
									.RowCast<SOLineSplit>()
									.Where(_ => _.ParentSplitLineNbr == split.SplitLineNbr && _.IsAllocated == true)
									.Sum(_ => _.BaseQty);

								decimal? qtyHardAvail = siteStatusQtyHardAvail + prevAllocatedQty + nextAllocatedQty > 0 ? siteStatusQtyHardAvail + prevAllocatedQty + nextAllocatedQty : 0;
								qtyHardAvail = INUnitAttribute.ConvertFromBase(soOrderEntry.splits.Cache, split.InventoryID, split.UOM, (decimal)qtyHardAvail, INPrecision.QUANTITY);

								qtyToAllocate = Math.Min((decimal)unallocatedQty, (decimal)qtyHardAvail);
							}
							else
							{
								qtyToAllocate = unallocatedQty;
							}

							if (qtyToAllocate >= split.Qty - split.ShippedQty)
							{
								unallocatedQty -= split.Qty - split.ShippedQty;
							}
							else
							{
								unallocatedQty -= qtyToAllocate;
								split.Qty = split.ShippedQty + qtyToAllocate;
							}
						}
						else if (split.Qty >= unallocatedQty)
						{
							split.Qty = unallocatedQty;
							unallocatedQty = 0m;
						}
						else
						{
							unallocatedQty -= split.Qty;
						}

						bool shippedSplit = !string.IsNullOrEmpty(split.ShipmentNbr);
						split.Completed = false;
						split.ShipmentNbr = null;

						if (split.IsAllocated == true && !string.IsNullOrEmpty(split.LotSerialNbr)
							&& !string.IsNullOrEmpty(shipline.ShipmentNbr)
							&& !string.Equals(split.LotSerialNbr, shipline.LotSerialNbr, StringComparison.InvariantCultureIgnoreCase))
						{
							// 1. SN1 is allocated in SO#1, then it is changed in Shipment#1 to SN2. Shipment#1 is confirmed.
							// 2. SN1 is allocated or shipped or issued somewhere else.
							// 3. Correct Shipment#1 => trying to allocate both SN1 and SN2 and stuck.
							// To avoid this situation the allocation of SO#1 is cleared.
							INSiteLotSerial status =
								PXSelectReadonly<INSiteLotSerial,
								Where<INSiteLotSerial.inventoryID, Equal<Required<INSiteLotSerial.inventoryID>>,
									And<INSiteLotSerial.siteID, Equal<Required<INSiteLotSerial.siteID>>,
									And<INSiteLotSerial.lotSerialNbr, Equal<Required<INSiteLotSerial.lotSerialNbr>>>>>>.
								Select(Base, split.InventoryID, split.SiteID, split.LotSerialNbr);
							if (status == null || status.QtyHardAvail < split.BaseQty)
							{
								split.IsAllocated = false;
								split.LotSerialNbr = null;
								args.ShipLinesClearedSOAllocation.Add(shipline.LineNbr);
							}
						}

						SOLineSplit deletedSplit = null;
						if (split.Qty <= 0 && !shippedSplit || soOrderEntry.splits.Cache.GetStatus(split) == PXEntryStatus.Inserted)
						{
							soOrderEntry.splits.Delete(split);
							deletedSplit = split;
							split = null;
						}
						else
						{
							split = soOrderEntry.splits.Update(split);
						}

						//reattach demand from shipment back to SO schedules
						if (split != null && split.PlanID != null && shipline.LineNbr != null)
						{
							if (demand.TryGetValue(shipline.LineNbr, out List<INItemPlan> scheduledemand))
							{
								foreach (INItemPlan item in scheduledemand)
								{
									item.SupplyPlanID = split.PlanID;
									soOrderEntry.Caches[typeof(INItemPlan)].MarkUpdated(item, assertError: true);
								}
								demand.Remove(shipline.LineNbr);
							}
						}
						//reattach demand from deleted back orders back to SO schedules
						if (deletedSplit?.PlanID > 0 && deletedSplit.ParentSplitLineNbr != null)
						{
							SOLineSplit parentSplit = soOrderEntry.splits.Locate(new SOLineSplit
							{
								OrderType = deletedSplit.OrderType,
								OrderNbr = deletedSplit.OrderNbr,
								LineNbr = deletedSplit.LineNbr,
								SplitLineNbr = deletedSplit.ParentSplitLineNbr,
							});
							if (parentSplit != null)
							{
								foreach (INItemPlan plan in
									SelectFrom<INItemPlan>.
									Where<INItemPlan.supplyPlanID.IsEqual<@P.AsLong>>.
									View.Select(soOrderEntry, deletedSplit.PlanID))
								{
									plan.SupplyPlanID = parentSplit.PlanID;
									soOrderEntry.Caches[typeof(INItemPlan)].MarkUpdated(plan);
								}
							}
						}
					}

					SOOrder copy = PXCache<SOOrder>.CreateCopy(soOrderEntry.Document.Current);
					PXFormulaAttribute.CalcAggregate<SOLine.orderQty>(soOrderEntry.Transactions.Cache, copy);
					soOrderEntry.Document.Update(copy);

					SOOrder.Events
						.Select(e => e.GotShipmentCorrected)
						.FireOn(soOrderEntry, soOrderEntry.Document.Current);

					soOrderEntry.Save.Press();
				}
		}

		/// Overrides <seealso cref="SOShipmentEntry.GetShipLineSplitsToCorrectCommand(CorrectShipmentArgs)"/>
		[PXOverride]
		public BqlCommand GetShipLineSplitsToCorrectCommand(CorrectShipmentArgs args,
			Func<CorrectShipmentArgs, BqlCommand> base_GetShipLineSplitsToCorrectCommand)
		{
			var result = base_GetShipLineSplitsToCorrectCommand(args);

			result = BqlCommand.AppendJoin<
				LeftJoin<SOLineSplit,
					On<SOShipLineSplit.FK.OriginalOrderLineSplit>>>(result).
				WhereAnd<Where<SOShipLineSplit.origOrderType, IsNotNull>>();

			return result;
		}

		/// Overrides <seealso cref="SOShipmentEntry.GetUpdatedPlanByShipLineSplit(CorrectShipmentArgs, PXResult{INItemPlan})"/>
		[PXOverride]
		public INItemPlan GetUpdatedPlanByShipLineSplit(CorrectShipmentArgs args, PXResult<INItemPlan> pxResult,
			Func<CorrectShipmentArgs, PXResult<INItemPlan>, INItemPlan> base_GetUpdatedPlanByShipLineSplit)
		{
			SOShipLineSplit split = PXResult.Unwrap<SOShipLineSplit>(pxResult);
			SOOrderType ordertype = SOOrderType.PK.Find(Base, split.OrigOrderType);
			if (ordertype != null)
			{
				INItemPlan plan = base_GetUpdatedPlanByShipLineSplit(args, pxResult);
				SOLineSplit soLineSplit = PXResult.Unwrap<SOLineSplit>(pxResult);
				plan.OrigPlanID = soLineSplit?.PlanID;
				return plan;
			}

			return pxResult;
		}

		/// Overrides <seealso cref="SOShipmentEntry.UpdateShipLinesOnCorrectShipment(CorrectShipmentArgs)"/>
		[PXOverride]
		public void UpdateShipLinesOnCorrectShipment(CorrectShipmentArgs args,
			Action<CorrectShipmentArgs> base_UpdateShipLinesOnCorrectShipment)
		{
			// this is done to reset BackOrder plans back to Order Plans because SOLinePlanIDAttribute does not initialize plans normally
			foreach (PXResult<SOLineSplit2, SOLine, SOShipLine, INItemPlan> line2 in
				PXSelectJoin<SOLineSplit2,
				InnerJoin<SOLine, On<SOLine.orderType, Equal<SOLineSplit2.orderType>,
					And<SOLine.orderNbr, Equal<SOLineSplit2.orderNbr>,
					And<SOLine.lineNbr, Equal<SOLineSplit2.lineNbr>>>>,
				InnerJoin<SOShipLine, On<SOShipLine.origOrderType, Equal<SOLineSplit2.orderType>,
					And<SOShipLine.origOrderNbr, Equal<SOLineSplit2.orderNbr>,
					And<SOShipLine.origLineNbr, Equal<SOLineSplit2.lineNbr>,
					And<SOShipLine.origSplitLineNbr, Equal<SOLineSplit2.splitLineNbr>>>>>,
				InnerJoin<INItemPlan, On<INItemPlan.planID, Equal<SOLineSplit2.planID>>>>>,
				Where<SOShipLine.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>,
					And<SOShipLine.shipmentType, Equal<Current<SOShipment.shipmentType>>>>>.
				Select(Base))
			{
				SOLineSplit2 solinesplit2 = (SOLineSplit2)line2;
				SOLine soline = (SOLine)line2;
				SOShipLine soshipline = (SOShipLine)line2;
				INItemPlan plan = (INItemPlan)line2;

				SOShipLine shiplinecopy = PXCache<SOShipLine>.CreateCopy(soshipline);
				Base.CorrectShipLine(args.ShipLinesClearedSOAllocation, shiplinecopy);
				Base.UpdateOrigValues(shiplinecopy, soline, plan.PlanQty);

				Base.Caches[typeof(SOShipLine)].Update(shiplinecopy);
			}
		}

		/// Overrides <seealso cref="SOShipmentEntry.AfterCorrectShipment"/>
		[PXOverride]
		public void AfterCorrectShipment(
			Action base_AfterCorrectShipment)
		{
			base_AfterCorrectShipment();

			Base.Caches<SOOrder>().Clear();
			Base.Caches<SOOrder>().ClearQueryCache();
			Base.Caches<SOOrderSite>().Clear();
			Base.Caches<SOOrderSite>().ClearQueryCache();
			Base.Caches<SOLine2>().Clear();
			Base.Caches<SOLine2>().ClearQueryCache();
		}

		/// Overrides <seealso cref="SOShipmentEntry.GetBillToAddressContact"/>
		/// <returns>Address and contact from single related SOOrderShipment, in any other cases (null, null).</returns>
		[PXOverride]
		public Tuple<SOAddress, SOContact> GetBillToAddressContact(
			Func<Tuple<SOAddress, SOContact>> base_GetBillToAddressContact)
		{
			var soOrderList = OrderList.Select();
			SOAddress billToAddress = soOrderList.RowCast<SOAddress>().FirstOrDefault();
			SOContact billToContact = soOrderList.RowCast<SOContact>().FirstOrDefault();

			if (soOrderList.Count() == 1)
			{
				return new (billToAddress, billToContact);
			}

			return base_GetBillToAddressContact();
		}

		/// Overrides <seealso cref="SOShipLineSplitPlanDefaultValuesExtension.GetOrigDocumentNoteID(SOShipLine)"/>
		[PXOverride]
		public Guid? GetOrigDocumentNoteID(SOShipLine shipLine,
			Func<SOShipLine, Guid?> base_GetOrigDocumentNoteID)
		{
			SOOrder doc = SOOrder.PK.Find(Base, shipLine.OrigOrderType, shipLine.OrigOrderNbr);
			return doc?.NoteID;
		}

		/// Overrides <seealso cref="SOShipLineSplitPlanDefaultValuesExtension.UpdateINItemPlanFromLineSourceSplit(INItemPlan, SOShipLine)"/>
		[PXOverride]
		public INItemPlan UpdateINItemPlanFromLineSourceSplit(INItemPlan planRow, SOShipLine shipLine,
			Func<INItemPlan, SOShipLine, INItemPlan> base_UpdateINItemPlanFromLineSourceSplit)
		{
			SOLineSplit split = SOLineSplit.PK.Find(Base, shipLine.OrigOrderType, shipLine.OrigOrderNbr, shipLine.OrigLineNbr, shipLine.OrigSplitLineNbr);

			planRow.OrigPlanLevel = !string.IsNullOrEmpty(split.LotSerialNbr) ? INPlanLevel.LotSerial : INPlanLevel.Site;
			planRow.OrigPlanID = split.PlanID;
			planRow.IgnoreOrigPlan |= !string.IsNullOrEmpty(split.LotSerialNbr) &&
				!string.Equals(planRow.LotSerialNbr, split.LotSerialNbr, StringComparison.InvariantCultureIgnoreCase);

			return planRow;
		}

		#region ValidateShipComplete
		private void ValidateLineShipComplete(SOShipment shipment, ref string orderType, ref string orderNbr)
		{
			foreach (SOLine2 orderLine in soline.Cache.Updated)
			{
				bool theSameOrder = orderType == null || (orderType == orderLine.OrderType && orderNbr == orderLine.OrderNbr);

				if (theSameOrder && !object.Equals(soline.Cache.GetValueOriginal<SOLine2.baseShippedQty>(orderLine), orderLine.BaseShippedQty))
				{
					var orderShipment = new SOOrderShipment()
					{
						OrderType = orderLine.OrderType,
						OrderNbr = orderLine.OrderNbr,
						ShippingRefNoteID = shipment.NoteID
					};
					orderShipment = OrderList.Locate(orderShipment) ?? orderShipment;
					var orderShipmentStatus = OrderList.Cache.GetStatus(orderShipment);

					if (orderShipmentStatus.IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
					{
						continue;
					}

					if (!ValidateLineShipComplete(orderLine))
					{
						orderType = orderLine.OrderType;
						orderNbr = orderLine.OrderNbr;
					}
				}
			}
		}

		private bool ValidateLineShipComplete(SOLine2 orderLine)
		{
			if (orderLine.ShipComplete == SOShipComplete.ShipComplete && orderLine.LineType != SOLineType.MiscCharge &&
				orderLine.LineSign * orderLine.BaseShippedQty < orderLine.LineSign * orderLine.BaseOrderQty * orderLine.CompleteQtyMin / 100m)
			{
				if (orderLine.BaseShippedQty == 0m)
				{
					SOShipLine shipLine = SelectFrom<SOShipLine>.
						Where<SOShipLine.origOrderType.IsEqual<SOLine2.orderType.FromCurrent>.
							And<SOShipLine.origOrderNbr.IsEqual<SOLine2.orderNbr.FromCurrent>>.
							And<SOShipLine.origLineNbr.IsEqual<SOLine2.lineNbr.FromCurrent>>>.
						View.SelectSingleBound(Base, new object[] { orderLine });

					bool shipLineDeleted = shipLine == null;

					if (shipLineDeleted)
					{
						return true;
					}
				}

				var inventoryCD = InventoryItem.PK.Find(Base, orderLine.InventoryID)?.InventoryCD?.TrimEnd();
				PXTrace.WriteInformation(Messages.CannotSaveComplete_Line, inventoryCD, orderLine.OrderType, orderLine.OrderNbr);

				return false;
			}

			return true;
		}

		private void ValidateOrderShipComplete(SOShipment shipment, ref string orderType, ref string orderNbr)
		{
			if (!Base.Transactions.Cache.Deleted.Any_() &&
				!Base.Transactions.Cache.Inserted.Any_() &&
				object.Equals(Base.Document.Cache.GetValueOriginal<SOShipment.shipDate>(shipment), shipment.ShipDate))
			{
				return;
			}

			var shipLines = new Lazy<HashSet<(string orderType, string orderNbr, int? lineNbr)>>(() =>
				Base.Transactions.View.SelectMultiBound(new object[] { shipment }).
				RowCast<SOShipLine>().
				Select(l => (l.OrigOrderType, l.OrigOrderNbr, l.OrigLineNbr)).
				ToHashSet());

			foreach (var order in OrderList.View.SelectMultiBound(new object[] { shipment }).RowCast<SOOrderShipment>())
			{
				bool shipComplete = order.ShipComplete == SOShipComplete.ShipComplete;
				bool theSameOrder = orderType == null || (orderType == order.OrderType && orderNbr == order.OrderNbr);

				if (shipComplete && theSameOrder && !ValidateOrderShipComplete(shipLines.Value, order))
				{
					orderType = order.OrderType;
					orderNbr = order.OrderNbr;
					break;
				}
			}
		}

		private bool ValidateOrderShipComplete(HashSet<(string orderType, string orderNbr, int? lineNbr)> shiplinesLines, SOOrderShipment order)
		{
			bool valid = true;

			var lines =
				SelectFrom<SOLine2>.
				Where<SOLine2.orderType.IsEqual<SOOrderShipment.orderType.FromCurrent>.
					And<SOLine2.orderNbr.IsEqual<SOOrderShipment.orderNbr.FromCurrent>>.
					And<SOLine2.siteID.IsEqual<SOOrderShipment.siteID.FromCurrent>>.
					And<SOLine2.operation.IsEqual<SOOrderShipment.operation.FromCurrent>>.
					And<SOLine2.completed.IsNotEqual<True>>.
					And<SOLine2.lineType.IsNotEqual<SOLineType.miscCharge>>.
					And<SOLine2.shipDate.IsLessEqual<SOOrderShipment.shipDate.FromCurrent>>.
					And<SOLine2.pOSource.IsNull.Or<SOLine2.pOSource.IsNotEqual<INReplenishmentSource.dropShipToOrder>>>>.
				View.ReadOnly.SelectMultiBound(Base, new object[] { order });

			foreach (SOLine2 line in lines)
			{
				if (!shiplinesLines.Contains((line.OrderType, line.OrderNbr, line.LineNbr)))
				{
					valid = false;

					var inventoryCD = InventoryItem.PK.Find(Base, line.InventoryID)?.InventoryCD?.TrimEnd();
					PXTrace.WriteInformation(Messages.CannotSaveComplete_Order, line.OrderType, line.OrderNbr, inventoryCD);
				}
			}

			return valid;
		}
		#endregion

		#region Discount
		private DiscountEngine<SOShipLine, SOShipmentDiscountDetail> _discountEngine => DiscountEngineProvider.GetEngineFor<SOShipLine, SOShipmentDiscountDetail>();

		protected void AllocateGroupFreeItems(SOOrder order)
		{
			Dictionary<DiscKey, decimal> freeItems = new Dictionary<DiscKey, decimal>();
			List<SOShipLine> shipLinesToCheck = new List<SOShipLine>();
			bool freeItemPresent = false;

			foreach (SOShipLine line in Base.Transactions.Select())
			{
				if (line.OrigOrderType == order.OrderType && line.OrigOrderNbr == order.OrderNbr && line.IsFree == false)
				{
					shipLinesToCheck.Add(line);
				}
				if (line.IsFree == true)
				{
					freeItemPresent = true;
				}
			}

			bool useBaseQty = DiscountEngine.ApplyQuantityDiscountByBaseUOMForAR(Base);

			if (freeItemPresent)
			{
				soorder.Current = order;
				PXCache cache = Base.Caches[typeof(SOLine)];
				PXSelectBase<SOLine> transactions = new PXSelect<SOLine, Where<SOLine.orderType, Equal<Current<SOOrder.orderType>>, And<SOLine.orderNbr, Equal<Current<SOOrder.orderNbr>>>>>(Base);
				PXSelectBase<SOOrderDiscountDetail> discountdetail =
					new PXSelect<SOOrderDiscountDetail,
					Where<SOOrderDiscountDetail.orderType, Equal<Current<SOOrder.orderType>>,
						And<SOOrderDiscountDetail.orderNbr, Equal<Current<SOOrder.orderNbr>>>>>(Base);

				TwoWayLookup<SOOrderDiscountDetail, SOLine> discountCodesWithApplicableSOLines = DiscountEngineProvider.GetEngineFor<SOLine, SOOrderDiscountDetail>().
					GetListOfLinksBetweenDiscountsAndDocumentLines(cache, transactions, discountdetail);

				if (Base.sosetup.Current.FreeItemShipping == FreeItemShipType.Proportional)
				{
					foreach (SOOrderDiscountDetail dsGroup in discountCodesWithApplicableSOLines.LeftValues.Where(x => x.FreeItemQty > 0m && x.SkipDiscount != true))
					{
						decimal shippedQty = 0m;
						decimal shippedGroupQty = 0m;
						foreach (SOLine soLine in discountCodesWithApplicableSOLines.RightsFor(dsGroup))
						{
							foreach (SOShipLine shipLine in shipLinesToCheck)
							{
								if (soLine.LineNbr == shipLine.OrigLineNbr)
								{
									shippedGroupQty += ((useBaseQty ? shipLine.BaseShippedQty : shipLine.ShippedQty) ?? 0m);
								}
							}
						}

						shippedQty = (shippedGroupQty * (decimal)dsGroup.FreeItemQty / (decimal)dsGroup.DiscountableQty);

						DiscKey discKey = new DiscKey(dsGroup.DiscountID, dsGroup.DiscountSequenceID, (int)dsGroup.FreeItemID);
						freeItems.Add(discKey, Math.Floor(shippedQty));
					}
				}
				else
				{
					//Ship on last shipment
					foreach (SOOrderDiscountDetail dsGroup in discountCodesWithApplicableSOLines.LeftValues.Where(x => x.FreeItemQty > 0m && x.SkipDiscount != true))
					{
						decimal shippedBOGroupQty = 0m;
						decimal orderBOGroupQty = 0m;
						decimal shippedGroupQty = 0m;
						decimal orderGroupQty = 0m;

						decimal shippedQty = 0m;
						foreach (SOLine soLine in discountCodesWithApplicableSOLines.RightsFor(dsGroup))
						{
							SOLine2 keys = new SOLine2
							{
								OrderType = soLine.OrderType,
								OrderNbr = soLine.OrderNbr,
								LineNbr = soLine.LineNbr
							};

							SOLine2 solineWithUpdatedShippedQty = Base.Caches<SOLine2>().Locate(keys);
							if (solineWithUpdatedShippedQty != null)
							{
								orderGroupQty += soLine.Qty ?? 0m;
								if (soLine.ShipComplete == SOShipComplete.BackOrderAllowed)
								{
									orderBOGroupQty += soLine.Qty ?? 0m;
									if (solineWithUpdatedShippedQty.ShippedQty >= soLine.OrderQty)
									{
										if (soLine.LineNbr == solineWithUpdatedShippedQty.LineNbr)
										{
											shippedBOGroupQty += solineWithUpdatedShippedQty.ShippedQty ?? 0m;
										}
									}
								}
								else
								{
									shippedGroupQty += solineWithUpdatedShippedQty.ShippedQty ?? 0m;
								}
							}
						}

						if (shippedGroupQty + shippedBOGroupQty < orderGroupQty)
						{
							shippedQty = ((shippedGroupQty + shippedBOGroupQty) / (decimal)dsGroup.DiscountableQty) * (decimal)dsGroup.FreeItemQty;
						}
						else
						{
							shippedQty = (decimal)dsGroup.FreeItemQty;
						}

						DiscKey discKey = new DiscKey(dsGroup.DiscountID, dsGroup.DiscountSequenceID, (int)dsGroup.FreeItemID);
						freeItems.Add(discKey, shippedBOGroupQty >= orderBOGroupQty ? Math.Floor(shippedQty) : 0m);
					}
				}

				foreach (KeyValuePair<DiscKey, decimal> kv in freeItems)
				{
					SOShipmentDiscountDetail sdd = new SOShipmentDiscountDetail
					{
						Type = DiscountType.Line,
						OrderType = order.OrderType,
						OrderNbr = order.OrderNbr,
						DiscountID = kv.Key.DiscID,
						DiscountSequenceID = kv.Key.DiscSeqID,
						FreeItemID = kv.Key.FreeItemID,
						FreeItemQty = kv.Value
					};

					UpdateInsertDiscountTrace(sdd);
				}
			}
		}

		private void UpdateInsertDiscountTrace(SOShipmentDiscountDetail newTrace)
		{
			SOShipmentDiscountDetail trace =
				PXSelect<SOShipmentDiscountDetail,
				Where<SOShipmentDiscountDetail.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>,
					And<SOShipmentDiscountDetail.orderType, Equal<Required<SOShipmentDiscountDetail.orderType>>,
					And<SOShipmentDiscountDetail.orderNbr, Equal<Required<SOShipmentDiscountDetail.orderNbr>>,
					And<SOShipmentDiscountDetail.type, Equal<Required<SOShipmentDiscountDetail.type>>,
					And<SOShipmentDiscountDetail.discountID, Equal<Required<SOShipmentDiscountDetail.discountID>>,
					And<SOShipmentDiscountDetail.discountSequenceID, Equal<Required<SOShipmentDiscountDetail.discountSequenceID>>>>>>>>>.
				Select(Base, newTrace.OrderType, newTrace.OrderNbr, newTrace.Type, newTrace.DiscountID, newTrace.DiscountSequenceID);

			if (trace != null)
			{
				trace.DiscountableQty = newTrace.DiscountableQty;
				trace.DiscountPct = newTrace.DiscountPct;
				trace.FreeItemID = newTrace.FreeItemID;
				trace.FreeItemQty = newTrace.FreeItemQty;

				_discountEngine.UpdateDiscountDetail(DiscountDetails.Cache, DiscountDetails, trace);
			}
			else
			{
				_discountEngine.InsertDiscountDetail(DiscountDetails.Cache, DiscountDetails, newTrace);
			}
		}

		protected void AdjustFreeItemLines()
		{
			foreach (SOShipLine line in Base.Transactions.Select())
			{
				if (line.IsFree == true && line.ManualDisc != true)
				{
					AdjustFreeItemLines(line);
				}
			}

			Base.Transactions.View.RequestRefresh();
		}

		private bool isSkipAdjustFreeItemLines = false;
		public class SkipAdjustFreeItemLinesScope : IDisposable
		{
			private readonly SOOrderExtension parent;

			public SkipAdjustFreeItemLinesScope(SOOrderExtension shipmentEntry)
			{
				parent = shipmentEntry;
				parent.isSkipAdjustFreeItemLines = true;
			}

			void IDisposable.Dispose()
			{
				parent.isSkipAdjustFreeItemLines = false;
			}
		}

		private void AdjustFreeItemLines(SOShipLine line)
		{
			if (isSkipAdjustFreeItemLines)
			{
				return;
			}

			PXSelectBase<SOShipmentDiscountDetail> select =
				new PXSelect<SOShipmentDiscountDetail,
				Where<SOShipmentDiscountDetail.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>,
					And<SOShipmentDiscountDetail.freeItemID, Equal<Required<SOShipmentDiscountDetail.freeItemID>>,
					And<SOShipmentDiscountDetail.orderType, Equal<Required<SOShipmentDiscountDetail.orderType>>,
					And<SOShipmentDiscountDetail.orderNbr, Equal<Required<SOShipmentDiscountDetail.orderNbr>>>>>>>(Base);

			PXResultset<SOShipmentDiscountDetail> shipmentDiscountDetails = select.Select(line.InventoryID, line.OrigOrderType, line.OrigOrderNbr);
			if (shipmentDiscountDetails.Count != 0)
			{
				decimal? qtyTotal = 0;
				foreach (SOShipmentDiscountDetail item in shipmentDiscountDetails)
				{
					if (item.FreeItemID != null && item.FreeItemQty != null && item.FreeItemQty.Value > 0)
					{
						qtyTotal += item.FreeItemQty.Value;
					}
				}

				SOShipLine oldLine = PXCache<SOShipLine>.CreateCopy(line);
				oldLine.ShippedQty = qtyTotal;
				Base.FreeItems.Update(oldLine);
			}
			//Note: Do not delete Free item line if its qty = 0.
			//New free item is not inserted if the qty of the original line is increased.
		}

		private struct DiscKey
		{
			private readonly string discID;
			private readonly string discSeqID;
			private readonly int freeItemID;

			public string DiscID => discID;
			public string DiscSeqID => discSeqID;
			public int FreeItemID => freeItemID;

			public DiscKey(string discID, string discSeqID, int freeItemID)
			{
				this.discID = discID;
				this.discSeqID = discSeqID;
				this.freeItemID = freeItemID;
			}
		}
		#endregion

		protected virtual bool AnySelected<TSelectedField>(PXCache cache)
			where TSelectedField : IBqlField
		{
			return cache.Cached.Cast<IBqlTable>().Any(
				p => (bool?)cache.GetValue<TSelectedField>(p) == true
					&& cache.GetStatus(p).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted));
		}

		protected virtual bool SyncLineWithOrder(SOShipLine row)
		{
			if (row.ShippedQty == 0)
			{
				var soLine = PXParentAttribute.SelectParent<SOLine2>(Base.Transactions.Cache, row);
				if (soLine != null)
				{
					return soLine.SiteID == row.SiteID;
				}
			}
			return true;
		}

		protected virtual void SyncShipDateWithLinks(SOShipment shipment)
		{
			var cache = OrderList.Cache;

			foreach (SOOrderShipment link in OrderList.Select())
			{
				if (link.ShipmentType != SOShipmentType.DropShip)
				{
					cache.SetValue<SOOrderShipment.shipDate>(link, shipment.ShipDate);
					cache.MarkUpdated(link, assertError: true);
				}
			}
		}

		protected virtual void UpdateShipmentCntr(PXCache sender, SOOrderShipment row, short? Counter)
		{
			SOOrder order = PXParentAttribute.SelectParent<SOOrder>(sender, row);
			if (order != null)
			{
				order.ShipmentDeleted = (Counter == -1) ? true : null;
				order.ShipmentCntr += Counter;
				if (row.Confirmed == false)
				{
					order.OpenShipmentCntr += Counter;
				}
				soorder.Cache.Update(order);
			}
			SOOrderSite orderSite = PXParentAttribute.SelectParent<SOOrderSite>(sender, row);
			if (orderSite != null && Counter != 0)
			{
				orderSite.ShipmentCntr += Counter;
				if (row.Confirmed == false)
				{
					orderSite.OpenShipmentCntr += Counter;
				}

				OrderSite.Update(orderSite);
			}
		}

		private void UpdateManualFreightCost(SOShipment shipment, SOOrderShipment sOOrderShipment, decimal? oldShipmentQty, decimal? newShipmentQty, bool newOrderSelected = false)
		{
			SOOrder order = soorder.Select(sOOrderShipment.OrderType, sOOrderShipment.OrderNbr);
			if (shipment != null && order != null && order.OrderQty != null && order.OrderQty > 0)
			{
				Carrier carrier = Carrier.PK.Find(Base, order.ShipVia);
				if (carrier != null && carrier.CalcMethod == CarrierCalcMethod.Manual)
				{
					if (Base.sosetup.Current?.FreightAllocation == FreightAllocationList.FullAmount && (order.ShipmentCntr > 1))
					{
						return;
					}

					if (Base.sosetup.Current != null)
					{
						SOShipment shipmentCopy = PXCache<SOShipment>.CreateCopy(shipment);
						decimal? orderFreightCost = order.FreightCost;
						decimal? shipmentFreightCost = shipmentCopy.CuryFreightCost;

						if (Base.sosetup.Current.FreightAllocation == FreightAllocationList.Prorate)
						{
							decimal previousValue = PXCurrencyAttribute.BaseRound(Base, (oldShipmentQty / order.OrderQty) * orderFreightCost ?? 0m);
							decimal newValue = PXCurrencyAttribute.BaseRound(Base, (newShipmentQty / order.OrderQty) * orderFreightCost ?? 0m);

							shipmentFreightCost += -previousValue + newValue;

							shipmentCopy.CuryFreightCost = Math.Max((decimal)shipmentFreightCost, 0m);
							if (Base.Document.Cache.GetStatus(shipment).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
							{
								Base.Document.Update(shipmentCopy);
							}
						}
						else if (newOrderSelected)
						{
							shipmentFreightCost += order.FreightCost;

							shipmentCopy.CuryFreightCost = Math.Max((decimal)shipmentFreightCost, 0m);
							Base.Document.Update(shipmentCopy);
						}
					}
				}
			}
		}

		protected virtual void RestoreCustomerOrderNbr()
		{
			SOShipment shipment = Base.Document.Current;
			if (shipment == null || shipment.OrderCntr != 1 || shipment.CustomerOrderNbr != null)
			{
				return;
			}

			// If we have single Order within shipment we should fill CustomerOrderNbr.
			SOOrderShipment orderShipment = OrderListSimple.Select();
			if (orderShipment == null)
			{
				return;
			}

			SOOrder order = PXParentAttribute.SelectParent<SOOrder>(OrderListSimple.Cache, orderShipment);
			if (!string.IsNullOrEmpty(order.CustomerOrderNbr))
			{
				shipment.CustomerOrderNbr = order.CustomerOrderNbr;
				Base.Document.Update(shipment);
			}
		}

		protected virtual void ResetManualPackageFlag()
		{
			SOShipment shipment = Base.Document.Current;
			if (shipment == null || shipment.OrderCntr != 0)
			{
				return;
			}

			shipment.IsManualPackage = null;
			Base.Document.Update(shipment);
		}

		protected virtual void ValidateLineType(SOLine line, InventoryItem item, string message)
		{
			if (item.KitItem == true && item.StkItem != true && line.LineType == SOLineType.NonInventory)
			{
				throw new PXException(message, line.LineNbr, line.OrderNbr);
			}
		}

		protected virtual decimal? GetQtyHardAvailFromSiteStatus(PXGraph docgraph, SOLineSplit split)
		{
			var accum = new SiteStatusByCostCenter()
			{
				InventoryID = split.InventoryID,
				SiteID = split.SiteID,
				SubItemID = split.SubItemID,
				CostCenterID = split.CostCenterID,
			};
			accum = docgraph.Caches<SiteStatusByCostCenter>().Insert(accum);

			var stat = INSiteStatusByCostCenter.PK.Find(docgraph, split.InventoryID, split.SubItemID, split.SiteID, split.CostCenterID);

			return accum.QtyHardAvail + (stat?.QtyHardAvail ?? 0m);
		}

		protected virtual OrigSOLineSplitSet CollectShipmentOrigSOLineSplits()
		{
			var ret = new OrigSOLineSplitSet();
			PXSelectBase<SOShipLine> cmd = new PXSelectReadonly<SOShipLine, Where<SOShipLine.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>>>(Base);
			using (new PXFieldScope(cmd.View, typeof(SOShipLine.shipmentNbr), typeof(SOShipLine.lineNbr),
				typeof(SOShipLine.origOrderType), typeof(SOShipLine.origOrderNbr), typeof(SOShipLine.origLineNbr), typeof(SOShipLine.origSplitLineNbr)))
			{
				foreach (SOShipLine sl in cmd.Select())
				{
					ret.Add(sl);
				}
			}
			foreach (SOShipLine sl in Base.Transactions.Cache.Deleted)
			{
				ret.Remove(sl);
			}
			foreach (SOShipLine sl in Base.Transactions.Cache.Inserted)
			{
				ret.Add(sl);
			}
			return ret;
		}

		public class OrigSOLineSplitSet : HashSet<SOShipLine>
		{
			public class SplitComparer : IEqualityComparer<SOShipLine>
			{
				public bool Equals(SOShipLine a, SOShipLine b)
				{
					return a.OrigOrderType == b.OrigOrderType && a.OrigOrderNbr == b.OrigOrderNbr &&
						a.OrigLineNbr == b.OrigLineNbr && a.OrigSplitLineNbr == b.OrigSplitLineNbr;
				}

				public int GetHashCode(SOShipLine a)
				{
					unchecked
					{
						int hash = 17;
						hash = hash * 23 + a.OrigOrderType?.GetHashCode() ?? 0;
						hash = hash * 23 + a.OrigOrderNbr?.GetHashCode() ?? 0;
						hash = hash * 23 + a.OrigLineNbr.GetHashCode();
						hash = hash * 23 + a.OrigSplitLineNbr.GetHashCode();
						return hash;
					}
				}
			}

			private readonly SOShipLine _shipLine = new SOShipLine();

			public OrigSOLineSplitSet()
				: base(new SplitComparer())
			{
			}

			public bool Contains(SOLineSplit sls)
			{
				_shipLine.OrigOrderType = sls.OrderType;
				_shipLine.OrigOrderNbr = sls.OrderNbr;
				_shipLine.OrigLineNbr = sls.LineNbr;
				_shipLine.OrigSplitLineNbr = sls.SplitLineNbr;
				return this.Contains(_shipLine);
			}
		}
	}
}

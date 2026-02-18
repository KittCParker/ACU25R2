using System;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;
using PX.Objects.SO.Models;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	/// <summary>
	/// An extension of the <see cref="SOShipmentEntry"/> graph and
	/// the <see cref="SOOrderExtension"/> and <see cref="UpdateInventoryExtension"/> graph extensions.
	/// This extension works with the relations between the <see cref="SOOrder"/> and <see cref="SOShipment"/> entities upon update of the inventory.
	/// The extension uses the extension points that are available in <see cref="UpdateInventoryExtension"/>
	/// to inject the logic from <see cref="SOOrderExtension"/>.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class UpdateInventorySOExtension : PXGraphExtension<UpdateInventoryExtension, SOOrderExtension, SOShipmentEntry>
	{
		/// Overrides <seealso cref="UpdateInventoryExtension.GetPostShipmentArgs(SOShipment, INRegisterEntryBase, DocumentList{INRegister})"/>
		[PXOverride]
		public IEnumerable<PostShipmentArgs> GetPostShipmentArgs(SOShipment shiporder, INRegisterEntryBase docgraph, DocumentList<INRegister> list,
			Func<SOShipment, INRegisterEntryBase, DocumentList<INRegister>, IEnumerable<PostShipmentArgs>> base_GetPostShipmentArgs)
		{
			return GetPostShipmentArgsInternal(shiporder, docgraph, list);
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.GetShipLinesForDemandCommandAndParameters(PostShipmentArgs)"/>
		[PXOverride]
		public (BqlCommand, object[]) GetShipLinesForDemandCommandAndParameters(PostShipmentArgs args,
			Func<PostShipmentArgs, (BqlCommand, object[])> base_GetShipLinesForDemandCommand)
		{
			(BqlCommand command, object[] parameters) = base_GetShipLinesForDemandCommand(args);

			command = command.
				WhereAnd<Where<SOShipLine.origOrderType.IsEqual<P.AsString>.
					And<SOShipLine.origOrderNbr.IsEqual<P.AsString>>>>();

			return new(command, new List<object>(parameters) { args.SourceDocType, args.SourceDocNbr }.ToArray());
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.GetShipLinesToPostShipmentCommandAndParameters(PostShipmentArgs)"/>
		[PXOverride]
		public (BqlCommand, object[]) GetShipLinesToPostShipmentCommandAndParameters(PostShipmentArgs args,
			Func<PostShipmentArgs, (BqlCommand, object[])> base_GetShipLinesToPostShipmentCommand)
		{
			(BqlCommand command, object[] parameters) = base_GetShipLinesToPostShipmentCommand(args);

			command = BqlCommand.AppendJoin<
				LeftJoin<SOLine,
					On<SOLine.orderType, Equal<SOShipLine.origOrderType>,
					And<SOLine.orderNbr, Equal<SOShipLine.origOrderNbr>,
					And<SOLine.lineNbr, Equal<SOShipLine.origLineNbr>>>>>>(command).
				WhereAnd<Where<SOShipLine.origOrderType.IsEqual<@P.AsString.ASCII>.
					And<SOShipLine.origOrderNbr.IsEqual<@P.AsString>>>>();

			return new(command, new List<object>(parameters) { args.SourceDocType, args.SourceDocNbr }.ToArray());
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.SetINTranFromShipLine(INTran, PostShipmentArgs, GL.Branch, PXResult{SOShipLine})"/>
		[PXOverride]
		public void SetINTranFromShipLine(INTran newline, PostShipmentArgs args, GL.Branch branch, PXResult<SOShipLine> pxResult,
			Action<INTran, PostShipmentArgs, GL.Branch, PXResult<SOShipLine>> base_SetINTranFromShipLine)
		{
			base_SetINTranFromShipLine(newline, args, branch, pxResult);

			SOShipLine shipLine = pxResult;
			AR.ARTran artran = PXResult.Unwrap<AR.ARTran>(pxResult);
			SOShipLineSplit shipLineSplit = PXResult.Unwrap<SOShipLineSplit>(pxResult);

			SOLine soLine = PXResult.Unwrap<SOLine>(pxResult);
			SOOrderType ordertype = SOOrderType.PK.Find(Base, args.SourceDocType);

			bool artranReleased = (artran?.Released == true);
			newline.BranchID = args.ShipmentType == SOShipmentType.Transfer ? branch.BranchID : (artranReleased ? artran.BranchID : soLine.BranchID);

			bool shippedNotInvoicedScenario = !artranReleased && shipLine.OrigOrderNbr != null && shipLine.ShipmentNbr != null && ordertype?.UseShippedNotInvoiced == true;
			newline.UpdateShippedNotInvoiced = shippedNotInvoicedScenario;
			if (shippedNotInvoicedScenario)
			{
				newline.COGSAcctID = ordertype.ShippedNotInvoicedAcctID;
				newline.COGSSubID = ordertype.ShippedNotInvoicedSubID;
			}

			Lazy<bool?> cogsSubFromSales = new Lazy<bool?>(() =>
			{
				var item = InventoryItem.PK.Find(Base, shipLineSplit.InventoryID);
				var postClass = INPostClass.PK.Find(Base, item?.PostClassID);
				return postClass?.COGSSubFromSales;
			});
			if (ordertype.Behavior != SOBehavior.TR && (ordertype.ARDocType != AR.ARDocType.NoUpdate || cogsSubFromSales.Value == true))
			{
				newline.AcctID = artran.AccountID ?? soLine.SalesAcctID;
				newline.SubID = artran.SubID ?? soLine.SalesSubID;

				if (newline.AcctID == null)
				{
					throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<SOLine.salesAcctID>(Base.Caches<SOLine>()));
				}

				if (newline.SubID == null)
				{
					throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<SOLine.salesSubID>(Base.Caches<SOLine>()));
				}
			}
			newline.InventorySource = soLine.InventorySource;

			if (shipLine.InventoryID != shipLineSplit.InventoryID)
			{
				newline.UnitCost = GetNSKitComponentUnitCost(soLine, shipLine, shipLineSplit) ?? 0;
			}
			else
			{
				newline.UnitCost = GetINTranUnitCost(soLine, shipLine, shipLineSplit);
			}
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.ShouldReleaseShipmentOnPost(PostShipmentArgs, List{INItemPlan})"/>
		[PXOverride]
		public bool ShouldReleaseShipmentOnPost(PostShipmentArgs args, List<INItemPlan> reattachedPlans,
			Func<PostShipmentArgs, List<INItemPlan>, bool> base_ShouldReleaseShipmentOnPost)
		{
			bool shipmentReleased = base_ShouldReleaseShipmentOnPost(args, reattachedPlans);

			INRegisterEntryBase docgraph = args.INRegisterEntry;

			if (args.SourceDocEntry.IsValueCreated && args.SourceDocEntry.Value is SOOrderEntry soOrderEntry)
			{
				soOrderEntry.Save.Press();
			}

			PXResultset<SOOrderShipment> res =
				PXSelect<SOOrderShipment,
				Where<SOOrderShipment.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
					And<SOOrderShipment.shipmentType, Equal<Required<SOOrderShipment.shipmentType>>>>>.
				Select(Base, args.ShipmentNbr, args.ShipmentType);

			foreach (SOOrderShipment item in res)
			{
				if (item.OrderType == args.SourceDocType && item.OrderNbr == args.SourceDocNbr)
				{
					item.InvtDocType = docgraph.INRegisterDataMember.Current.DocType;
					item.InvtRefNbr = docgraph.INRegisterDataMember.Current.RefNbr;
					item.InvtNoteID = docgraph.INRegisterDataMember.Current.NoteID;

					Base1.OrderList.Update(item);

					UpdatePlansRefNoteID(item, item.InvtNoteID, reattachedPlans);
				}

				shipmentReleased &= item.InvtRefNbr != null || item.CreateINDoc == false;
			}

			return shipmentReleased;
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.SplitDemandAndAssignSupply(PostShipmentArgs, SOShipLine, INItemPlan, INTranSplit, decimal?)"/>
		[PXOverride]
		public decimal? SplitDemandAndAssignSupply(PostShipmentArgs args, SOShipLine line, INItemPlan demandPlan, INTranSplit newsplit, decimal? restShipQty,
			Func<PostShipmentArgs, SOShipLine, INItemPlan, INTranSplit, decimal?, decimal?> base_SplitDemandAndAssignSupply)
		{
			if (args.SourceDocEntry.Value is not SOOrderEntry orderEntry || !LoadDemandOrder(orderEntry, demandPlan))
			{
				return 0m;
			}

			demandPlan.SupplyPlanID = newsplit.PlanID;
			orderEntry.Caches<INItemPlan>().MarkUpdated(demandPlan, assertError: true);
			decimal? restDemandQty = demandPlan.PlanQty - restShipQty;

			// 1. create first split and assign part to the back ordered qty in the transfer order if any
			PXResult<SOLineSplit> backOrdered =
				SelectFrom<SOLineSplit>.
				InnerJoin<INItemPlan>.On<SOLineSplit.FK.ItemPlan>.
				Where<SOLineSplit.orderType.IsEqual<SOShipLine.origOrderType.FromCurrent>.
					And<SOLineSplit.orderNbr.IsEqual<SOShipLine.origOrderNbr.FromCurrent>.
					And<SOLineSplit.lineNbr.IsEqual<SOShipLine.origLineNbr.FromCurrent>.
					And<SOLineSplit.parentSplitLineNbr.IsEqual<SOShipLine.origSplitLineNbr.FromCurrent>.
					And<SOLineSplit.completed.IsEqual<False>>>>>>.
				View.SelectSingleBound(orderEntry, new[] { line });
			if (backOrdered != null)
			{
				INItemPlan backOrderedPlan = PXResult.Unwrap<INItemPlan>(backOrdered);
				decimal? assignedToBackOrderQty = restDemandQty <= backOrderedPlan.PlanQty ? restDemandQty : backOrderedPlan.PlanQty;

				InsertNewSOLineSplit(orderEntry, assignedToBackOrderQty, backOrderedPlan.PlanID);

				restDemandQty -= assignedToBackOrderQty;
			}
			// 2. create second split for the rest qty to create a new transfer order further
			if (restDemandQty > 0m)
			{
				InsertNewSOLineSplit(orderEntry, restDemandQty, null);

				restDemandQty = 0m;
			}

			return restShipQty;
		}

		/// Overrides <seealso cref="UpdateInventoryExtension.ShouldReleaseTransferOnPost(PostShipmentArgs, SOShipment)"/>
		[PXOverride]
		public bool ShouldReleaseTransferOnPost(PostShipmentArgs args, SOShipment shipment,
			Func<PostShipmentArgs, SOShipment, bool> base_ShouldReleaseTransferOnPost)
		{
			return PXParentAttribute.SelectChildren(Base1.OrderList.Cache, shipment, typeof(SOShipment)).
				Cast<SOOrderShipment>().All(s => s.CreateINDoc != true);
		}

		private IEnumerable<PostShipmentArgs> GetPostShipmentArgsInternal(SOShipment shiporder, INRegisterEntryBase docgraph, DocumentList<INRegister> list)
		{
			foreach (PXResult<SOOrderShipment, SOOrder> res in
				PXSelectJoin<SOOrderShipment,
				InnerJoin<SOOrder, On<SOOrder.orderType, Equal<SOOrderShipment.orderType>,
					And<SOOrder.orderNbr, Equal<SOOrderShipment.orderNbr>>>>,
				Where<SOOrderShipment.shipmentType, Equal<Current<SOShipment.shipmentType>>,
					And<SOOrderShipment.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>,
					And<SOOrderShipment.invtRefNbr, IsNull>>>,
				OrderBy<Asc<SOOrderShipment.shipmentNbr>>>.
				SelectMultiBound(Base, new object[] { shiporder }))
			{
				yield return new(docgraph, res, res, list, null);
			}
		}

		private decimal? GetNSKitComponentUnitCost(SOLine soline, SOShipLine line, SOShipLineSplit split)
		{
			INTran invoiced = null;

			if (line.Operation == SOOperation.Receipt)
			{
				invoiced =
					SelectFrom<INTran>.
					Where<INTran.sOOrderType.IsEqual<SOShipLineSplit.origOrderType.FromCurrent>.
						And<INTran.sOOrderNbr.IsEqual<SOShipLineSplit.origOrderNbr.FromCurrent>>.
						And<INTran.sOOrderLineNbr.IsEqual<SOShipLineSplit.origLineNbr.FromCurrent>>.
						And<INTran.inventoryID.IsEqual<SOShipLineSplit.inventoryID.FromCurrent>>>.
					View.SelectSingleBound(Base, new[] { split });
				if (invoiced != null)
				{
					return invoiced.UnitCost;
				}

				var itemSite = INItemSite.PK.Find(Base, split.InventoryID, split.SiteID);
				if (itemSite?.TranUnitCost != null)
				{
					return itemSite.TranUnitCost;
				}
				else
				{
					var branch = GL.Branch.PK.Find(Base, soline.BranchID);
					var itemCost = INItemCost.PK.Find(Base, split.InventoryID, branch?.BaseCuryID);
					return itemCost?.TranUnitCost ?? 0m;
				}
			}

			PXResultset<INTran> resultset =
				PXSelectJoin<INTran,
				InnerJoin<AR.ARTran,
					On<AR.ARTran.tranType, Equal<INTran.aRDocType>,
						And<AR.ARTran.refNbr, Equal<INTran.aRRefNbr>,
						And<AR.ARTran.lineNbr, Equal<INTran.aRLineNbr>>>>>,
				Where<AR.ARTran.tranType, Equal<Required<AR.ARTran.tranType>>,
					And<AR.ARTran.refNbr, Equal<Required<AR.ARTran.refNbr>>,
					And<AR.ARTran.inventoryID, Equal<Required<AR.ARTran.inventoryID>>,
					And<INTran.inventoryID, Equal<Required<INTran.inventoryID>>>>>>>.
				Select(Base, soline.InvoiceType, soline.InvoiceNbr, line.InventoryID, split.InventoryID);
			if (!string.IsNullOrEmpty(split.LotSerialNbr))
			{
				invoiced = resultset.AsEnumerable().Where(intran => string.Equals(((INTran)intran).LotSerialNbr, split.LotSerialNbr, StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
				if (invoiced != null)
				{
					return invoiced.UnitCost;
				}
			}
			invoiced = resultset;
			if (invoiced != null)
			{
				return invoiced.UnitCost;
			}

			return null;
		}

		private decimal? GetINTranUnitCost(SOLine soline, SOShipLine line, SOShipLineSplit split)
		{
			if (line.Operation == SOOperation.Receipt &&
				!string.IsNullOrEmpty(line.LotSerialNbr) &&
				InventoryItem.PK.Find(Base, line.InventoryID)?.ValMethod == INValMethod.Specific)
			{
				var origINTranCosts =
					SelectFrom<INTranCost>.
					InnerJoin<INTran>.On<INTranCost.FK.Tran>.
					InnerJoin<AR.ARTran>.
						On<AR.ARTran.tranType.IsEqual<INTran.aRDocType>.
							And<AR.ARTran.refNbr.IsEqual<INTran.aRRefNbr>>.
							And<AR.ARTran.lineNbr.IsEqual<INTran.aRLineNbr>>>.
					Where<INTranCost.lotSerialNbr.IsEqual<@P.AsString>.
						And<AR.ARTran.tranType.IsEqual<@P.AsString.ASCII>>.
						And<AR.ARTran.refNbr.IsEqual<@P.AsString>>.
						And<AR.ARTran.lineNbr.IsEqual<@P.AsInt>>>.
					View.ReadOnly.Select(Base,
						line.LotSerialNbr,
						soline.InvoiceType,
						soline.InvoiceNbr,
						soline.InvoiceLineNbr).
					RowCast<INTranCost>().ToList();
				decimal? qtySum = origINTranCosts.Sum(c => c.Qty);
				if ((qtySum ?? 0m) != 0m)
				{
					return INUnitAttribute.ConvertToBase(
						Base.Transactions.Cache,
						line.InventoryID,
						line.UOM,
						origINTranCosts.Sum(c => c.TranCost).Value / qtySum.Value,
						INPrecision.UNITCOST);
				}
			}

			return line.UnitCost;
		}

		public virtual void UpdatePlansRefNoteID(SOOrderShipment orderShipment, Guid? refNoteID, IEnumerable<INItemPlan> reattachedPlans)
		{
			if (!reattachedPlans.Any())
			{
				return;
			}

			// supposed that at this point there may be only deleted INItemPlan records in our graph
			// they should be persisted before the following direct update
			Base.Caches<INItemPlan>().Persist(PXDBOperation.Delete);
			Base.Caches<INItemPlan>().Persisted(false);

			// update INItemPlan.RefNoteID with the new IN Issue identifier
			PXUpdateJoin<
				Set<INItemPlan.refNoteID, Required<INItemPlan.refNoteID>,
				Set<INItemPlan.refEntityType, Common.Constants.DACName<INRegister>,
				Set<INItemPlan.kitInventoryID, Null>>>,
				INItemPlan,
				InnerJoin<SOShipLineSplit, On<SOShipLineSplit.planID, Equal<INItemPlan.planID>>>,
				Where<SOShipLineSplit.origOrderType, Equal<Required<SOShipLineSplit.origOrderType>>,
					And<SOShipLineSplit.origOrderNbr, Equal<Required<SOShipLineSplit.origOrderNbr>>,
					And<SOShipLineSplit.shipmentNbr, Equal<Required<SOShipLineSplit.shipmentNbr>>>>>>.
				Update(Base,
					refNoteID,
					orderShipment.OrderType,
					orderShipment.OrderNbr,
					orderShipment.ShipmentNbr);

			var stamp = PXDatabase.SelectTimeStamp();
			foreach (var plan in reattachedPlans)
			{
				PXTimeStampScope.PutPersisted(Base.Caches<INItemPlan>(), plan, stamp);
			}
		}

		private bool LoadDemandOrder(SOOrderEntry orderEntry, INItemPlan demandPlan)
		{
			SOLineSplit demandSplit = SelectFrom<SOLineSplit>.Where<SOLineSplit.planID.IsEqual<@P.AsLong>>.View.Select(orderEntry, demandPlan.PlanID);
			if (demandSplit == null)
			{
				return false;
			}
			orderEntry.Document.Current = orderEntry.Document.Search<SOOrder.orderNbr>(demandSplit.OrderNbr, demandSplit.OrderType);
			orderEntry.Transactions.Current = orderEntry.Transactions.Search<SOLine.orderType, SOLine.orderNbr, SOLine.lineNbr>(
				demandSplit.OrderType, demandSplit.OrderNbr, demandSplit.LineNbr);
			orderEntry.splits.Current = demandSplit;
			return true;
		}

		protected virtual SOLineSplit InsertNewSOLineSplit(SOOrderEntry orderEntry, decimal? baseQty, long? supplyPlanID)
		{
			using (orderEntry.LineSplittingExt.SuppressedModeScope(true))
			{
				SOLineSplit oldSplit = orderEntry.splits.Current;
				decimal? reducedBaseQty = oldSplit.BaseQty - baseQty;
				if (reducedBaseQty <= 0m)
				{
					return null;
				}
				oldSplit = PXCache<SOLineSplit>.CreateCopy(oldSplit);
				oldSplit.BaseQty = reducedBaseQty;
				oldSplit.Qty = INUnitAttribute.ConvertFromBase(orderEntry.splits.Cache, oldSplit.InventoryID, oldSplit.UOM, (decimal)oldSplit.BaseQty, INPrecision.QUANTITY);
				oldSplit = orderEntry.splits.Update(oldSplit);
				var selectPlanCmd = new SelectFrom<INItemPlan>.Where<INItemPlan.planID.IsEqual<@P.AsLong>>.View(orderEntry);
				INItemPlan oldPlan = selectPlanCmd.Select(oldSplit.PlanID);
				oldPlan = PXCache<INItemPlan>.CreateCopy(oldPlan);
				oldPlan.SiteID = oldSplit.ToSiteID;

				if (oldPlan.CostCenterID != CostCenter.FreeStock)
				{
					var line = SOLineSplit.FK.OrderLine.FindParent(Base, oldSplit);
					if (line == null)
					{
						throw new Common.Exceptions.RowNotFoundException(Base1.dummy_soline.Cache, oldSplit.OrderType, oldSplit.OrderNbr, oldSplit.LineNbr);
					}

					oldPlan.CostCenterID = line.CostCenterID;
				}

				oldPlan = orderEntry.Caches<INItemPlan>().Update(oldPlan);

				SOLineSplit newSplit = PXCache<SOLineSplit>.CreateCopy(oldSplit);
				newSplit.PlanID = null;
				newSplit.SplitLineNbr = null;
				newSplit.ShipmentNbr = null;
				if (supplyPlanID == null)
				{
					newSplit.IsAllocated = false;
					newSplit.SiteID = null;
					newSplit.CostCenterID = null;
					newSplit.ClearPOFlags();
					newSplit.ClearSOReferences();
					newSplit.POType = null;
					newSplit.PONbr = null;
					newSplit.POLineNbr = null;
					newSplit.VendorID = null;
					newSplit.RefNoteID = null;
				}
				newSplit.BaseReceivedQty = 0m;
				newSplit.ReceivedQty = 0m;
				newSplit.BaseShippedQty = 0m;
				newSplit.ShippedQty = 0m;
				newSplit.BaseQty = 0m;
				newSplit.Qty = 0m;
				newSplit = orderEntry.splits.Insert(newSplit);
				if (supplyPlanID == null)
				{
					int? saveSiteID = newSplit.SiteID;
					newSplit = PXCache<SOLineSplit>.CreateCopy(newSplit);
					newSplit.IsAllocated = true;
					newSplit.SiteID = oldSplit.SiteID;
					newSplit = orderEntry.splits.Update(newSplit);
					var accumStatus = new SiteStatusByCostCenter()
					{
						InventoryID = newSplit.InventoryID,
						SubItemID = newSplit.SubItemID,
						SiteID = newSplit.SiteID,
						CostCenterID = newSplit.CostCenterID,
					};
					var status = INSiteStatusByCostCenter.PK.Find(orderEntry, accumStatus);
					accumStatus = orderEntry.Caches<SiteStatusByCostCenter>().Locate(accumStatus);
					decimal qtyHardAvail = status?.QtyHardAvail ?? 0m + accumStatus?.QtyHardAvail ?? 0m;
					if (qtyHardAvail < baseQty)
					{
						// revert hard allocation if not enough stock
						newSplit = PXCache<SOLineSplit>.CreateCopy(newSplit);
						newSplit.IsAllocated = false;
						newSplit.SiteID = saveSiteID;
						newSplit = PXCache<SOLineSplit>.CreateCopy(orderEntry.splits.Update(newSplit));
						newSplit.POCreate = false;
						newSplit = orderEntry.splits.Update(newSplit);
					}
				}
				newSplit = PXCache<SOLineSplit>.CreateCopy(newSplit);
				newSplit.BaseQty = baseQty;
				newSplit.Qty = INUnitAttribute.ConvertFromBase(orderEntry.splits.Cache, newSplit.InventoryID, newSplit.UOM, (decimal)newSplit.BaseQty, INPrecision.QUANTITY);
				newSplit = orderEntry.splits.Update(newSplit);
				if (supplyPlanID != null)
				{
					INItemPlan newPlan = selectPlanCmd.Select(newSplit.PlanID);
					newPlan = PXCache<INItemPlan>.CreateCopy(newPlan);
					newPlan.SupplyPlanID = supplyPlanID;
					newPlan.PlanType = INPlanConstants.Plan93;
					newPlan.SiteID = newSplit.ToSiteID;
					newPlan.CostCenterID = oldPlan.CostCenterID;
					newPlan.FixedSource = null;
					newPlan = orderEntry.Caches<INItemPlan>().Update(newPlan);
				}
				orderEntry.splits.Current = oldSplit;
				return newSplit;
			}
		}
	}
}

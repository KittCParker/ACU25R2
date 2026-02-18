using System;
using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POOrderEntryExt;
using PX.Objects.SO.POCreateExt;

namespace PX.Objects.SO.GraphExtensions.POOrderEntryExt
{
	using SOLine5 = POOrderEntry.SOLine5;
	using SOLineSplit3 = POOrderEntry.SOLineSplit3;
	using POCreateFilter = POCreate.POCreateFilter;

	/// <summary>
	/// An extension of the <see cref="CreatePOOrdersFromDemandsExtension"/> graph extension. It adds functionality to handle
	/// the creation of purchase orders from sales order demands with additional logic for drop-ship and blanket
	/// order scenarios.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CreatePOOrdersFromSODemandsExtension : PXGraphExtension<CreatePOOrdersFromDemandsExtension, POOrderEntry>
	{
		/// <exclude/>
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public sealed class SOxPODemandSourceInfo : PXCacheExtension<PODemandSourceInfo>
		{
			public SOOrder Order { get; set; }
			public SOLine Line { get; set; }
			public SOLineSplit3 Split { get; set; }

			#region IsSingleSOOrder
			[PXBool]
			public bool? IsSingleSOOrder { get; set; }
			public abstract class isSingleSOOrder : BqlBool.Field<isSingleSOOrder> { }
			#endregion

			public static SOxPODemandSourceInfo Of(PODemandSourceInfo target)
				=> target?.GetExtension<PODemandSourceInfo, SOxPODemandSourceInfo>();

			// Acuminator disable once PX1031 InstanceMethodInDac [It's a deconstructor - no logic, just structure]
			public void Deconstruct(out SOOrder order, out SOLine line, out SOLineSplit3 split) => (order, line, split) = (Order, Line, Split);
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.MakeDemandSourceInfo(POFixedDemand, POCreateFilter)"/>
		[PXOverride]
		public PODemandSourceInfo MakeDemandSourceInfo(POFixedDemand demand, POCreateFilter processingSettings,
			Func<POFixedDemand, POCreateFilter, PODemandSourceInfo> base_MakeDemandSourceInfo)
		{
			var info = base_MakeDemandSourceInfo(demand, processingSettings);

			SOOrder order =
				SelectFrom<SOOrder>.
				Where<SOOrder.noteID.IsEqual<@P.AsGuid>>.
				View.Select(Base, demand.RefNoteID);
			SOLineSplit3 split =
				SelectFrom<SOLineSplit3>.
				Where<SOLineSplit3.planID.IsEqual<@P.AsLong>>.
				View.Select(Base, demand.PlanID);

			if (order != null && split != null)
			{
				SOLine line = SOLine.PK.Find(Base, split.OrderType, split.OrderNbr, split.LineNbr);

				if (split.POSource.IsIn(INReplenishmentSource.DropShipToOrder, INReplenishmentSource.BlanketDropShipToOrder) == true && split.IsValidForDropShip != true)
					throw new PXException(Messages.DropShipSOLineCantHaveMultipleSplitsOrAllocation);

				var soInfo = SOxPODemandSourceInfo.Of(info);
				soInfo.Order = order;
				soInfo.Line = line;
				soInfo.Split = split;

				soInfo.IsSingleSOOrder = processingSettings.GetExtension<POCreate.POCreateFilter, SOxPOCreateFilter>().OrderNbr != null;

				if (demand.PlanType.IsIn(INPlanConstants.Plan6D, INPlanConstants.Plan6E))
					info.POOrderType = POOrderType.DropShip;

				info.AlternateID = line.AlternateID;
				info.ProjectID = split.ProjectID;
				info.TaskID = split.TaskID;
				info.CostCodeID = split.CostCodeID;
			}

			return info;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.MakePOOrderLookup(POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public List<FieldLookup> MakePOOrderLookup(POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POFixedDemand, PODemandSourceInfo, List<FieldLookup>> base_MakePOOrderLookup)
		{
			var lookup = base_MakePOOrderLookup(demand, demandSource);

			var (soOrder, soLine, soSplit) = SOxPODemandSourceInfo.Of(demandSource);
			if (soSplit != null)
			{
				// Sales Orders to Blanket should not be grouped together
				// Drop Ships to Blankets are not grouped either

				bool linkToBlanket = demand.PlanType.IsIn(INPlanConstants.Plan6B, INPlanConstants.Plan6E); // extract to blanket extension?
				lookup.Add(new FieldLookup<POOrder.bLOrderNbr>(linkToBlanket ? soSplit.PONbr : null));

				if (demandSource.POOrderType == POOrderType.DropShip)
				{
					lookup.Add(new FieldLookup<POOrder.sOOrderType>(soSplit.OrderType));
					lookup.Add(new FieldLookup<POOrder.sOOrderNbr>(soSplit.OrderNbr));
					lookup.RemoveAll(fl => fl.Field == typeof(POOrder.siteID));
				}
				else if (demandSource.POOrderType != POOrderType.RegularOrder)
				{
					// never happens?
					lookup.Add(new FieldLookup<POOrder.shipToBAccountID>(soOrder.CustomerID));
					lookup.Add(new FieldLookup<POOrder.shipToLocationID>(soOrder.CustomerLocationID));
				}

				if (soLine.IsSpecialOrder == true)
					lookup.Add(new FieldLookup<POOrder.curyID>(demand.CuryID));
			}

			return lookup;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FillNewPOOrderFromDemand(POOrder, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POOrder FillNewPOOrderFromDemand(POOrder poOrder, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POOrder, POFixedDemand, PODemandSourceInfo, POOrder> base_FillNewPOOrderFromDemand)
		{
			poOrder = base_FillNewPOOrderFromDemand(poOrder, demand, demandSource);

			var (soOrder, soLine, soSplit) = SOxPODemandSourceInfo.Of(demandSource);

			bool linkToBlanket = demand.PlanType.IsIn(INPlanConstants.Plan6B, INPlanConstants.Plan6E); // extract to blanket extension?
			poOrder.BLType = linkToBlanket ? POOrderType.Blanket : null;
			poOrder.BLOrderNbr = linkToBlanket ? soSplit.PONbr : null;
			if (!string.IsNullOrEmpty(poOrder.BLOrderNbr) && POOrder.FK.BlanketOrder.FindParent(Base, poOrder, PKFindOptions.IncludeDirty) is POOrder blanket)
				poOrder.VendorRefNbr = blanket.VendorRefNbr;

			if (poOrder.OrderType == POOrderType.DropShip)
			{
				poOrder.SOOrderType = soOrder.OrderType;
				poOrder.SOOrderNbr = soOrder.OrderNbr;

				SOAddress soAddress =
					SelectFrom<SOAddress>.
					Where<SOAddress.addressID.IsEqual<@P.AsInt>>.
					View.Select(Base, soOrder.ShipAddressID);
				if (soAddress.IsDefaultAddress == false)
				{
					SharedRecordAttribute.CopyRecord<POOrder.shipAddressID>(Base.Document.Cache, poOrder, soAddress, true);
				}

				SOContact soContact =
					SelectFrom<SOContact>.
					Where<SOContact.contactID.IsEqual<@P.AsInt>>.
					View.Select(Base, soOrder.ShipContactID);
				if (soContact.IsDefaultContact == false)
				{
					SharedRecordAttribute.CopyRecord<POOrder.shipContactID>(Base.Document.Cache, poOrder, soContact, true);
				}

				if (poOrder.ExpectedDate < soOrder.RequestDate)
					poOrder.ExpectedDate = soOrder.RequestDate;

				poOrder.ShipDestType = POShippingDestination.Customer;
				poOrder.ShipToBAccountID = soOrder.CustomerID;
				poOrder.ShipToLocationID = soOrder.CustomerLocationID;
			}
			else if (Base.POSetup.Current.ShipDestType == POShipDestType.Site)
			{
				poOrder.ShipDestType = POShippingDestination.Site;
				poOrder.SiteID = demand.POSiteID;
			}

			if (SOxPODemandSourceInfo.Of(demandSource).IsSingleSOOrder == true)
			{
				poOrder.SOOrderType = soOrder.OrderType;
				poOrder.SOOrderNbr = soOrder.OrderNbr;
			}

			poOrder = Base.Document.Update(poOrder);

			if (soLine?.IsSpecialOrder == true && poOrder.CuryID != demand.CuryID)
			{
				poOrder.CuryID = demand.CuryID;
				poOrder = Base.Document.Update(poOrder);
			}

			return poOrder;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FindPOLine(POFixedDemand, PODemandSourceInfo, DocumentList{POLine})"/>
		[PXOverride]
		public POLine FindPOLine(POFixedDemand demand, PODemandSourceInfo demandSource, DocumentList<POLine> createdLines,
			Func<POFixedDemand, PODemandSourceInfo, DocumentList<POLine>, POLine> base_FindPOLine)
		{
			if (Base.Document.Current.OrderType != POOrderType.RegularOrder)
				return null; // does it actually mean == DropShip?

			if (demand.PlanType == INPlanConstants.Plan6B) // extract to blanket extension?
				return null; // produce an always failing lookup instead?

			return base_FindPOLine(demand, demandSource, createdLines);
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.MakePOLineLookup(POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public List<FieldLookup> MakePOLineLookup(POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POFixedDemand, PODemandSourceInfo, List<FieldLookup>> base_MakePOLineLookup)
		{
			var lookup = base_MakePOLineLookup(demand, demandSource);

			var soSplit = SOxPODemandSourceInfo.Of(demandSource).Split;

			if (soSplit != null)
			{
				lookup.Add(new FieldLookup<POLine.requestedDate>(soSplit?.ShipDate));

				if (Base.POSetup.Current.CopyLineDescrSO == true)
					lookup.Add(new FieldLookup<POLine.tranDesc>(soSplit.TranDesc));

				if (Base.POSetup.Current.CopyLineNoteSO == true)
					lookup.Add(new FieldLookupNoteText(PXNoteAttribute.GetNote(Base.Caches<SOLineSplit3>(), soSplit)));
			}

			return lookup;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FillNewPOLineFromDemand(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POLine FillNewPOLineFromDemand(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_FillNewPOLineFromDemand)
		{
			poLine = base_FillNewPOLineFromDemand(poLine, demand, demandSource);

			if (SOxPODemandSourceInfo.Of(demandSource).Split is { } soSplit)
			{
				poLine.IsStockItem = soSplit.IsStockItem;
				poLine.IsSpecialOrder = soSplit.IsSpecialOrder;

				if (soSplit.IsSpecialOrder == true)
				{
					poLine.CuryUnitCost = soSplit.CuryUnitCost;
					poLine.SOOrderType = soSplit.OrderType;
					poLine.SOOrderNbr = soSplit.OrderNbr;
					poLine.SOLineNbr = soSplit.LineNbr;
				}

				if (Base.Document.Current.OrderType == POOrderType.DropShip)
				{
					poLine.LineType = soSplit.LineType != SOLineType.Inventory
						? POLineType.NonStockForDropShip
						: POLineType.GoodsForDropShip;
					poLine.RequestedDate = soSplit.RequestDate;
					poLine.ExpenseSubID = null;

					if (soSplit.LineType == SOLineType.NonInventory)
					{
						var item = InventoryItem.PK.Find(Base, demand.InventoryID);
						var postclass = INPostClass.PK.Find(Base, item?.PostClassID);
						if (postclass != null && postclass.COGSSubFromSales == true)
							poLine.ExpenseSubID = soSplit.SalesSubID;
					}
				}
				else if (Base.Document.Current.OrderType == POOrderType.RegularOrder)
				{
					poLine.LineType = soSplit.LineType != SOLineType.Inventory
						? POLineType.NonStockForSalesOrder
						: POLineType.GoodsForSalesOrder;

					// see POCreate.CreatePOOrdersExtension.ReplenishmentExtension, otherwise seems to get defaulted from POOrder.orderDate
					// maybe it's better to enforce using POOrder.orderDate in case of replenisment directly? Like with a simple assign.
					// or even better let's list exact SO-related plans here?
					if (demand.PlanType != INPlanConstants.Plan90)
						poLine.RequestedDate = soSplit.ShipDate;
				}
			}
			//else
			//{
			//	poLine.LineType = POLineType.GoodsForSalesOrder; // looks dangerous, cuz it can override a value from other scenarios. let's avoid it?
			//}

			return poLine;
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.CopyNoteAndFilesToNewPOLine(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public void CopyNoteAndFilesToNewPOLine(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Action<POLine, POFixedDemand, PODemandSourceInfo> base_CopyNoteAndFilesToNewPOLine)
		{
			base_CopyNoteAndFilesToNewPOLine(poLine, demand, demandSource);

			if (SOxPODemandSourceInfo.Of(demandSource).Split is { } soSplit)
			{
				if (Base.POSetup.Current.CopyLineDescrSO == true)
					poLine.TranDesc = soSplit.TranDesc;

				if (Base.POSetup.Current.CopyLineNoteSO == true)
				{
					PXNoteAttribute.SetNote(Base.Transactions.Cache, poLine,
						PXNoteAttribute.GetNote(Base.Caches<SOLineSplit3>(), soSplit));
				}
			}
		}

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.LinkPOLineToSource(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POLine LinkPOLineToSource(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_LinkPOLineToSource)
		{
			poLine = base_LinkPOLineToSource(poLine, demand, demandSource);

			if (demand.PlanType.IsIn(INPlanConstants.Plan6B, INPlanConstants.Plan6E)) // extract to blanket extension?
				poLine = LinkPOLineToBlanket(poLine, demand, demandSource);

			poLine = LinkPOLineToDropShip(poLine, demand, demandSource);

			poLine = LinkPOLineToSOLineSplit(poLine, demand, demandSource);

			return poLine;
		}

		protected virtual POLine LinkPOLineToSOLineSplit(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			if (SOxPODemandSourceInfo.Of(demandSource).Split is { } soSplit)
			{
				soSplit.POType = poLine.OrderType;
				soSplit.PONbr = poLine.OrderNbr;
				soSplit.POLineNbr = poLine.LineNbr;
				soSplit.RefNoteID = Base.Document.Current.NoteID;

				string targetPOSource =
					soSplit.POSource == INReplenishmentSource.BlanketDropShipToOrder ? INReplenishmentSource.DropShipToOrder :
					soSplit.POSource == INReplenishmentSource.BlanketPurchaseToOrder ? INReplenishmentSource.PurchaseToOrder :
					null;

				if (targetPOSource != null)
				{
					soSplit.POSource = targetPOSource;

					SOLine5 soLine = Base.FixedDemandOrigSOLine.Select(soSplit.OrderType, soSplit.OrderNbr, soSplit.LineNbr);
					if (soLine != null)
					{
						soLine.POSource = targetPOSource;
						Base.FixedDemandOrigSOLine.Cache.MarkUpdated(soLine, assertError: true);
					}
				}

				Base.EnsureCachePersistence<SOLineSplit3>(); // Base.FixedDemand view is already persistent
				Base.UpdateSOLine(soSplit, Base.Document.Current.VendorID, true);
				Base.FixedDemand.Cache.MarkUpdated(soSplit, assertError: true);
			}

			return poLine;
		}

		protected virtual POLine LinkPOLineToBlanket(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			string replanType = demand.PlanType == INPlanConstants.Plan6B
				? INPlanConstants.Plan66
				: INPlanConstants.Plan6D;

			demand.FixedSource = INReplenishmentSource.Purchased;

			var soSplit = SOxPODemandSourceInfo.Of(demandSource).Split;
			poLine.POType = soSplit.POType;
			poLine.PONbr = soSplit.PONbr;
			poLine.POLineNbr = soSplit.POLineNbr;

			if (POLine.FK.BlanketLine.FindParent(Base, poLine, PKFindOptions.IncludeDirty) is POLine blanketPOLine)
			{
				//POOrderEntry() is persisted on each loop, BaseOpenQty will include everything in List<POLine> ordered
				if (demand.PlanQty > blanketPOLine.BaseOpenQty)
				{
					poLine.OrderQty -= demand.OrderQty;

					if (string.Equals(poLine.UOM, blanketPOLine.UOM))
					{
						poLine.OrderQty += blanketPOLine.OpenQty;
					}
					else
					{
						PXDBQuantityAttribute.CalcBaseQty<POLine.orderQty>(Base.Transactions.Cache, poLine);
						poLine.BaseOrderQty += blanketPOLine.BaseOpenQty;
						PXDBQuantityAttribute.CalcTranQty<POLine.orderQty>(Base.Transactions.Cache, poLine);
					}

					demandSource.Status =
					(
						PXErrorLevel.RowWarning,
						demandSource.Status.Text + PXMessages.LocalizeFormatNoPrefixNLA(PO.Messages.QuantityReducedToBlanketOpen, poLine.PONbr)
					);
				}

				poLine.CuryUnitCost = blanketPOLine.CuryUnitCost;
				poLine.UnitCost = blanketPOLine.UnitCost;
			}

			poLine = Base.Transactions.Update(poLine);

			var demandCache = Base.Caches<INItemPlan>();
			demandCache.RaiseRowDeleted(demand);
			demand.PlanType = replanType;
			demandCache.RaiseRowInserted(demand);

			return poLine;
		}

		protected virtual POLine LinkPOLineToDropShip(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			if (Base.GetExtension<DropShipLinksExt>() is { } dsLinkExt)
				return dsLinkExt.InsertDropShipLink(poLine, SOxPODemandSourceInfo.Of(demandSource).Split);
			else
				return poLine;
		}

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class SpecialOrderCurrencyError : SpecialOrderCurrencyError<POOrderEntry>
		{
			// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
			public class ShowOnMakeDemandSourceInfo : PXGraphExtension<SpecialOrderCurrencyError, CreatePOOrdersFromDemandsExtension, POOrderEntry>
			{
				/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.MakeDemandSourceInfo(POFixedDemand, POCreateFilter)"/>
				[PXOverride]
				public PODemandSourceInfo MakeDemandSourceInfo(POFixedDemand demand, POCreateFilter processingSettings,
					Func<POFixedDemand, POCreateFilter, PODemandSourceInfo> base_MakeDemandSourceInfo)
				{
					var message = Base2.GetSpecialOrderCurrencyError(demand.CuryID, demand.VendorID, processingSettings.BranchID, true);
					if (!string.IsNullOrEmpty(message))
						throw new PXException(message);

					return base_MakeDemandSourceInfo(demand, processingSettings);
				}
			}
		}
	}
}

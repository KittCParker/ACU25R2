using System;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	using POCreateFilter = POCreate.POCreateFilter;

	/// <summary>
	/// An extension of the <see cref="POOrderEntry"/> graph, which handles creation
	/// of purchase orders from a list of purchase order demands.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CreatePOOrdersFromDemandsExtension : PXGraphExtension<POOrderEntry>
	{
		public virtual PXRedirectRequiredException CreatePOOrders(List<POFixedDemand> demands, POCreateFilter processingSettings)
		{
			var originalIndexMap = demands
				.Select((demand, idx) => new { demand, idx })
				.ToDictionary(x => x.demand, x => x.idx);

			demands.Sort((a, b) => a.SorterString.CompareTo(b.SorterString));

			bool hasErrors = false;
			DocumentList<POOrder> createdOrders = new(Base);
			Dictionary<string, DocumentList<POLine>> orderedByPlanType = new();

			foreach (POFixedDemand demand in demands)
			{
				PXProcessing<POFixedDemand>.SetCurrentItem(originalIndexMap[demand]);

				if (demand.FixedSource != INReplenishmentSource.Purchased)
					continue;

				if (demand.VendorID == null || demand.VendorLocationID == null)
				{
					PXProcessing<POFixedDemand>.SetWarning(originalIndexMap[demand], Messages.MissingVendorOrLocation);
					continue;
				}

				try
				{
					var error = ProcessDemand(demand, processingSettings, createdOrders, orderedByPlanType);

					if (Base.Transactions.Cache.IsInsertedUpdatedDeleted)
					{
						Base.Save.Press();

						string successMsg = PXMessages.LocalizeFormatNoPrefixNLA(Messages.PurchaseOrderCreated, Base.Document.Current.OrderNbr);
						if (error.Level == PXErrorLevel.RowInfo)
							PXProcessing<POFixedDemand>.SetInfo(originalIndexMap[demand], successMsg + Environment.NewLine + error.Text);
						else
							PXProcessing<POFixedDemand>.SetWarning(originalIndexMap[demand], successMsg + Environment.NewLine + error.Text);

						if (createdOrders.Find(Base.Document.Current) == null)
							createdOrders.Add(Base.Document.Current);
					}
				}
				catch (Exception e)
				{
					Base.Clear();
					PXProcessing<POFixedDemand>.SetError(originalIndexMap[demand], e);
					PXTrace.WriteError(e);
					hasErrors = true;
				}
			}

			if (!hasErrors && createdOrders.Count == 1)
			{
				using (new PXTimeStampScope(null))
				{
					Base.Clear();
					Base.Document.Current = Base.Document.Search<POOrder.orderNbr>(createdOrders[0].OrderNbr, createdOrders[0].OrderType);
					return new PXRedirectRequiredException(Base, Messages.POOrder);
				}
			}

			return null;
		}

		protected virtual (PXErrorLevel Level, string Text) ProcessDemand(
			POFixedDemand demand, POCreateFilter processingSettings,
			DocumentList<POOrder> createdOrders, Dictionary<string, DocumentList<POLine>> orderedByPlanType)
		{
			PODemandSourceInfo demandSource = MakeDemandSourceInfo(demand, processingSettings);

			POOrder order = ApplyDemandToPOOrder(demand, demandSource, createdOrders);

			DocumentList<POLine> createdLines = orderedByPlanType.Ensure(demand.PlanType, () => new(Base));

			POLine line = ApplyDemandToPOLine(demand, demandSource, createdLines);

			return demandSource.Status;
		}

		protected virtual PODemandSourceInfo MakeDemandSourceInfo(POFixedDemand demand, POCreateFilter processingSettings)
		{
			var info = Base.Caches<PODemandSourceInfo>().Rows.CreateInstance();

			info.BranchID = processingSettings.BranchID;
			info.PurchDate = processingSettings.PurchDate;
			info.POOrderType = POOrderType.RegularOrder;

			return info;
		}


		protected virtual POOrder ApplyDemandToPOOrder(POFixedDemand demand, PODemandSourceInfo demandSource, DocumentList<POOrder> createdOrders)
		{
			if (FindPOOrder(demand, demandSource, createdOrders) is POOrder order)
			{
				if (Base.Document.Cache.ObjectsEqual(Base.Document.Current, order) == false)
					order = Base.Document.Current = Base.Document.Search<POOrder.orderNbr>(order.OrderNbr, order.OrderType);
			}
			else
			{
				Base.Clear();
				order = new POOrder { OrderType = demandSource.POOrderType };
				order = FillNewPOOrderFromDemand(order, demand, demandSource);
			}

			// we do not want vendor inventory get updated in this case
			order.UpdateVendorCost = false;

			return order;
		}

		protected virtual POOrder FindPOOrder(POFixedDemand demand, PODemandSourceInfo demandSource, DocumentList<POOrder> createdOrders)
		{
			List<FieldLookup> lookup = MakePOOrderLookup(demand, demandSource);

			// When previous order was shipped to Company then we would never find it if we search by POSiteID
			if (demandSource.POOrderType == POOrderType.RegularOrder && createdOrders.Any(o => o.ShipDestType == POShippingDestination.CompanyLocation && o.SiteID == null))
				lookup.RemoveAll(fl => fl.Field == typeof(POOrder.siteID)); // seems to be an RQ scenario

			return createdOrders.Find(lookup.ToArray());
		}

		protected virtual List<FieldLookup> MakePOOrderLookup(POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			return new List<FieldLookup>()
			{
				new FieldLookup<POOrder.orderType>(demandSource.POOrderType),
				new FieldLookup<POOrder.vendorID>(demand.VendorID),
				new FieldLookup<POOrder.vendorLocationID>(demand.VendorLocationID),
				new FieldLookup<POOrder.siteID>(demand.POSiteID),
			};
		}

		protected virtual POOrder FillNewPOOrderFromDemand(POOrder poOrder, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			poOrder = PXCache<POOrder>.CreateCopy(Base.Document.Insert(poOrder));
			poOrder.VendorID = demand.VendorID;
			poOrder.VendorLocationID = demand.VendorLocationID;
			poOrder.SiteID = demand.POSiteID;
			poOrder.OrderDate = demandSource.PurchDate;

			bool setBranch = PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>() && demandSource.BranchID != null;
			if (setBranch)
				poOrder.BranchID = demandSource.BranchID;

			if (PXAccess.FeatureInstalled<FeaturesSet.multicurrency>())
				poOrder.OverrideCurrency = true; // Redefault the base currency and use currency from vendor.

			if (demand.DemandProjectID != null)
				poOrder.ProjectID = demand.DemandProjectID;

			poOrder = Base.Document.Update(poOrder);

			// The branch may be replaced by default branch of the vendor
			// and we want to preserve the branch that user has selected.
			if (setBranch && poOrder.BranchID != demandSource.BranchID)
			{
				poOrder.BranchID = demandSource.BranchID;
				poOrder = Base.Document.Update(poOrder);
			}

			return poOrder;
		}


		protected virtual POLine ApplyDemandToPOLine(POFixedDemand demand, PODemandSourceInfo demandSource, DocumentList<POLine> createdLines)
		{
			if (FindPOLine(demand, demandSource, createdLines) is POLine poLine)
			{
				poLine = (POLine)
					SelectFrom<POLine>.
					Where<
						POLine.orderType.IsEqual<POOrder.orderType.FromCurrent>.
						And<POLine.orderNbr.IsEqual<POOrder.orderNbr.FromCurrent>>.
						And<POLine.lineNbr.IsEqual<@P.AsInt>>>.
					View.Select(Base, poLine.LineNbr);
				poLine = PXCache<POLine>.CreateCopy(poLine);
				poLine.OrderQty += demand.OrderQty;
				poLine = Base.Transactions.Update(poLine);
			}
			else
			{
				poLine = FillNewPOLineFromDemand(new POLine(), demand, demandSource);
				poLine = Base.Transactions.Insert(poLine);
				CopyNoteAndFilesToNewPOLine(poLine, demand, demandSource);

				poLine = PXCache<POLine>.CreateCopy(poLine);
				createdLines.Add(poLine);
			}

			var demandCache = Base.Caches<INItemPlan>();
			demandCache.MarkUpdated(demand, assertError: true);
			demand.SupplyPlanID = poLine.PlanID;

			poLine = LinkPOLineToSource(poLine, demand, demandSource);

			return poLine;
		}

		protected virtual POLine FindPOLine(POFixedDemand demand, PODemandSourceInfo demandSource, DocumentList<POLine> createdLines)
		{
			List<FieldLookup> lookup = MakePOLineLookup(demand, demandSource);
			return createdLines.Find(lookup.ToArray());
		}

		protected virtual List<FieldLookup> MakePOLineLookup(POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			return new List<FieldLookup>()
			{
				new FieldLookup<POLine.vendorID>(demand.VendorID),
				new FieldLookup<POLine.vendorLocationID>(demand.VendorLocationID),
				new FieldLookup<POLine.siteID>(demand.POSiteID),

				new FieldLookup<POLine.inventoryID>(demand.InventoryID),
				new FieldLookup<POLine.subItemID>(demand.SubItemID),

				new FieldLookup<POLine.projectID>(demandSource.ProjectID),
				new FieldLookup<POLine.taskID>(demandSource.TaskID),
				new FieldLookup<POLine.costCodeID>(demandSource.CostCodeID),

				new FieldLookup<POLine.costCenterID>(demand.CostCenterID), // we search by this field, but we do not set it directly. See CostCenterDispatcher of POOrderEntry
			};
		}

		protected virtual POLine FillNewPOLineFromDemand(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			poLine.VendorLocationID = demand.VendorLocationID;
			poLine.SiteID = demand.POSiteID;

			poLine.InventoryID = demand.InventoryID;
			poLine.SubItemID = demand.SubItemID;

			if (demandSource.ProjectID != null)
				poLine.ProjectID = demandSource.ProjectID;

			if (demandSource.TaskID != null)
				poLine.TaskID = demandSource.TaskID;

			if (demandSource.CostCodeID != null)
				poLine.CostCodeID = demandSource.CostCodeID;

			poLine.OrderQty = demand.OrderQty;
			poLine.UOM = demand.DemandUOM;

			if (demand.InventoryID != null && demandSource.AlternateID != null)
			{
				PXSelectBase<INItemXRef> xref = new
					SelectFrom<INItemXRef>.
					Where<
						INItemXRef.inventoryID.IsEqual<@P.AsInt>.
						And<INItemXRef.alternateID.IsEqual<@P.AsString>>>.
					View(Base);

				INItemXRef soXRef = xref.Select(demand.InventoryID, demandSource.AlternateID);

				if (soXRef != null && soXRef.AlternateType == INAlternateType.Global)
				{
					if (poLine.AlternateID != null)
					{
						INItemXRef poXRef = xref.Select(poLine.InventoryID, poLine.AlternateID);

						if (poXRef != null && poXRef.AlternateType == INAlternateType.Global)
						{
							poLine.AlternateID = demandSource.AlternateID;
						}
					}
					else
					{
						Base.Caches<POLine>().RaiseFieldDefaulting(l => l.AlternateID, poLine, out string defAlternateID);
						INItemXRef defXRef = defAlternateID == null ? null : xref.Select(demand.InventoryID, defAlternateID);

						poLine.AlternateID = defXRef?.AlternateType == INAlternateType.VPN
							? defXRef.AlternateID
							: demandSource.AlternateID;
					}
				}
			}

			return poLine;
		}

		protected virtual void CopyNoteAndFilesToNewPOLine(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource) { }

		protected virtual POLine LinkPOLineToSource(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource)
		{
			return poLine;
		}
	}

	/// <exclude/>
	[PXVirtual, PXHidden]
	public class PODemandSourceInfo : PXBqlTable, IBqlTable
	{
		public (PXErrorLevel Level, string Text) Status { get; set; } = (Level: PXErrorLevel.RowInfo, Text: string.Empty);

		#region BranchID
		[PXInt]
		public virtual int? BranchID { get; set; }
		public abstract class branchID : BqlInt.Field<branchID> { }
		#endregion
		#region PurchDate
		[PXDate]
		public virtual DateTime? PurchDate { get; set; }
		public abstract class purchDate : BqlDateTime.Field<purchDate> { }
		#endregion

		#region POOrderType
		[PXString]
		public virtual string POOrderType { get; set; }
		public abstract class pOOrderType : BqlString.Field<pOOrderType> { }
		#endregion
		#region AlternateID
		[PXString]
		public virtual string AlternateID { get; set; }
		public abstract class alternateID : BqlString.Field<alternateID> { }
		#endregion

		#region ProjectID
		[PXInt]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> { }
		#endregion
		#region TaskID
		[PXInt]
		public virtual int? TaskID { get; set; }
		public abstract class taskID : BqlInt.Field<taskID> { }
		#endregion
		#region CostCodeID
		[PXInt]
		public virtual int? CostCodeID { get; set; }
		public abstract class costCodeID : BqlInt.Field<costCodeID> { }
		#endregion
	}
}

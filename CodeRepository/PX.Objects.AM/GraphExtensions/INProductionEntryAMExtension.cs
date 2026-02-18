#nullable enable
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.DAC;
using PX.Objects.IN.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Graph extension for <see cref="INProductionEntry"/>.
	/// </summary>
	public class INProductionEntryAMExtension : PXGraphExtension<INProductionEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		/// <summary>
		/// If the document is being reused (previously created and we are reusing the document number)
		/// </summary>
		public bool IsDocumentRebuild;

		[PXCopyPasteHiddenView]
		public PXSelect<AMTranCost, Where<AMTranCost.origDocType, Equal<Current<INRegisterExt.aMDocType>>, And<AMTranCost.origBatNbr, Equal<Current<INRegisterExt.aMBatNbr>>>>> TranCosts = null!;


		public override void Initialize()
		{
			base.Initialize();

			TranCosts.AllowInsert =
				TranCosts.AllowUpdate =
					TranCosts.AllowInsert = false;
		}


		protected virtual INTran SyncAMLineRefernces(AMMTran tran, INTran inTran)
		{
			var ext = PXCache<INTran>.GetExtension<INTranExt>(inTran);
			if (ext != null)
			{
				ext.AMDocType = tran.DocType;
				ext.AMBatNbr = tran.BatNbr;
				ext.AMLineNbr = tran.LineNbr;
				ext.AMOrderType = tran.OrderType;
				ext.AMProdOrdID = tran.ProdOrdID;
			}
			return Base.transactions.Update(inTran);
		}

		[Obsolete]
		public virtual AMMTran CreateTranLine(AMBatch doc, AMMTran ammTran, List<AMMTranSplit> splits)
		{
			return CreateTranLine(doc, ammTran, splits, InventoryItem.PK.Find(Base, ammTran?.InventoryID));
		}

		// Replaces InventoryTranBuilder methods CreateTranLine, CreateStockItemTranLine
		public virtual AMMTran CreateTranLine(AMBatch doc, AMMTran ammTran, List<AMMTranSplit> splits, InventoryItem inventoryItem)
		{
			if (ammTran?.DocType == null) throw new PXArgumentException(nameof(ammTran));

			if (ammTran.Qty.GetValueOrDefault() == 0)
			{
				return ammTran;
			}

			if (ammTran.TranType == INTranType.Adjustment)
			{
				return CreateStockItemINAdjustmentLines(doc, ammTran, splits, ammTran.UnitCost.GetValueOrDefault());
			}

			return CreateINLine(doc, ammTran, splits, inventoryItem, null, null);
		}

		[Obsolete]
		protected virtual AMMTran CreateStockItemINLine(AMBatch doc, AMMTran ammTran, List<AMMTranSplit> splits, decimal? qty, decimal? unitCost)
		{
			return CreateINLine(doc, ammTran, splits, InventoryItem.PK.Find(Base, ammTran?.InventoryID), qty, unitCost);
		}

		protected virtual AMMTran CreateINLine(AMBatch doc, AMMTran ammTran, List<AMMTranSplit> splits, InventoryItem inventoryItem, decimal? qty, decimal? unitCost)
		{
			if (ammTran == null) throw new PXArgumentException(nameof(ammTran));

			var tranType = ammTran.TranType == AMTranType.Disassembly ? (ammTran.InvtMult == -1 ? AMTranType.Issue : AMTranType.Return) : ammTran.TranType;
			if (inventoryItem != null && inventoryItem.StkItem == false && tranType == AMTranType.Return)
			{
				tranType = AMTranType.Receipt;
			}
			var inLine = FindExistingINTran(ammTran) ?? Base.transactions.Insert(new INTran { TranType = tranType });

			var tranQty = qty == null ? ammTran.Qty.GetValueOrDefault() : qty.GetValueOrDefault();
			var tranUnitCost = unitCost == null ? ammTran.UnitCost.GetValueOrDefault() : unitCost.GetValueOrDefault();

			inLine.ReasonCode = null;
			inLine.Qty = Math.Abs(tranQty);
			if (inLine.TranType.IsIn(INTranType.Issue, INTranType.Return))
			{
				inLine.COGSAcctID = ammTran.WIPAcctID;
				inLine.COGSSubID = ammTran.WIPSubID;

				if (tranQty < 0 && inLine.TranType == AMTranType.Return)
				{
					inLine.UnitCost = tranUnitCost.NotLessZero();
					inLine.TranCost = Math.Abs(ammTran.TranAmt.GetValueOrDefault());
					inLine.ExactCost = true;
				}

				if (ProjectHelper.IsProjectAcctWithProjectEnabled(Base, ammTran.WIPAcctID))
				{
					inLine.ProjectID = ammTran.ProjectID;
					inLine.TaskID = ammTran.TaskID;
					inLine.CostCodeID = ammTran.CostCodeID;
				}
			}
			else if (inLine.TranType == INTranType.Receipt)
			{
				inLine.UnitCost = tranUnitCost.NotLessZero();
				inLine.AcctID = ammTran.WIPAcctID;
				inLine.SubID = ammTran.WIPSubID;

				if (ProjectHelper.IsProjectFeatureEnabled())
				{
					inLine.ProjectID = ammTran.ProjectID;
					inLine.TaskID = ammTran.TaskID;
					inLine.CostCodeID = ammTran.CostCodeID;
				}
			}
			else
			{
				// We can do adjustments here (mainly need to be sure to split out the splits into single lines to support adjustment transaction lines?
				// OR CAN WE ALLOW COMBINED ADJUSTMENTS NOW WITH A NEW INPRODUCTIONENTRY graph?
				throw new PXException(Messages.UnknownTranType, ammTran.TranType);
			}

			if (inventoryItem != null && inventoryItem.StkItem == false)
			{
				inLine.InvtAcctID = inventoryItem.InvtAcctID;
				inLine.InvtSubID = inventoryItem.InvtSubID;
			}

			inLine.TranDate = ammTran.TranDate;
			inLine.InventoryID = ammTran.InventoryID;
			inLine.SubItemID = ammTran.SubItemID;
			inLine.SiteID = ammTran.SiteID;
			inLine.LocationID = ammTran.LocationID;
			inLine.UOM = ammTran.UOM;
			inLine.IsStockItem = ammTran.IsStockItem;
			inLine.CostCenterID = ammTran.CostCenterID ?? CostCenter.FreeStock; ;
			ammTran.INDocType = inLine.DocType;
			ammTran.INLineNbr = inLine.LineNbr;
			Base.CostCenterDispatcherExt?.SetInventorySource(inLine);
			inLine = SyncAMLineRefernces(ammTran, inLine);

			//When zero cost need to make sure there is no default which resets to some avg, last, etc.
			if (tranUnitCost == 0 && inLine.UnitCost.GetValueOrDefault() != 0)
			{
				inLine.UnitCost = tranUnitCost;
				inLine = Base.transactions.Update(inLine);
			}

			if (splits != null && splits.Count > 0)
			{
				var prodItem = AMProdItem.PK.Find(Base, ammTran.OrderType, ammTran.ProdOrdID);
				var demandPlans = GetDemandPlans(ammTran, prodItem);

				//Only delete the INSplits when we know we have the records in our transaction splits to re-build the records.
				foreach (INTranSplit isplit in Base.splits.Select())
				{
					Base.splits.Delete(isplit);
				}

				var inSplits = CreateINTranSplits(inLine, splits);
				var mergedResults = MergeINTranSplits(inSplits, demandPlans, CurrentCachedDemandPlanList());

				foreach (PXResult<INTranSplit, INItemPlan> mergedResult in mergedResults)
				{
					var calcPlanType = (INItemPlan)mergedResult;
					var insertedSplit = Base.splits.Insert(mergedResult.GetItem<INTranSplit>());

					if (calcPlanType?.DemandPlanID == null)
					{
						continue;
					}
					var inItemPlan = GetINItemPlan(insertedSplit);
					if (inItemPlan?.PlanID != null)
					{
						//inItemPlan.DemandPlanID = calcPlanType.DemandPlanID;
						inItemPlan.PlanType = INPlanConstants.Plan77;
						inItemPlan = Base.Caches<INItemPlan>().Update(inItemPlan);

						//if prod order was completed short of SO demand, 
						//attach SO demand to this new plan record
						var origDemand = INItemPlan.PK.Find(Base, calcPlanType.DemandPlanID);
						if (origDemand != null && (prodItem?.Completed == true || inItemPlan.PlanQty >= prodItem?.QtyRemaining)
							&& inItemPlan.PlanQty < origDemand.PlanQty)
						{
							origDemand.SupplyPlanID = inItemPlan.PlanID;
							Base.Caches<INItemPlan>().Update(origDemand);
						}

						var refNoteID = doc.NoteID;
						var refEntityType = typeof(AMBatch).FullName;
						if (refNoteID == null)
						{
							refNoteID = calcPlanType.RefNoteID;
							refEntityType = calcPlanType.RefEntityType;
						}

						var preAllocatedPlan = new INItemPlan
						{
							InventoryID = inLine.InventoryID,
							SiteID = inLine.SiteID,
							SubItemID = inLine.SubItemID,
							LotSerialNbr = calcPlanType.LotSerialNbr,
							PlanQty = insertedSplit.BaseQty,
							DemandPlanID = calcPlanType.DemandPlanID,
							SupplyPlanID = inItemPlan.PlanID,
							RefNoteID = refNoteID,
							RefEntityType = refEntityType,
							PlanDate = calcPlanType.PlanDate,
							PlanType = INPlanConstants.Plan64,
							FixedSource = insertedSplit.SiteID != calcPlanType.SiteID
								? INReplenishmentSource.Transfer
								: INReplenishmentSource.None,
							SourceSiteID = insertedSplit.SiteID,
							Hold = false
						};
						Base.Caches<INItemPlan>().Insert(preAllocatedPlan);
					}
				}
			}

			//After splits are inserted, make sure the tran qty is still correct
			var locatedINLine = Base.Caches<INTran>().Locate(inLine);
			if (locatedINLine != null && Math.Abs(ammTran.Qty.GetValueOrDefault()) != locatedINLine.Qty)
			{
				locatedINLine.Qty = Math.Abs(ammTran.Qty.GetValueOrDefault());
				inLine = Base.transactions.Update(locatedINLine);
			}

			// Make sure we at least have a matching split line for the given transaction line...
			if(Base.Caches<INTranSplit>().Cached.RowCast<INTranSplit>()
				.Where(r => r.LineNbr == inLine.LineNbr
					&& !Base.Caches<INTranSplit>().GetStatus(r).IsDeleted())
				.Any() != true)
			{
				Base.transactions.Current = inLine;
				var inTranSplit = Base.splits.Insert();
				inTranSplit.Qty = Math.Abs(tranQty);
				inTranSplit.LotSerialNbr = string.IsNullOrWhiteSpace(ammTran.LotSerialNbr) ? null : ammTran.LotSerialNbr;
				if (ammTran.TranType.IsIn(INTranType.Receipt, INTranType.Adjustment))
				{
					inTranSplit.ExpireDate = ammTran.ExpireDate;
				}
				inLine = Base.transactions.Update(inLine);
			}

			var isTranAmtPositive = ammTran.TranAmt >= 0;
			ammTran.UnitCost = inLine.UnitCost;
			ammTran.TranAmt = Math.Abs(inLine.TranCost.GetValueOrDefault()) * (isTranAmtPositive ? 1 : -1);

			return ammTran;
		}

		public virtual AMMTran CreateStockItemINAdjustmentLines(AMBatch doc, AMMTran ammTran, List<AMMTranSplit> splits, decimal unitCost)
		{
			if (ammTran == null) throw new PXArgumentException(nameof(ammTran));

			if (splits != null && splits.Count > 0)
			{
				INTran? lastInTran = null;
				foreach (var split in splits)
				{
					lastInTran = CreateStockItemINAdjustmentLine(ammTran, split, split.Qty.GetValueOrDefault(), Math.Abs(unitCost));
					if (lastInTran != null)
					{
						lastInTran = SyncAMLineRefernces(ammTran, lastInTran);
					}
				}

				ammTran.INDocType = lastInTran?.DocType;
				ammTran.INLineNbr = lastInTran?.LineNbr;
				return ammTran;
			}

			var inTran = CreateStockItemINAdjustmentLine(ammTran, ammTran.Qty.GetValueOrDefault(), Math.Abs(unitCost));
			if (inTran != null)
			{
				inTran = SyncAMLineRefernces(ammTran, inTran);
				ammTran.INDocType = inTran.DocType;
				ammTran.INLineNbr = inTran.LineNbr;
			}

			return ammTran;
		}

		protected virtual INTran CreateStockItemINAdjustmentLine(AMMTran ammTran, AMMTranSplit ammTranSplit, decimal tranQty, decimal unitCost)
		{
			var line = FindExistingINTran(ammTran) ?? CreateStockItemINAdjustmentLine(ammTran, tranQty, unitCost);
			if (ammTranSplit == null)
			{
				return line;
			}

			if (line == null)
			{
				throw new PXArgumentException(nameof(line));
			}

			line.InventoryID = ammTranSplit.InventoryID;
			line.SubItemID = ammTranSplit.SubItemID;
			line.SiteID = ammTranSplit.SiteID;
			line.LocationID = ammTranSplit.LocationID;
			line.LotSerialNbr = ammTranSplit.LotSerialNbr;
			line.UOM = ammTranSplit.UOM;
			line.Qty = Math.Abs(tranQty) * ammTran.InvtMult.GetValueOrDefault();
			line.UnitCost = GetAdjustmentLineUnitCost(line, ammTran.UOM, unitCost);
			line.ExpireDate = ammTranSplit.ExpireDate;

			return line;
		}

		protected virtual INTran CreateStockItemINAdjustmentLine(AMMTran ammTran, decimal tranQty, decimal unitCost)
		{
			var line = Base.transactions.Insert(new INTran { TranType = INTranType.Adjustment });
			line.ReasonCode = ammTran.ReasonCodeID;
			line.AcctID = ammTran.WIPAcctID;
			line.SubID = ammTran.WIPSubID;
			line.TranDate = ammTran.TranDate;
			line.InventoryID = ammTran.InventoryID;
			line.SubItemID = ammTran.SubItemID;
			line.SiteID = ammTran.SiteID;
			line.LocationID = ammTran.LocationID;
			line.Qty = Math.Abs(tranQty) * ammTran.InvtMult.GetValueOrDefault();
			line.UOM = ammTran.UOM;
			line.LotSerialNbr = string.IsNullOrWhiteSpace(ammTran.LotSerialNbr) ? null : ammTran.LotSerialNbr;
			line.OrigRefNbr = ammTran.ReceiptNbr;
			line = Base.transactions.Update(line);

			line.ExpireDate = ammTran.ExpireDate;
			line.UnitCost = GetAdjustmentLineUnitCost(line, ammTran.UOM, unitCost);

			if (ProjectHelper.IsProjectFeatureEnabled())
			{
				line.ProjectID = ammTran.ProjectID;
				line.TaskID = ammTran.TaskID;
				line.CostCodeID = ammTran.CostCodeID;
			}

			line.CostCenterID = ammTran.CostCenterID ?? CostCenter.FreeStock;
			line.UnitPrice = 0m;
			line.TranAmt = 0m;
			Base.CostCenterDispatcherExt?.SetInventorySource(line);
			return line;
		}

		protected virtual decimal GetAdjustmentLineUnitCost(INTran inTran, string uom, decimal unitCost)
			=> inTran == null
				? 0m
				: (!string.IsNullOrWhiteSpace(inTran.OrigRefNbr) && inTran.Qty < 0
					? inTran.UnitCost.GetValueOrDefault()
					: GetUomUnitCost(uom, inTran, unitCost));

		protected virtual decimal GetUomUnitCost(string sourceUom, INTran inTran, decimal unitCost)
		{
			if (string.IsNullOrWhiteSpace(sourceUom)) throw new PXArgumentException(nameof(sourceUom));

			if (sourceUom.EqualsWithTrim(inTran.UOM))
			{
				return unitCost;
			}

			if (UomHelper.TryConvertFromToCost<INTran.inventoryID>(Base.Caches[typeof(INTran)], inTran, sourceUom, inTran.UOM,
				unitCost, out var amUnitCost))
			{
				return amUnitCost ?? unitCost;
			}
			return unitCost;
		}

		protected virtual INTran? FindExistingINTran(AMMTran tran)
		{
			var isRebuildLine = IsDocumentRebuild && !string.IsNullOrWhiteSpace(tran.INBatNbr);
			var inLine = isRebuildLine
				? INTran.PK.Find(Base, tran.INDocType, tran.INBatNbr, tran.INLineNbr)
				: null;

			if (inLine != null && inLine.TranType != tran.TranType)
			{
				Base.transactions.Delete(inLine);
				inLine = null;
			}

			if (inLine != null)
			{
				inLine.OrigRefNbr = tran.ReceiptNbr;
			}

			return inLine;
		}

		protected virtual List<INItemPlan> CurrentCachedDemandPlanList()
			=> Base.Caches<INItemPlan>().Cached.RowCast<INItemPlan>().Where(r => !Base.Caches<INItemPlan>().GetStatus(r).IsDeleted()).ToList();

		protected virtual List<PXResult<INTranSplit, INItemPlan>> MergeINTranSplits(List<INTranSplit> inTranSplits, List<PXResult<INItemPlan, INPlanType>> demandPlans, List<INItemPlan> cachededPlans)
		{
			var listResult = new List<PXResult<INTranSplit, INItemPlan>>();
			if (inTranSplits == null)
			{
				return listResult;
			}

			var cachedPlans2 = cachededPlans == null ? new List<INItemPlan>() : cachededPlans.ToList();
			foreach (var inTranSplit in inTranSplits)
			{
				if (demandPlans == null || demandPlans.Count == 0)
				{
					listResult.Add(new PXResult<INTranSplit, INItemPlan>(inTranSplit, null!));
					continue;
				}

				var currentAdded = false;

				INItemPlan dummySplitPlan = new INItemPlan { PlanQty = inTranSplit.BaseQty.GetValueOrDefault() };
				foreach (PXResult<INItemPlan, INPlanType> demandPlanResult in demandPlans)
				{
					var demandPlan = (INItemPlan)demandPlanResult;
					if (demandPlan?.PlanQty == null) continue;

					var isSales = demandPlan.PlanType == INPlanConstants.PlanM8 ||
								  demandPlan.PlanType == INPlanConstants.Plan60;
					if (!isSales) continue;

					var cachedQty = demandPlan.PlanID == null || cachedPlans2.Count == 0
						? 0m
						: cachedPlans2.Where(itemPlan => itemPlan.DemandPlanID == demandPlan.PlanID).Sum(s => s.PlanQty.GetValueOrDefault());
					var remainQty = demandPlan.PlanQty.GetValueOrDefault() - cachedQty;
					if (remainQty <= 0) continue;

					if (remainQty >= inTranSplit.BaseQty.GetValueOrDefault())
					{
						dummySplitPlan.PlanDate = demandPlan.PlanDate;
						dummySplitPlan.SiteID = inTranSplit.SiteID;
						dummySplitPlan.LotSerialNbr = inTranSplit.LotSerialNbr;
						dummySplitPlan.RefNoteID = demandPlan.RefNoteID;
						dummySplitPlan.DemandPlanID = demandPlan.PlanID;
						dummySplitPlan.PlanQty = inTranSplit.BaseQty.GetValueOrDefault();
						cachedPlans2.Add(dummySplitPlan);
						break;
					}

					var conversion = inTranSplit.BaseQty.GetValueOrDefault() == 0 ?
						1 :
						inTranSplit.Qty.GetValueOrDefault() / inTranSplit.BaseQty.GetValueOrDefault(); // qty = 1 box, baseqty = 4 so conversion = 0.25

					var newSplitBaseQty = inTranSplit.BaseQty.GetValueOrDefault() - remainQty;

					//remainQty < inTranSplit.BaseQty
					// Need current split = to remainQty
					inTranSplit.Qty = Math.Round(remainQty * conversion, 6, MidpointRounding.AwayFromZero);
					inTranSplit.BaseQty = remainQty;
					dummySplitPlan.PlanDate = demandPlan.PlanDate;
					dummySplitPlan.SiteID = inTranSplit.SiteID;
					dummySplitPlan.LotSerialNbr = inTranSplit.LotSerialNbr;
					dummySplitPlan.RefNoteID = demandPlan.RefNoteID;
					dummySplitPlan.DemandPlanID = demandPlan.PlanID;
					dummySplitPlan.PlanQty = inTranSplit.BaseQty.GetValueOrDefault();
					cachedPlans2.Add(dummySplitPlan);
					currentAdded = true;
					listResult.Add(new PXResult<INTranSplit, INItemPlan>(inTranSplit, dummySplitPlan));

					var newSplit = new INTranSplit
					{
						DocType = inTranSplit.DocType,
						TranType = inTranSplit.TranType,
						TranDate = inTranSplit.TranDate,
						InventoryID = inTranSplit.InventoryID,
						SubItemID = inTranSplit.SubItemID,
						SiteID = inTranSplit.SiteID,
						LocationID = inTranSplit.LocationID,
						LotSerialNbr = inTranSplit.LotSerialNbr,
						Qty = Math.Round(newSplitBaseQty * conversion, 6, MidpointRounding.AwayFromZero),
						BaseQty = newSplitBaseQty,
						ExpireDate = inTranSplit.ExpireDate
					};
					listResult.Add(new PXResult<INTranSplit, INItemPlan>(newSplit, new INItemPlan { PlanQty = newSplitBaseQty }));
					break;
				}

				if (!currentAdded)
				{
					listResult.Add(new PXResult<INTranSplit, INItemPlan>(inTranSplit, dummySplitPlan));
				}
			}
			return listResult;
		}

		protected virtual List<INTranSplit> CreateINTranSplits(INTran inTran, List<AMMTranSplit> ammTranSplits)
		{
			var list = new List<INTranSplit>();
			if (inTran?.LineNbr == null || ammTranSplits == null)
			{
				return list;
			}

			foreach (var ammTranSplit in ammTranSplits)
			{
				var inTranSplit = new INTranSplit
				{
					DocType = inTran.DocType,
					TranType = inTran.TranType,
					TranDate = inTran.TranDate,
					InventoryID = inTran.InventoryID,
					SubItemID = inTran.SubItemID,
					SiteID = inTran.SiteID,
					LocationID = inTran.LocationID,
					ExpireDate = ammTranSplit.ExpireDate,
					BaseQty = Math.Abs(ammTranSplit.BaseQty.GetValueOrDefault()),
					Qty = Math.Abs(ammTranSplit.Qty.GetValueOrDefault()),
					LotSerialNbr = string.IsNullOrWhiteSpace(ammTranSplit.LotSerialNbr)
						? null
						: ammTranSplit.LotSerialNbr
				};

				if (ammTranSplit.SiteID != null)
				{
					inTranSplit.SiteID = ammTranSplit.SiteID;
					inTranSplit.LocationID = ammTranSplit.LocationID ?? inTran.LocationID;
				}

				list.Add(inTranSplit);
			}

			return list;
		}

		protected virtual List<PXResult<INItemPlan, INPlanType>> GetDemandPlans(AMMTran line, AMProdItem prodItem)
		{
			if (line?.LineNbr == null) throw new ArgumentNullException(nameof(line));

			var list = new List<PXResult<INItemPlan, INPlanType>>();

			if (!AMDocType.IsDocTypeMove(line.DocType))
			{
				return list;
			}

			if (prodItem?.DemandPlanID != null)
			{
				return PXSelectJoin<INItemPlan,
					InnerJoin<INPlanType, On<INPlanType.planType, Equal<INItemPlan.planType>>>,
					Where<INItemPlan.planID, Equal<Required<INItemPlan.planID>>,
						And<INPlanType.isDemand, Equal<True>,
							And<INPlanType.isFixed, Equal<True>>>>>.Select(Base, prodItem.DemandPlanID)
				.ToList<INItemPlan, INPlanType>();
			}

			// Legacy lookup...
			foreach (AMProdItemSplit prodItemSplit in PXSelect<AMProdItemSplit,
				Where<AMProdItemSplit.orderType, Equal<Current<AMMTran.orderType>>,
					And<AMProdItemSplit.prodOrdID, Equal<Current<AMMTran.prodOrdID>>>>>.SelectMultiBound(Base, new object[] { line }))
			{
				if (prodItemSplit?.PlanID == null) continue;

				var rowList = GetDemandPlans(prodItemSplit.PlanID);

				if (rowList == null) continue;

				list.AddRange(rowList);
			}
			return list;
		}

		public virtual void PopulateINReceiptAttributes(AMBatch aDoc)
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>() == false)
			{
				return;
			}

			if (aDoc.DocType != AMDocType.Move)
			{
				return;
			}

			var processed = new HashSet<(int? inventoryID, string lotSerialNbr)>();
			var amAttributesHeaders = SelectFrom<AMBatchItemLotSerialAttributesHeader>
				.Where<AMBatchItemLotSerialAttributesHeader.docType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMBatchItemLotSerialAttributesHeader.batNbr.IsEqual<@AMP.AsUnicodeString>>
					.And<AMBatchItemLotSerialAttributesHeader.lotSerialNbr.IsNotNull>>
				.View.ReadOnly.Select(Base, aDoc.OrigDocType ?? aDoc.DocType, aDoc.OrigBatNbr ?? aDoc.BatNbr);

			var inLotSerialAttributeExt = Base.FindImplementation<ICopyLotSerialAttributesExt<INRegisterItemLotSerialAttributesHeader>>();
			if (inLotSerialAttributeExt == null)
				throw new PXInvalidOperationException();

			foreach (AMBatchItemLotSerialAttributesHeader amAttributesHeaderSet in amAttributesHeaders)
			{
				if (!processed.Add((amAttributesHeaderSet.InventoryID, amAttributesHeaderSet.LotSerialNbr?.ToUpper())))
					continue;

				AMBatchItemLotSerialAttributesHeader amAttributesHeader = amAttributesHeaderSet;

				if (amAttributesHeader.InventoryID != null)
				{
					var inAttributesHeader = new INRegisterItemLotSerialAttributesHeader
					{
						DocType = Base.Document.Current.DocType,
						RefNbr = Base.Document.Current.RefNbr,
						InventoryID = amAttributesHeader.InventoryID,
						LotSerialNbr = amAttributesHeader.LotSerialNbr,
					};
					var headerCache = inLotSerialAttributeExt.GetAttributesHeaderView();
					var locatedAttributesHeader = headerCache.Locate(inAttributesHeader);
					inAttributesHeader = locatedAttributesHeader == null || headerCache.Cache.GetStatus(locatedAttributesHeader).IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted)
						? headerCache.Insert(inAttributesHeader)
						: locatedAttributesHeader;

					inAttributesHeader.MfgLotSerialNbr = amAttributesHeader.MfgLotSerialNbr;
					inAttributesHeader = headerCache.Update(inAttributesHeader);

					inLotSerialAttributeExt.CopyAttributes(amAttributesHeader, inAttributesHeader, Base.Caches<AMBatchItemLotSerialAttributesHeader>());
				}
			}
		}

		protected virtual List<PXResult<INItemPlan, INPlanType>> GetDemandPlans(long? planID)
			=> PXSelectJoin<INItemPlan,
					InnerJoin<INPlanType, On<INPlanType.planType, Equal<INItemPlan.planType>>>,
					Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>,
						And<INPlanType.isDemand, Equal<True>,
							And<INPlanType.isFixed, Equal<True>>>>>.Select(Base, planID)
				.ToList<INItemPlan, INPlanType>();

		protected virtual INItemPlan GetINItemPlan(INTranSplit inTranSplit)
			=> Base.Caches<INItemPlan>().Locate(new INItemPlan { PlanID = inTranSplit.PlanID}) ??
			PXSelect<INItemPlan,
				Where<INItemPlan.planID, Equal<Required<INItemPlan.planID>>>>
			.Select(Base, inTranSplit?.PlanID);
	}
}

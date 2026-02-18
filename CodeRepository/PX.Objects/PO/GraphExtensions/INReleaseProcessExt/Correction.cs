using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.IN.Exceptions;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.IN.InventoryRelease.Accumulators;
using PX.Objects.IN.InventoryRelease.Accumulators.Documents;
using PX.Objects.IN.InventoryRelease.Accumulators.ItemHistory;
using PX.Objects.IN.InventoryRelease.Accumulators.Statistics.Item;
using PX.Objects.IN.InventoryRelease.DAC;
using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PO.GraphExtensions.INReleaseProcessExt
{
	public class Correction : PXGraphExtension<INReleaseProcess>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.inventory>() || PXAccess.FeatureInstalled<FeaturesSet.pOReceiptsWithoutInventory>();

		/// Overrides <seealso cref="INReleaseProcess.RegenerateInTranList(PXResultset{INTran, INTranSplit, InventoryItem})"/>
		[PXOverride]
		public void RegenerateInTranList(PXResultset<INTran, INTranSplit, InventoryItem> originalintranlist,
			Action<PXResultset<INTran, INTranSplit, InventoryItem>> base_RegenerateInTranList)
		{
			if (Base.inregister.Current.IsCorrection == true)
			{
				foreach (INTran receiptTran in SelectFrom<INTran>
					.InnerJoin<InventoryItem>.On<INTran.FK.InventoryItem>
					.Where<INTran.FK.INRegister.SameAsCurrent
					.And<INTran.tranType.IsEqual<INTranType.receipt>>
					.And<InventoryItem.stkItem.IsEqual<True>>
					.And<InventoryItem.valMethod.IsNotEqual<INValMethod.standard>>>
					.View.Select(Base))
				{
					GenerateAdjustmentForIssuedStock(receiptTran);
				}
			}

			base_RegenerateInTranList(originalintranlist);
		}

		protected virtual void GenerateAdjustmentForIssuedStock(INTran receiptTran)
		{
			INTran origTran = GetOrigReceiptTran(receiptTran);
			if (origTran == null || origTran.BaseQty == 0m || receiptTran.BaseQty == 0m) return;

			decimal? newUnitCost = receiptTran.TranCost / receiptTran.BaseQty;
			decimal? origUnitCost = origTran.TranCost / origTran.BaseQty;
			if (newUnitCost == origUnitCost) return;

			var item = InventoryItem.PK.Find(Base, receiptTran.InventoryID);
			PXView costReceiptStatusView = Base.GetReceiptStatusView(item);

			foreach (var splitGroup in SelectFrom<INTranSplit>
				.Where<INTranSplit.FK.Tran.SameAsCurrent>
				.View.ReadOnly.SelectMultiBound(Base, new[] { origTran })
				.RowCast<INTranSplit>().AsEnumerable()
				.GroupBy(s => new
				{
					s.InventoryID,
					s.CostSubItemID,
					s.CostSiteID,
					LotSerialNbr = item.ValMethod == INValMethod.Specific ? s.LotSerialNbr.ToLowerInvariant() : null
				}))
			{
				INTranSplit origSplit = splitGroup.First();
				foreach (PXResult<ReadOnlyCostStatus, ReceiptStatus> status in costReceiptStatusView
					.SelectMultiBound(new object[] { receiptTran, origSplit }, new object[] { origTran.InvtAcctID, origTran.InvtSubID }))
				{
					ReadOnlyCostStatus layer = status;
					ReceiptStatus receipt = status;

					decimal? origQty = 0m;
					decimal? qtyOnHand = 0m;

					switch (item.ValMethod)
					{
						case INValMethod.Average:
							if (layer.QtyOnHand == 0m && receipt.QtyOnHand != 0m)
							{
								origQty = layer.OrigQty;
								qtyOnHand = layer.QtyOnHand;
							}
							else
							{
								origQty = receipt.OrigQty;
								qtyOnHand = receipt.QtyOnHand;
							}
							break;
						case INValMethod.Specific:
							origQty = receipt.OrigQty;
							qtyOnHand = receipt.QtyOnHand;
							break;
						case INValMethod.FIFO:
							origQty = layer.OrigQty;
							qtyOnHand = layer.QtyOnHand;
							break;
					}

					if (origQty != 0m && qtyOnHand != origQty)
					{
						INTran newTran = Base.Copy(origTran, layer, item);

						newTran.DocType = receiptTran.DocType;
						newTran.RefNbr = receiptTran.RefNbr;
						newTran.InvtMult = 1;
						newTran.POReceiptType = receiptTran.POReceiptType;
						newTran.POReceiptNbr = receiptTran.POReceiptNbr;
						newTran.POReceiptLineNbr = receiptTran.POReceiptLineNbr;
						newTran.POLineType = receiptTran.POLineType;
						newTran.AcctID = null;
						newTran.SubID = null;

						newTran.TranCost = PXDBCurrencyAttribute.BaseRound(Base, (decimal)((origUnitCost - newUnitCost) * (origQty - qtyOnHand)));

						newTran.ReasonCode = Base.GetCorrectionReasonCode(receiptTran);

						newTran = Base.intranselect.Insert(newTran);
						INTranSplit newSplit = INTranSplit.FromINTran(newTran);
						newSplit = Base.intransplit.Insert(newSplit);
					}
					break;// only one record expected
				}
			}
		}

		private INTran GetOrigReceiptTran(INTran tran)
		{
			var line = POReceiptLine.PK.Find(Base, tran.POReceiptType, tran.POReceiptNbr, tran.POReceiptLineNbr);
			while (line != null)
			{
				INTran origTran = SelectFrom<INTran>
					.Where<INTran.docType.IsIn<INDocType.receipt, INDocType.issue>
					.And<INTran.tranType.IsEqual<INTranType.receipt>>
					.And<INTran.pOReceiptType.IsEqual<POReceiptLine.origReceiptType.FromCurrent>>
					.And<INTran.pOReceiptNbr.IsEqual<POReceiptLine.origReceiptNbr.FromCurrent>>
					.And<INTran.pOReceiptLineNbr.IsEqual<POReceiptLine.origReceiptLineNbr.FromCurrent>>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { line });
				if (origTran != null)
				{
					return origTran;
				}
				else
				{
					line = POReceiptLine.PK.Find(Base, line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
				}
			}
			return null;
		}

		/// Overrides <seealso cref="INReleaseProcess.ProcessLinkedAllocation(INRegister)"/>
		[PXOverride]
		public void ProcessLinkedAllocation(INRegister doc,
			Action<INRegister> base_ProcessLinkedAllocation)
		{
			base_ProcessLinkedAllocation(doc);

			if (doc.IsCorrection != true) return;

			POReceipt receipt =
				SelectFrom<POReceipt>.
				Where<POReceipt.receiptNbr.IsEqual<POReceipt.receiptNbr.AsOptional>.
				And<POReceipt.receiptType.IsEqual<POReceipt.receiptType.AsOptional>>.
				And<POReceipt.origReceiptNbr.IsNotNull>>
				.View.SelectSingleBound(Base, null, new[] { doc.POReceiptNbr, doc.POReceiptType });

			if (receipt == null) return;

			List<SOLineSplit> soSplits =
				SelectFrom<SOLineSplit>.
				Where<SOLineSplit.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<SOLineSplit.pOReceiptNbr.IsIn<POReceipt.origReceiptNbr.FromCurrent, POReceipt.receiptNbr.FromCurrent>>.
					And<SOLineSplit.baseShippedQty.IsNotEqual<decimal0>>>
				.View.SelectMultiBound(Base, new object[] { receipt })
				.AsEnumerable().RowCast<SOLineSplit>().ToList();

			foreach (SOLineSplit soSplit in soSplits)
			{
				if (soSplit.BaseShippedQty > soSplit.BaseQty)
				{
					SOShipment shipment =
						SelectFrom<SOShipment>.
							InnerJoin<SOShipLine>.On<SOShipLine.FK.Shipment>.
							Where<SOShipLine.FK.OrderLineSplit.SameAsCurrent>
						.View.ReadOnly.SelectSingleBound(Base, new object[] { soSplit });

					var itemValueExt = Base.solinesplit.Cache.GetValueExt<SOShipLineSplit.inventoryID>(soSplit);
					var inventoryCD = PXFieldState.UnwrapValue(itemValueExt);
					throw new PXException(Messages.ShipmentMustBeCorrected, inventoryCD, shipment.ShipmentNbr);
				}
			}
		}

		/// Overrides <seealso cref="INReleaseProcess.ThrowNegativeQtyException"/>
		[PXOverride]
		public void ThrowNegativeQtyException(INTran tran, INTranSplit split, INCostStatus lastLayer,
			Action<INTran, INTranSplit, INCostStatus> base_ThrowNegativeQtyException)
		{
			if (Base.inregister.Current.IsCorrection == true
				&& tran.POReceiptType == POReceiptType.POReceipt && tran.ExactCost == true)
			{
				var item = InventoryItem.PK.Find(Base, tran.InventoryID);
				var site = INSite.PK.Find(Base, tran.SiteID);

				if (split.ValMethod == INValMethod.Specific && !string.IsNullOrEmpty(split.LotSerialNbr))
				{
					throw new CorrectionOversoldException(Messages.CorrectionResultingOversoldSpecific,
						item?.InventoryCD.TrimEnd(), split.LotSerialNbr, site?.SiteCD.TrimEnd());
				}

				if (split.ValMethod == INValMethod.FIFO && !string.IsNullOrEmpty(lastLayer?.ReceiptNbr))
				{
					throw new CorrectionOversoldException(Messages.CorrectionResultingOversoldFifo,
						item?.InventoryCD.TrimEnd(), lastLayer.ReceiptNbr);
				}

				throw new CorrectionOversoldException(
					item?.NegQty == true ? Messages.CorrectionResultingOversold : Messages.CorrectionResultingNegQty,
					item?.InventoryCD.TrimEnd(), site?.SiteCD.TrimEnd());
			}

			base_ThrowNegativeQtyException(tran, split, lastLayer);
		}

		/// Overrides <seealso cref="INReleaseProcess.UpdatePOReceiptLineReleased"/>
		[PXOverride]
		public POReceiptLineUpdate UpdatePOReceiptLineReleased(INTran tran,
			Func<INTran, POReceiptLineUpdate> base_UpdatePOReceiptLineReleased)
		{
			POReceiptLineUpdate row = base_UpdatePOReceiptLineReleased(tran);
			if (row != null && Base.inregister.Current.IsCorrection == true && row.ReasonCode == null)
			{
				row.ReasonCode = tran.ReasonCode;
			}

			return row;
		}

		/// Overrides <seealso cref="INReleaseProcess.ProcessINTranCosts"/>
		[PXOverride]
		public INTran ProcessINTranCosts(IEnumerable<INTranCost> correctionINTranCosts, JournalEntry je, INRegister doc, Lazy<INPIController> piController, INTran prevTran,
			Func<IEnumerable<INTranCost>, JournalEntry, INRegister, Lazy<INPIController>, INTran, INTran> base_ProcessINTranCosts)
		{
			var withoutCorrectionINTranCosts = correctionINTranCosts.Where(tranCost => doc.IsCorrection == false || tranCost.TranType == INTranType.Receipt);
			prevTran = base_ProcessINTranCosts(withoutCorrectionINTranCosts, je, doc, piController, prevTran);
			if (doc.IsCorrection == true)
			{
				int? InventoryID = null;
				int? SiteID = null;
				decimal? QtyReceived = 0m, CostReceived = 0m;
				//Last Cost must be calculated before Issue Transactions are added to Item Cost History
				foreach (ItemCostHist hist in Base.itemcosthist.Cache.Inserted.RowCast<ItemCostHist>()
											  .OrderBy(hist => hist.InventoryID).ThenBy(hist => hist.SiteID))
				{
					if (InventoryID != hist.InventoryID || SiteID != hist.CostSiteID)
					{
						QtyReceived = 0m;
						CostReceived = 0m;
					}

					INSite insite = INSite.PK.Find(Base, hist.CostSiteID);

					if (insite != null)
					{
						ItemStats stats = new ItemStats();
						stats.InventoryID = InventoryID = hist.InventoryID;
						stats.SiteID = SiteID = hist.CostSiteID;

						stats = Base.itemstats.Insert(stats);

						QtyReceived += (hist.FinPtdQtyReceived > 0 ? hist.FinPtdQtyReceived : 0) + hist.FinPtdQtyTransferIn + hist.FinPtdQtyAssemblyIn;
						CostReceived += (hist.FinPtdCostReceived > 0 ? hist.FinPtdCostReceived : 0) + hist.FinPtdCostTransferIn + hist.FinPtdCostAssemblyIn;
						if (QtyReceived != 0m && CostReceived != 0m)
						{
							stats.LastCost = PXDBPriceCostAttribute.Round((decimal)(CostReceived / QtyReceived));
							stats.LastCostDate = INReleaseProcess.GetLastCostTime(Base.itemstats.Cache);
						}
						else
						{
							stats.LastCost = 0m;
							stats.LastCostDate = INItemStats.MinDate.get();
						}

						stats.MaxCost = stats.LastCost;
						stats.MinCost = stats.LastCost;
					}
				}

				correctionINTranCosts = Base.intrancost.Cache.Inserted.RowCast<INTranCost>()
						.Where(tranCost => tranCost.TranType != INTranType.Receipt);
				prevTran = base_ProcessINTranCosts(correctionINTranCosts, je, doc, piController, prevTran);
			}

			return prevTran;
		}
	}
}

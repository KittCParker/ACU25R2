using System;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.BQLConstants;
using PX.Objects.Common;
using PX.Objects.AR;
using PX.Objects.GL.FinPeriods;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.SO;
using PX.Objects.SO.Models;
using SOLineSplit3 = PX.Objects.PO.POOrderEntry.SOLineSplit3;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	/// <summary>
	/// An extension of the <see cref="POReceiptEntry"/> graph and
	/// the <see cref="SO2POSync"/> and <see cref="Correction"/> graph extensions.
	/// It holds correction logic between purchase orders,
	/// sales orders, and inventory transactions in the context of drop-ship and correction scenarios.
	/// </summary>
	/// <remarks>This extension is active only when the <see cref="Correction"/>
	/// extension is active.</remarks>
	public class CorrectionSO2POSync : PXGraphExtension<Correction, SO2POSync, POReceiptEntry>
	{
		public static bool IsActive() => Correction.IsActive();

		[InjectDependency]
		public IFinPeriodUtils FinPeriodUtils { get; set; }

		#region Event handlers
		protected virtual void _(Events.RowSelected<POReceiptLine> e)
		{
			if (Base.Document.Current?.OrigReceiptNbr != null && e.Row?.OrigReceiptNbr != null && e.Row.POType == POOrderType.DropShip)
				PXUIFieldAttribute.SetEnabled<POReceiptLine.allowComplete>(e.Cache, e.Row, false);
		}

		protected virtual void _(Events.RowPersisting<POReceiptLine> e)
		{
			if (e.Row.IsCorrection != true)
				return;

			if (e.Operation.Command().IsIn(PXDBOperation.Insert, PXDBOperation.Update))
			{
				if (e.Row.IsStockItem == false && e.Row.IsKit == true && e.Row.IsAdjustedIN == true)
				{
					if (e.Cache.RaiseExceptionHandling<POReceiptLine.isAdjusted>(e.Row, null,
						new PXSetPropertyException(e.Row, Messages.CannotCorrectOrCancelNonStockKit, PXErrorLevel.RowError, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(e.Row))))
					{
						throw new PXRowPersistingException(nameof(POReceiptLine.isAdjusted), e.Row.IsAdjustedIN, Messages.CannotCorrectOrCancelNonStockKit, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(e.Row));
					}
				}

				if (Base.Document.Current.POType != POOrderType.DropShip)
				{
					if (e.Row.CanceledWithoutCorrection == false && e.Row.IsAdjustedIN == true)
					{
						RecreateDemandPlan(e.Row);
					}

					Base.ValidateUomConversionNotAdjusted(e.Row);
				}
			}
			else if (e.Operation.Command() == PXDBOperation.Delete && e.Row.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
			{
				RemoveZeroDemandPlan(e.Row);
			}
		}

		private void RecreateDemandPlan(POReceiptLine receiptLine)
		{
			if (receiptLine.LineType.IsNotIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
				return;

			POLine poLine = Base.GetReferencedPOLine(receiptLine.POType, receiptLine.PONbr, receiptLine.POLineNbr);
			if (poLine.PlanID == null)
				return;

			var soSplits = GetParentSOSplits(poLine, receiptLine);

			//The Release of the Correction Receipt and Release of the Correction Inventory are combined
			//into one transaction, so Demand Plan must be saved before the Release if it is already closed
			//and must be recreated.
			foreach (SOLineSplit soSplit in soSplits)
			{
				if (soSplit.Completed == true && soSplit.PlanID == null)
				{
					soSplit.PlanID = Base1.InsertParentPlan(soSplit, poLine, 0m);
					Base1.SOSplitCache.Update(soSplit);
				}
				else if (poLine.PlanID < 0 && soSplit.PlanID != null)
				{
					INItemPlan demandPlan = INItemPlan.PK.Find(Base, soSplit.PlanID, PKFindOptions.IncludeDirty);
					bool rewriteSupplyPlan = demandPlan.SupplyPlanID == null;
					if (rewriteSupplyPlan == false)
					{
						INItemPlan supplyPlan = INItemPlan.PK.Find(Base, demandPlan.SupplyPlanID, PKFindOptions.IncludeDirty);
						if (supplyPlan == null)
						{
							rewriteSupplyPlan = true;
						}
					}

					if (rewriteSupplyPlan)
					{
						demandPlan.SupplyPlanID = poLine.PlanID;
						Base1.PlanCache.Update(demandPlan);
					}
				}
			}
		}

		private void RemoveZeroDemandPlan(POReceiptLine receiptLine)
		{
			POLine poLine = Base.GetReferencedPOLine(receiptLine.POType, receiptLine.PONbr, receiptLine.POLineNbr);
			var soSplits = GetParentSOSplits(poLine, receiptLine, onlyWithPlans: true);
			foreach (SOLineSplit soSplit in soSplits)
			{
				INItemPlan demandPlan = INItemPlan.PK.Find(Base, soSplit.PlanID);
				if (demandPlan.PlanQty == 0m)
				{
					Base1.PlanCache.Delete(demandPlan);
					soSplit.PlanID = null;
					Base1.SOSplitCache.Update(soSplit);
				}
			}
		}

		private List<SOLineSplit> GetParentSOSplits(POLine poLine, POReceiptLine receiptLine, bool onlyWithPlans = false)
		{
			return
				SelectFrom<SOLineSplit>.
				Where<
					Exists<
						SelectFrom<SOLineSplit3>.
						Where<
							SOLineSplit3.orderType.IsEqual<SOLineSplit.orderType>.
							And<SOLineSplit3.orderNbr.IsEqual<SOLineSplit.orderNbr>>.
							And<SOLineSplit3.lineNbr.IsEqual<SOLineSplit.lineNbr>>.
							And<SOLineSplit3.parentSplitLineNbr.IsEqual<SOLineSplit.splitLineNbr>>.
							And<SOLineSplit3.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>>.
							And<SOLineSplit3.pOReceiptNbr.IsEqual<POReceiptLine.origReceiptNbr.FromCurrent>>>>.
					And<SOLineSplit.baseQty.IsNotEqual<decimal0>>.
					And<
						SOLineSplit.planID.IsNull.And<@P.AsBool.IsEqual<False>>.
						Or<SOLineSplit.planID.IsNotNull>>.
					And<SOLineSplit.pOType.IsEqual<POLine.orderType.FromCurrent>>.
					And<SOLineSplit.pONbr.IsEqual<POLine.orderNbr.FromCurrent>>.
					And<SOLineSplit.pOLineNbr.IsEqual<POLine.lineNbr.FromCurrent>>>.
				View.SelectMultiBound(Base, new object[] { poLine, receiptLine }, onlyWithPlans)
				.AsEnumerable().RowCast<SOLineSplit>().ToList();
		}
		#endregion

		/// Overrides <seealso cref="POReceiptEntry.PreReleaseReceipt(POReceipt, Lazy{INRegisterEntryBase})"/>
		[PXOverride]
		public void PreReleaseReceipt(POReceipt doc, Lazy<INRegisterEntryBase> inRegisterEntry,
			Action<POReceipt, Lazy<INRegisterEntryBase>> base_PreReleaseReceipt)
		{
			base_PreReleaseReceipt(doc, inRegisterEntry);

			bool isCorrection = doc.ReceiptType == POReceiptType.POReceipt && doc.OrigReceiptNbr != null;
			if (!isCorrection || doc.POType == POOrderType.DropShip)
				return;

			foreach (PXResult<POReceiptLine, POReceiptLineSplit, POReceiptLine2> res in
				SelectFrom<POReceiptLine>.
				LeftJoin<POReceiptLineSplit>.On<POReceiptLineSplit.FK.ReceiptLine>.
				InnerJoin<POReceiptLine2>.On<
					POReceiptLine2.receiptType.IsEqual<POReceiptLine.origReceiptType>.
					And<POReceiptLine2.receiptNbr.IsEqual<POReceiptLine.origReceiptNbr>>.
					And<POReceiptLine2.lineNbr.IsEqual<POReceiptLine.origReceiptLineNbr>>>.
				Where<
					POReceiptLine.FK.Receipt.SameAsCurrent.
					And<POReceiptLine.lineType.IsIn<POLineType.goodsForSalesOrder, POLineType.nonStockForSalesOrder>>.
					And<POReceiptLine.isAdjustedIN.IsEqual<False>>>.
				View.Select(Base))
			{
				var (line, receiptSplit, origLine) = res;
				foreach (SOLineSplit soSplit in GetSOSplitsByReceiptLine(origLine, receiptSplit.LotSerialNbr))
				{
					soSplit.POReceiptNbr = line.ReceiptNbr;
					soSplit.POReceiptType = line.ReceiptType;
					Base1.SOSplitCache.Update(soSplit);
				}
			}
		}

		private List<SOLineSplit> GetSOSplitsByReceiptLine(POReceiptLine origReceiptLine, string lotSerialNbr)
		{
			return
				SelectFrom<SOLineSplit>.
				InnerJoin<SOLineSplit3>.On<
					SOLineSplit.orderType.IsEqual<SOLineSplit3.orderType>.
					And<SOLineSplit.orderNbr.IsEqual<SOLineSplit3.orderNbr>>.
					And<SOLineSplit.lineNbr.IsEqual<SOLineSplit3.lineNbr>>.
					And<SOLineSplit.parentSplitLineNbr.IsEqual<SOLineSplit3.splitLineNbr>>>.
				Where<
					SOLineSplit.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>.
					And<SOLineSplit.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.FromCurrent>>.
					And<SOLineSplit3.pOType.IsEqual<POReceiptLine.pOType.FromCurrent>>.
					And<SOLineSplit3.pONbr.IsEqual<POReceiptLine.pONbr.FromCurrent>>.
					And<SOLineSplit3.pOLineNbr.IsEqual<POReceiptLine.pOLineNbr.FromCurrent>>.
					And<
						POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault.IsNull.
						Or<POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault.IsEqual<EmptyString>>.
						Or<SOLineSplit.lotSerialNbr.IsNull>.
						Or<SOLineSplit.lotSerialNbr.IsEqual<EmptyString>>.
						Or<SOLineSplit.lotSerialNbr.IsEqual<POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault>>>>.
				OrderBy<SOLineSplit.lotSerialNbr.Desc>.
				View.SelectMultiBound(Base, new object[] { origReceiptLine }, new[] { lotSerialNbr, lotSerialNbr, lotSerialNbr })
				.AsEnumerable().RowCast<SOLineSplit>().ToList();
		}

		/// Overrides <seealso cref="Correction.ResetCorrectionLineWithSameCury(POReceiptLine)"/>
		[PXOverride]
		public void ResetCorrectionLineWithSameCury(POReceiptLine correctionLine,
			Action<POReceiptLine> base_ResetCorrectionLineWithSameCury)
		{
			base_ResetCorrectionLineWithSameCury(correctionLine);

			if (correctionLine.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
				RemoveZeroDemandPlan(correctionLine);
		}


		/// Overrides <seealso cref="Correction.OnBeforeAddingReversalLine(POReceiptLine, POReceiptLine, IItemPlanPOReceiptSource)"/>
		[PXOverride]
		public void OnBeforeAddingReversalLine(POReceiptLine line, POReceiptLine origLine, IItemPlanPOReceiptSource split,
			Action<POReceiptLine, POReceiptLine, IItemPlanPOReceiptSource> base_OnBeforeAddingReversalLine)
		{
			base_OnBeforeAddingReversalLine(line, origLine, split);

			if (line.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
				ReduceSOAllocationOnReleaseCorrection(origLine, split);
		}

		protected virtual void ReduceSOAllocationOnReleaseCorrection(POReceiptLine origLine, IItemPlanPOReceiptSource posplit)
		{
			POLine poLine = Base.GetReferencedPOLine(origLine.POType, origLine.PONbr, origLine.POLineNbr);
			poLine = Base.ReopenPOLineIfNeeded(poLine);

			if (POOrderType.IsNormalType(origLine?.POType) && origLine.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
			{
				var splits = GetSOSplitsByReceiptLine(origLine, posplit.LotSerialNbr);
				decimal returnQty = origLine.LineType == POLineType.NonStockForSalesOrder
					? origLine.BaseQty ?? 0
					: posplit.BaseQty ?? 0;

				foreach (var sosplit in splits)
				{
					returnQty -= Base1.UpdateSOAllocation(sosplit, poLine, returnQty, isCorrection: true);
					if (returnQty <= 0)
						break;
				}
			}
		}


		/// Overrides <seealso cref="Correction.OnAfterCancelReceiptLine(POReceipt, POReceiptLine, POLine)"/>
		[PXOverride]
		public void OnAfterCancelReceiptLine(POReceipt receipt, POReceiptLine line, POLine poLine,
			Action<POReceipt, POReceiptLine, POLine> base_OnAfterCancelReceiptLine)
		{
			base_OnAfterCancelReceiptLine(receipt, line, poLine);

			if (receipt.POType != POOrderType.DropShip)
				return;

			var demand = Base1.GetRelatedDemand(line);
			if (!demand.Any())
				return;

			RevertDemandOrdersForLine(line, poLine, demand);
		}

		/// Overrides <seealso cref="SO2POSync.RevertDemandOrdersOrigReceipt(POReceiptLine, POLine, PXResult{SOLineSplit, SOLine4}[])"/>
		[PXOverride]
		public void RevertDemandOrdersOrigReceipt(POReceiptLine line, POLine poLine, PXResult<SOLineSplit, SOLine4>[] demand,
			Action<POReceiptLine, POLine, PXResult<SOLineSplit, SOLine4>[]> base_RevertDemandOrdersOrigReceipt)
		{
			base_RevertDemandOrdersOrigReceipt(line, poLine, demand);

			if (demand.Length != 1)
			{
				// correction for legacy drop-shipments are not supported
				throw new PXInvalidOperationException();
			}

			var origLine = POReceiptLine.PK.Find(Base, line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
			if (origLine == null)
			{
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<POReceiptLine>(),
					line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
			}

			RevertDemandOrdersForLine(origLine, poLine, demand);
		}

		protected virtual void RevertDemandOrdersForLine(POReceiptLine line, POLine poLine, PXResult<SOLineSplit, SOLine4>[] demand)
		{
			var (soSplit, soLine) = demand[0];
			bool reopenSplit = poLine.Completed == false && soSplit.Completed == true;
			bool samePOReceiptUOM = line.UOM == soLine.UOM;
			SOLineSplit soSplitCopy = PXCache<SOLineSplit>.CreateCopy(soSplit);
			SOLine4 soLineCopy = PXCache<SOLine4>.CreateCopy(soLine);

			decimal? baseReceivedQty = line.BaseReceiptQty;
			decimal? receivedQty = samePOReceiptUOM
				? line.ReceiptQty
				: INUnitAttribute.ConvertFromBase<SOLine4.inventoryID, SOLine4.uOM>(Base1.SOLineCache, soLineCopy, baseReceivedQty ?? 0m, INPrecision.QUANTITY);

			if (reopenSplit)
			{
				soSplitCopy.Completed = false;
				soSplitCopy.POReceiptType = null;
				soSplitCopy.POReceiptNbr = null;
				soSplitCopy.POCompleted = false;
				soSplitCopy = PXCache<SOLineSplit>.CreateCopy(Base1.SOSplitCache.Update(soSplitCopy));
			}

			soSplitCopy.BaseShippedQty -= baseReceivedQty;
			if (samePOReceiptUOM)
				soSplitCopy.ShippedQty -= receivedQty;
			else
				PXDBQuantityAttribute.CalcTranQty<SOLineSplit.shippedQty>(Base1.SOSplitCache, soSplitCopy);
			soSplitCopy = Base1.SOSplitCache.Update(soSplitCopy);

			bool reopenLine = reopenSplit && soLineCopy.Completed == true;
			if (reopenLine)
			{
				soLineCopy.Completed = false;
				soLineCopy.OpenLine = true;
				soLineCopy = PXCache<SOLine4>.CreateCopy(Base1.SOLineCache.Update(soLineCopy));
			}

			soLineCopy.BaseShippedQty -= soLineCopy.LineSign * baseReceivedQty;
			if (samePOReceiptUOM)
				soLineCopy.ShippedQty -= soLineCopy.LineSign * receivedQty;
			else
				PXDBQuantityAttribute.CalcBaseQty<SOLine4.baseShippedQty>(Base1.SOLineCache, soLineCopy);
			soLineCopy = Base1.SOLineCache.Update(soLineCopy);

			SOOrder order = PXParentAttribute.SelectParent<SOOrder>(Base1.SOLineCache, soLineCopy);
			if (order == null)
			{
				throw new Common.Exceptions.RowNotFoundException(Base1.SOOrderCache, soLineCopy.OrderType, soLineCopy.OrderNbr);
			}

			if (reopenLine)
			{
				order.OpenLineCntr++;
				if (order.Completed == true)
				{
					order.MarkOpen();
				}
			}

			CancelOrderShipment(order, line);

			INItemPlan newPlan = CreateSoToDropShipPlan(soSplitCopy);
			if (newPlan != null)
			{
				newPlan.SupplyPlanID = poLine.PlanID;
				newPlan = Base1.PlanCache.Insert(newPlan);
				soSplitCopy.PlanID = newPlan.PlanID;
			}

			demand[0] = new PXResult<SOLineSplit, SOLine4>(soSplitCopy, soLineCopy);
		}

		protected virtual void CancelOrderShipment(SOOrder order, POReceiptLine line)
		{
			var oshipment = SOOrderShipment.FromDropshipPOReceipt(Base.Document.Current, order, line);
			SOOrderShipment existing =
				PXSelect<SOOrderShipment,
				Where<
					SOOrderShipment.shipmentType, Equal<SOShipmentType.dropShip>,
					And<SOOrderShipment.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
					And<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
					And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>>>
				.Select(Base, oshipment.ShipmentNbr, oshipment.OrderType, oshipment.OrderNbr);
			if (existing == null)
			{
				throw new Common.Exceptions.RowNotFoundException(Base1.SOOrderShipmentCache,
					oshipment.OrderType, oshipment.OrderNbr, oshipment.ShippingRefNoteID);
			}

			if (existing.Canceled == false)
			{
				existing.Canceled = true;
				Base1.SOOrderShipmentCache.Update(existing);
				order.ShipmentCntr--;
				Base1.SOOrderCache.MarkUpdated(order, assertError: true);
			}
		}

		protected virtual INItemPlan CreateSoToDropShipPlan(SOLineSplit soLineSplit)
		{
			if (soLineSplit.PlanID == null && soLineSplit.Completed != true && soLineSplit.POType == PODocType.DropShip)
			{
				var soEntry = PXGraph.CreateInstance<SOOrderEntry>();
				var itemPlanExtension = soEntry.FindImplementation<ItemPlan<SOOrderEntry, SOOrder, SOLineSplit>>();
				var plan = itemPlanExtension.DefaultValues(new INItemPlan(), soLineSplit);
				if (plan != null)
				{
					plan.RefEntityType = typeof(SOOrder).FullName;
					return plan;
				}
			}

			return null;
		}


		/// Overrides <seealso cref="POReceiptEntry.ActualizeAndValidatePOReceiptForReleasing(POReceipt)"/>
		[PXOverride]
		public POReceipt ActualizeAndValidatePOReceiptForReleasing(POReceipt receipt,
			Func<POReceipt, POReceipt> base_ActualizeAndValidatePOReceiptForReleasing)
		{
			if (receipt.OrigReceiptNbr != null && receipt.POType != POOrderType.DropShip)
				ThrowIfItemIsShipped(receipt);

			return base_ActualizeAndValidatePOReceiptForReleasing(receipt);
		}

		/// Overrides <seealso cref="Correction.EnsureCanCorrect(POReceipt, bool)"/>
		[PXOverride]
		public void EnsureCanCorrect(POReceipt receipt, bool isCancellation,
			Action<POReceipt, bool> base_EnsureCanCorrect)
		{
			base_EnsureCanCorrect(receipt, isCancellation);

			ThrowIfReceiptHasRelatedSOInvoice(receipt, isCancellation);

			bool isDropShip = Base.Document.Current.POType == POOrderType.DropShip;
			if (!isDropShip && isCancellation)
				ThrowIfItemIsShipped(Base.Document.Current, isCancellation: true);
		}

		/// Overrides <seealso cref="Correction.EnsureCanCorrectByOriginalReceipt(POReceipt, POReceipt, bool)"/>
		[PXOverride]
		public void EnsureCanCorrectByOriginalReceipt(POReceipt correctionReceipt, POReceipt originalReceipt, bool useMessageForSave,
			Action<POReceipt, POReceipt, bool> base_EnsureCanCorrectByOriginalReceipt)
		{
			base_EnsureCanCorrectByOriginalReceipt(correctionReceipt, originalReceipt, useMessageForSave);

			ThrowIfReceiptHasRelatedSOInvoice(originalReceipt);
		}

		private void ThrowIfItemIsShipped(POReceipt receipt, bool isCancellation = false)
		{
			List<SOLineSplit> soSplits =
				SelectFrom<SOLineSplit>.
				Where<
					SOLineSplit.pOReceiptType.IsEqual<POReceipt.receiptType.AsOptional>.
					And<SOLineSplit.pOReceiptNbr.IsEqual<POReceipt.receiptNbr.AsOptional>>.
					And<SOLineSplit.baseShippedQty.IsNotEqual<decimal0>>>.
				View.ReadOnly.SelectMultiBound(Base, null, new[] { receipt.ReceiptType, isCancellation ? receipt.ReceiptNbr : receipt.OrigReceiptNbr })
				.AsEnumerable().RowCast<SOLineSplit>().ToList();

			foreach (SOLineSplit soSplit in soSplits)
			{
				PXResult<SOShipment> shipmentResult =
					SelectFrom<SOShipment>.
					InnerJoin<SOShipLine>.On<SOShipLine.FK.Shipment>.
					InnerJoin<SOOrderShipment>.On<
						SOOrderShipment.FK.Shipment.
						And<SOOrderShipment.orderNbr.IsEqual<SOLineSplit.orderNbr.FromCurrent>>.
						And<SOOrderShipment.orderType.IsEqual<SOLineSplit.orderType.FromCurrent>>>.
					Where<SOShipLine.FK.OrderLineSplit.SameAsCurrent>.
					View.ReadOnly.SelectSingleBound(Base, new object[] { soSplit });

				SOShipment shipment = (SOShipment)shipmentResult;
				SOOrderShipment orderShipment = shipmentResult.GetItem<SOOrderShipment>();

				if (orderShipment.InvtRefNbr != null)
				{
					var itemValueExt = Base1.SOSplitCache.GetValueExt<SOShipLineSplit.inventoryID>(soSplit);
					var inventoryCD = PXFieldState.UnwrapValue(itemValueExt);
					throw new PXException(Messages.ItemIsAlreadyShipped, receipt.OrigReceiptNbr, inventoryCD);
				}

				if (isCancellation || shipment.Confirmed == true)
				{
					var itemValueExt = Base1.SOSplitCache.GetValueExt<SOShipLineSplit.inventoryID>(soSplit);
					var inventoryCD = PXFieldState.UnwrapValue(itemValueExt);
					throw new PXException(Messages.ShipmentMustBeCorrected, inventoryCD, shipment.ShipmentNbr);
				}
			}
		}

		private void ThrowIfReceiptHasRelatedSOInvoice(POReceipt receipt, bool isCancellation = false)
		{
			ARTran tran =
				SelectFrom<POReceipt>.
				InnerJoin<ARTran>.On<
					ARTran.sOShipmentNbr.IsEqual<POReceipt.receiptNbr>.
					And<ARTran.sOShipmentType.IsEqual<SOShipmentType.dropShip>>>.
				Where<
					POReceipt.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceipt.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>.
					And<
						ARTran.canceled.IsNotEqual<True>.
						And<ARTran.isCancellation.IsNotEqual<True>>.
						Or<ARTran.released.IsNotEqual<True>>>>.
				View.ReadOnly.SelectSingleBound(Base, new[] { receipt })
				.AsEnumerable().Cast<PXResult<POReceipt, ARTran>>().FirstOrDefault();

			if (tran != null)
			{
				throw new PXException(isCancellation ? Messages.CannotCancelReceiptWithInvoice : Messages.CannotCorrectReceiptWithInvoice, receipt.ReceiptNbr, tran.RefNbr, tran.SOOrderNbr);
			}
		}


		/// Overrides <seealso cref="Correction.ThrowIfNotAppropriateLineTypeExist(POReceipt, bool)"/>
		[PXOverride]
		public void ThrowIfNotAppropriateLineTypeExist(POReceipt receipt, bool isCancellation,
			Action<POReceipt, bool> base_ThrowIfNotAppropriateLineTypeExist)
		{
			bool hasDirectLinesInDropship = (receipt.POType == POOrderType.DropShip)
				&& Base.transactions.Select().AsEnumerable().RowCast<POReceiptLine>()
					.Any(line => line.LineType.IsIn(POLineType.GoodsForInventory, POLineType.NonStock));

			if (hasDirectLinesInDropship)
				throw new PXException(isCancellation ? Messages.CannotCancelReceiptWithNonDSLines : Messages.CannotCorrectDropShipReceiptWithNonDSLines, receipt.ReceiptNbr);

			base_ThrowIfNotAppropriateLineTypeExist(receipt, isCancellation);
		}


		/// Overrides <seealso cref="Correction.LinkReversalInventoryDocument(POReceipt)"/>
		[PXOverride]
		public void LinkReversalInventoryDocument(POReceipt receipt,
			Action<POReceipt> base_LinkReversalInventoryDocument)
		{
			if (receipt.POType == POOrderType.DropShip)
			{
				INTran reverseTran =
					SelectFrom<INTran>.
					Where<
						INTran.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
						And<INTran.pOReceiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>.
						And<INTran.tranType.IsIn<INTranType.creditMemo, INTranType.return_>>>.
					View.ReadOnly.SelectSingleBound(Base, new[] { receipt });
				if (reverseTran != null)
				{
					receipt.ReversalInvtDocType = reverseTran.DocType;
					receipt.ReversalInvtRefNbr = reverseTran.RefNbr;
				}
			}
			else
			{
				base_LinkReversalInventoryDocument(receipt);
			}
		}


		/// Overrides <seealso cref="Correction.ReleaseCancellingInventoryDocument(POReceipt)"/>
		[PXOverride]
		public void ReleaseCancellingInventoryDocument(POReceipt receipt,
			Action<POReceipt> base_ReleaseCancellingInventoryDocument)
		{
			if (receipt.POType == POOrderType.DropShip)
			{
				Base.Save.Press();
				var reversalINIssue = PostReversalInventoryDocumentForDropship(receipt, isCancelation: true);
				if (reversalINIssue != null)
				{
					Base.ReleaseINDocuments(new List<INRegister>() { reversalINIssue }, Messages.INDocumentFailedToReleaseDuringPOReceiptReleaseInTransaction);
				}
			}
			else
			{
				base_ReleaseCancellingInventoryDocument(receipt);
			}
		}

		/// Overrides <seealso cref="Correction.ReleaseCorrectingInventoryDocument(POReceipt, INRegister, DocumentList{INRegister}, List{INRegister})"/>
		[PXOverride]
		public void ReleaseCorrectingInventoryDocument(POReceipt receipt, INRegister inRegister, DocumentList<INRegister> aINCreated, List<INRegister> forReleaseIN,
			Action<POReceipt, INRegister, DocumentList<INRegister>, List<INRegister>> base_ReleaseCorrectingInventoryDocument)
		{
			if (receipt.POType == POOrderType.DropShip)
			{
				var reversalINIssue = PostReversalInventoryDocumentForDropship(receipt, isCancelation: false);
				if (reversalINIssue != null)
				{
					aINCreated.Add(reversalINIssue);
					Base.ReleaseINDocuments(new List<INRegister>() { reversalINIssue },
						Messages.INDocumentFailedToReleaseDuringPOReceiptReleaseInTransaction);
				}
			}
			else
			{
				base_ReleaseCorrectingInventoryDocument(receipt, inRegister, aINCreated, forReleaseIN);
			}
		}

		private INRegister PostReversalInventoryDocumentForDropship(POReceipt receipt, bool isCancelation)
		{
			var soOrderShipments =
				SelectFrom<SOOrderShipment>.
				InnerJoin<SOOrder>.On<SOOrderShipment.FK.Order>.
				LeftJoin<INRegister>.On<SOOrderShipment.FK.INRegister>.
				Where<
					SOOrderShipment.shipmentNbr.IsEqual<POReceipt.receiptNbr.AsOptional>.
					And<SOOrderShipment.shipmentType.IsEqual<SOShipmentType.dropShip>>>.
				View.ReadOnly.SelectMultiBound(Base, null, isCancelation ? receipt.ReceiptNbr : receipt.OrigReceiptNbr);

			var context = GetInvoicePostingContext();
			DocumentList<INRegister> inventoryDocs = new(context.IssueEntry);
			foreach (PXResult<SOOrderShipment, SOOrder, INRegister> soOrderShipment in soOrderShipments)
			{
				var (orderShipment, _, inDoc) = soOrderShipment;

				if (orderShipment.InvoiceNbr != null)
				{
					throw new PXException(Messages.CannotCorrectReceiptWithInvoice, receipt.OrigReceiptNbr, orderShipment.InvoiceNbr, orderShipment.OrderNbr);
				}

				if (inDoc?.Released == false)
				{
					throw new PXException(isCancelation ? Messages.CannotCancelReceiptWithUnreleasedIssue : Messages.OriginalIssueIsNotReleased, receipt.ReceiptNbr, inDoc.RefNbr);
				}

				context.GetClearPOReceiptEntry().PostReceipt(new PostReceiptArgs(context.IssueEntry, soOrderShipment, soOrderShipment, new ARInvoice() { DocDate = inDoc.TranDate, FinPeriodID = inDoc.FinPeriodID }, inventoryDocs, receipt, true));
			}

			return inventoryDocs.FirstOrDefault();
		}

		protected virtual SO.Services.InvoicePostingContext GetInvoicePostingContext() => new(FinPeriodUtils);
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;

using PX.Objects.AP;
using PX.Objects.CM.Extensions;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.Extensions.MultiCurrency;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.IN.Exceptions;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;

using PX.Objects.SO;
using PX.Objects.BQLConstants;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class Correction : PXGraphExtension<POReceiptLineSplittingExtension, UpdatePOOnRelease, POReceiptEntry.MultiCurrency, POReceiptEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.inventory>() || PXAccess.FeatureInstalled<FeaturesSet.pOReceiptsWithoutInventory>();

		public static bool HideCorrectionUI
			=> PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>() || PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

		[PXCopyPasteHiddenView]
		public PXSelect<Reverse.POReceiptLineSplit,
			Where<Reverse.POReceiptLineSplit.FK.ReceiptLine.SameAsCurrent>>
			ReverseSplits;

		#region Actions

		public PXAction<POReceipt> correctReceipt;
		[PXUIField(DisplayName = "Correct Receipt", MapEnableRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true)]
		protected virtual IEnumerable CorrectReceipt(PXAdapter adapter)
		{
			if (Base.Document.Current == null)
			{
				return adapter.Get();
			}

			Base.Save.Press();

			EnsureCanCorrect(Base.Document.Current);
			CreateCorrectionReceiptAndRedirect(Base.Document.Current);

			return adapter.Get();
		}

		public PXAction<POReceipt> cancelReceipt;
		[PXUIField(DisplayName = Messages.CancelReceipt, MapEnableRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true)]
		protected virtual IEnumerable CancelReceipt(PXAdapter adapter)
		{
			if (Base.Document.Current == null)
			{
				return adapter.Get();
			}

			Base.Save.Press();

			EnsureCanCorrect(Base.Document.Current, true);

			if (Base.Document.Ask(Messages.CancelReceipt, GetCancelReceiptMessage(), MessageButtons.YesNo) == WebDialogResult.Yes)
			{
				var receipt = Base.Document.Current;
				PXLongOperation.StartOperation(this, () =>
				{
					var graph = PXGraph.CreateInstance<POReceiptEntry>();
					var graphExt = graph.FindImplementation<Correction>();
					graphExt.CancelReceiptInternal(receipt);
				});
			}

			return adapter.Get();
		}

		protected virtual string GetCancelReceiptMessage()
		{
			return Messages.ReceiptCancellationPopupForNormals;
		}

		public PXAction<POReceipt> resetCorrectionLine;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = Web.UI.Sprite.Main.Cancel, ImageSet = Web.UI.Sprite.AliasMain, CommitChanges = true, DisplayOnMainToolbar = false)]
		public virtual IEnumerable ResetCorrectionLine(PXAdapter adapter)
		{
			if (Base.transactions.Current?.IsAdjusted != true) return adapter.Get();
			POReceiptLine correctionLine = Base.transactions.Current;
			POReceiptLine origLine = GetOrigPOReceiptLine(correctionLine);

			correctionLine = FillReceiptLineWithOrigLineValues(correctionLine, origLine, Base);

			CurrencyInfo origCurrencyInfo = Base.MultiCurrencyExt.GetCurrencyInfo(origLine.CuryInfoID);
			CurrencyInfo currencyInfo = Base.MultiCurrencyExt.GetCurrencyInfo(correctionLine.CuryInfoID);
			if (correctionLine.ReceiptDate == origLine.ReceiptDate && origCurrencyInfo.SampleCuryRate == currencyInfo.SampleCuryRate && origCurrencyInfo.SampleRecipRate == currencyInfo.SampleRecipRate)
			{
				ResetCorrectionLineWithSameCury(correctionLine);
				}
			else if (origCurrencyInfo.CuryRate != currencyInfo.CuryRate)
			{
				correctionLine.CuryTranUnitCost = origLine.CuryTranUnitCost;
				if (origLine.CuryTranUnitCost != null)
				{
					correctionLine.TranUnitCost = currencyInfo.CuryConvBase(correctionLine.CuryTranUnitCost ?? 0m, POReceiptLine.tranUnitCost.Precision);
				}
				else
				{
					correctionLine.TranUnitCost = null;
				}
			}
			correctionLine = Base.transactions.Update(correctionLine);
			Base.UpdatePOLineCompleteFlag(correctionLine, false, null);
			correctionLine = Base.transactions.Update(correctionLine);
			return adapter.Get();
		}

		protected virtual void ResetCorrectionLineWithSameCury(POReceiptLine correctionLine)
		{
			correctionLine.IsAdjusted = false;
			correctionLine.IsAdjustedIN = false;

			var reverseSplits = ReverseSplits.View.SelectMultiBound(new[] { correctionLine });
			foreach (Reverse.POReceiptLineSplit reverseSplit in reverseSplits)
				ReverseSplits.Delete(reverseSplit);
		}
		#endregion

		#region Create Correction Receipt

		private bool _creatingCorrectionReceipt = false;

		protected IDisposable CreatingCorrectionReceiptScope() => new SimpleScope(
			onOpen: () => _creatingCorrectionReceipt = true,
			onClose: () => _creatingCorrectionReceipt = false);

		protected virtual void CreateCorrectionReceiptAndRedirect(POReceipt origReceipt)
		{
			POReceiptEntry graph = PXGraph.CreateInstance<POReceiptEntry>();
			using (graph.FindImplementation<Correction>().CreatingCorrectionReceiptScope())
			{
				POReceipt correctionReceipt = new();
				correctionReceipt.ReceiptType = origReceipt.ReceiptType;
				correctionReceipt.OrigReceiptNbr = origReceipt.ReceiptNbr;
				correctionReceipt = graph.Document.Insert(correctionReceipt);
				correctionReceipt.VendorID = origReceipt.VendorID;
				correctionReceipt.VendorLocationID = origReceipt.VendorLocationID;
				correctionReceipt.BranchID = origReceipt.BranchID;
				correctionReceipt.FinPeriodID = origReceipt.FinPeriodID;
				correctionReceipt.TranPeriodID = origReceipt.TranPeriodID;
				correctionReceipt.SiteID = origReceipt.SiteID;
				correctionReceipt.WorkgroupID = origReceipt.WorkgroupID;
				correctionReceipt.ProjectID = origReceipt.ProjectID;
				correctionReceipt.POType = origReceipt.POType;
				correctionReceipt.OrigPONbr = origReceipt.OrigPONbr;
				correctionReceipt.ShipToBAccountID = origReceipt.ShipToBAccountID;
				correctionReceipt.ShipToLocationID = origReceipt.ShipToLocationID;
				correctionReceipt.SOOrderNbr = origReceipt.SOOrderNbr;
				correctionReceipt.SOOrderType = origReceipt.SOOrderType;
				correctionReceipt.OwnerID = origReceipt.OwnerID;
				correctionReceipt.WMSSingleOrder = origReceipt.WMSSingleOrder;
				correctionReceipt.ReceiptDate = origReceipt.ReceiptDate;
				correctionReceipt.ReturnInventoryCostMode = origReceipt.ReturnInventoryCostMode;
				correctionReceipt.AutoCreateInvoice = origReceipt.AutoCreateInvoice;
				correctionReceipt.InvoiceNbr = origReceipt.InvoiceNbr;
				correctionReceipt = graph.Document.Update(correctionReceipt);

				if (correctionReceipt.CuryID != origReceipt.CuryID || correctionReceipt.BranchID != origReceipt.BranchID)
				{
					POReceipt correctionReceiptCopy = PXCache<POReceipt>.CreateCopy(correctionReceipt);
					correctionReceiptCopy.CuryID = origReceipt.CuryID;
					correctionReceiptCopy.BranchID = origReceipt.BranchID;
					correctionReceipt = graph.Document.Update(correctionReceiptCopy);
				}

				graph.CopyReceiptCurrencyInfoToReturn(
					Base.GetCurrencyInfo(origReceipt.CuryInfoID),
					graph.GetCurrencyInfo(correctionReceipt.CuryInfoID),
					copyCuryRate: true);

				foreach (POReceiptLine origLine in Base.transactions.Select())
				{
					POReceiptLine correctionLine = graph.transactions.Insert();
					correctionLine = FillReceiptLineWithOrigLineValues(correctionLine, origLine, graph);
				}

				foreach (POOrderReceipt origLink in Base.ReceiptOrders.Select())
				{
					graph.AddPOOrderReceipt(origLink.POType, origLink.PONbr);
				}
			}
			throw new PXRedirectRequiredException(graph, false, string.Empty);
		}

		private POReceiptLine FillReceiptLineWithOrigLineValues(POReceiptLine correctionLine, POReceiptLine origLine, POReceiptEntry graph)
		{
			graph.CopyFromOrigReceiptLine(correctionLine, origLine, true, !origLine.AllowEditUnitCost);
			correctionLine.OrigPlanType = origLine.OrigPlanType;
			correctionLine = graph.transactions.Update(correctionLine);
			correctionLine.POAccrualRefNoteID = origLine.POAccrualRefNoteID;
			correctionLine.POAccrualType = origLine.POAccrualType;
			correctionLine.POAccrualLineNbr = origLine.POAccrualLineNbr;
			correctionLine.ReceiptQty = origLine.ReceiptQty;
			correctionLine.BaseReceiptQty = origLine.BaseReceiptQty;
			correctionLine.BaseOrigQty = origLine.BaseReceiptQty;
			correctionLine.BaseReturnedQty = origLine.BaseReturnedQty;
			correctionLine.IntercompanyShipmentLineNbr = origLine.IntercompanyShipmentLineNbr;
			correctionLine.LotSerialNbrRequiredForDropship = origLine.LotSerialNbrRequiredForDropship;
			graph.PopulateReturnedQty(correctionLine);
			correctionLine = graph.transactions.Update(correctionLine);

			decimal? receiptQty = correctionLine.ReceiptQty;
			List<POReceiptLineSplit> correctionSplits = graph.splits.View.SelectMultiBound(new[] { correctionLine })
				.AsEnumerable().RowCast<POReceiptLineSplit>().ToList();
			int splitIndex = 0;
			foreach (POReceiptLineSplit origSplit in Base.splits.View.SelectMultiBound(new[] { origLine }))
			{
				POReceiptLineSplit correctionSplit;
				if (correctionSplits.Count > splitIndex)
				{
					correctionSplit = correctionSplits[splitIndex++];
				}
				else
				{
					correctionSplit = graph.splits.Insert();
				}
				correctionSplit.ReceiptType = correctionLine.ReceiptType;
				correctionSplit.LineNbr = correctionLine.LineNbr;
				correctionSplit.PONbr = origSplit.PONbr;
				correctionSplit.LineType = origSplit.LineType;
				correctionSplit.InvtMult = origSplit.InvtMult;
				correctionSplit.InventoryID = origSplit.InventoryID;
				correctionSplit.SiteID = origSplit.SiteID;
				correctionSplit.LocationID = origSplit.LocationID;
				correctionSplit.SubItemID = origSplit.SubItemID;
				correctionSplit.LotSerialNbr = origSplit.LotSerialNbr;
				correctionSplit.ExpireDate = origSplit.ExpireDate;
				correctionSplit.UOM = origSplit.UOM;
				correctionSplit.BaseQty = origSplit.BaseQty;
				correctionSplit.Qty = origSplit.Qty;
				correctionSplit.ProjectID = origSplit.ProjectID;
				correctionSplit.TaskID = origSplit.TaskID;
				correctionSplit = graph.splits.Update(correctionSplit);
			}
			for(;splitIndex < correctionSplits.Count; splitIndex++)
			{
				graph.splits.Delete(correctionSplits[splitIndex]);
			}
			correctionLine.ReceiptQty = receiptQty;
			correctionLine = graph.transactions.Update(correctionLine);
			if(correctionLine.CuryTranUnitCost == 0 && correctionLine.IsKit == true && correctionLine.IsStockItem == false)
			{
				correctionLine.CuryTranUnitCost = null;
				correctionLine = graph.transactions.Update(correctionLine);
			}
			return correctionLine;
		}

		#endregion

		#region Cancel Receipt

		protected virtual POReceipt ActualizeAndValidatePOReceiptForCancelReceipt(POReceipt aDoc)
		{
			Base.Document.Current = Base.Document.Search<POReceipt.receiptNbr>(aDoc.ReceiptNbr, aDoc.ReceiptType);
			if (PX.SM.WorkflowAction.HasWorkflowActionEnabled(Base, nameof(cancelReceipt), Base.Document.Current) == false)
			{
				throw new PXInvalidOperationException(Messages.ActionNotAvailableInCurrentState,
					cancelReceipt.GetCaption(), Base.Document.Cache.GetRowDescription(Base.Document.Current));
			}
			return Base.Document.Current;
		}

		protected virtual void CancelReceiptInternal(POReceipt receipt)
		{
			receipt = ActualizeAndValidatePOReceiptForCancelReceipt(receipt);

			var receiptLines =
				SelectFrom<POReceiptLine>.
					LeftJoin<POLine>.On<POReceiptLine.FK.OrderLine>.
				Where<POReceiptLine.FK.Receipt.SameAsCurrent>.
				View.SelectMultiBound(Base, new[] { receipt });

			foreach (PXResult<POReceiptLine, POLine> res in receiptLines)
			{
				POReceiptLine line = res;
				POLine poLine = res;
				line.CanceledWithoutCorrection = true;
				line = Base.transactions.Update(line);
				if (poLine.OrderNbr != null)
				{
					poLine = (POLine)Base.poline.Cache.Locate(poLine) ?? poLine;

					if (line.ReceiptQty != 0)
					{
						decimal delta = line.ReceiptQty ?? Decimal.Zero;
						if (line.InventoryID != null && !String.IsNullOrEmpty(line.UOM) && !String.IsNullOrEmpty(poLine.UOM) && !string.Equals(line.UOM, poLine.UOM, StringComparison.OrdinalIgnoreCase))
						{
							delta = INUnitAttribute.ConvertFromBase(Base.Caches[typeof(POReceiptLine)], line.InventoryID, poLine.UOM, line.BaseReceiptQty.Value, INPrecision.QUANTITY);
						}
						poLine.CompletedQty -= delta * line.InvtMult;

						decimal qtyTreshold = poLine.OrderQty.Value * poLine.RcptQtyThreshold.Value / 100.0m;
						if (poLine.ReceivedQty.Value < qtyTreshold && poLine.AllowComplete == true)
						{
							poLine.AllowComplete = poLine.Completed = poLine.Closed = false;
						}

						poLine = Base.poline.Update(poLine);
					}
				}

				POAccrualStatus accrualStatus = POAccrualStatus.PK.Find(Base, line.POAccrualRefNoteID,
									line.POAccrualLineNbr, line.POAccrualType, PKFindOptions.IncludeDirty);
				if (accrualStatus != null)
				{
					bool nulloutReceivedQty = accrualStatus.ReceivedQty == null || !accrualStatus.ReceivedUOM.IsIn(null, line.UOM);
					SubtractReceiptLineFromPOAccrualStatus(line, accrualStatus, nulloutReceivedQty,
							isDSReceipt: receipt.POType == POOrderType.DropShip, isCancelation: true);
					accrualStatus = Base2.poAccrualUpdate.Update(accrualStatus);
				}

				ReverseAccrualDetail(line, isCancelation: true);

				OnAfterCancelReceiptLine(receipt, line, poLine);
			}

			using (var ts = new PXTransactionScope())
			{
				POReceipt.Events.Select(ev => ev.ReceiptCanceled).FireOn(Base, receipt);

				ReleaseCancellingInventoryDocument(receipt);

				ts.Complete();
					}
				}

		protected virtual void OnAfterCancelReceiptLine(POReceipt receipt, POReceiptLine line, POLine poLine)
				{
		}

		protected virtual void ReleaseCancellingInventoryDocument(POReceipt receipt)
		{
			INRegister unreleasedINDoc = SelectFrom<INRegister>.
						Where<INRegister.refNbr.IsEqual<POReceipt.invtRefNbr.FromCurrent>.
						And<INRegister.docType.IsEqual<POReceipt.invtDocType.FromCurrent>>.
						And<INRegister.released.IsEqual<False>>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });
			if (unreleasedINDoc != null)
			{
				RemoveUnreleasedINReceipt(receipt, unreleasedINDoc);
				receipt.InvtDocType = null;
				receipt.InvtRefNbr = null;
				Base.Document.Update(receipt);
				Base.Save.Press();
			}
			else
			{
				var inRegisterEntry = Lazy.By(() => Base.ReleaseContextExt.GetCleanINRegisterEntryWithInsertedHeader(receipt, isCancellation: true));
				AddReversalLinesToInventory(inRegisterEntry, isCancellation: true);
				Base.Save.Press();
				if (inRegisterEntry.IsValueCreated)
				{
					INRegister inRegister = inRegisterEntry.Value.INRegisterDataMember.Current;
					inRegisterEntry.Value.Save.Press();
					Base.ReleaseINDocuments(new List<INRegister>() { inRegister }, Messages.INDocumentFailedToReleaseDuringPOReceiptReleaseInTransaction);
				}
			}
		}

		protected virtual bool RemoveUnreleasedINReceipt(POReceipt receipt, INRegister inDocument)
		{
			if(inDocument.DocType != INDocType.Receipt)
			{
				throw new PXInvalidOperationException();
			}

			foreach (POReceiptLine line in SelectFrom<POReceiptLine>.Where<POReceiptLine.FK.Receipt.SameAsCurrent.And<POReceiptLine.baseReceiptQty.IsNotEqual<decimal0>>>.View.SelectMultiBound(Base, new[] { receipt }))
			{
				POAccrualStatus accrualStatus = POAccrualStatus.PK.Find(Base, line.POAccrualRefNoteID,
									line.POAccrualLineNbr, line.POAccrualType, PKFindOptions.IncludeDirty);
				accrualStatus.UnreleasedReceiptCntr--;
				Base2.poAccrualUpdate.Update(accrualStatus);

				if (line.LineType.IsNotIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
					continue;

				POLine poLine = Base.GetReferencedPOLine(line.POType, line.PONbr, line.POLineNbr);
				var soSplitsForPOLine =  SelectFrom<SOLineSplit>.
								Where<SOLineSplit.baseQty.IsNotEqual<decimal0>.
									And<SOLineSplit.pOType.IsEqual<POLine.orderType.FromCurrent>>.
									And<SOLineSplit.pONbr.IsEqual<POLine.orderNbr.FromCurrent>>.
									And<SOLineSplit.pOLineNbr.IsEqual<POLine.lineNbr.FromCurrent>>>.
								View.SelectMultiBound(Base, new object[] { poLine, line })
								.AsEnumerable().RowCast<SOLineSplit>().ToList();

				foreach (SOLineSplit soSplitForPOLine in soSplitsForPOLine)
				{
					if (poLine.PlanID < 0 && line.LineType == POLineType.GoodsForSalesOrder)
					{
						INItemPlan demandPlan = INItemPlan.PK.Find(Base, soSplitForPOLine.PlanID, PKFindOptions.IncludeDirty);
						demandPlan.SupplyPlanID = poLine.PlanID;
						Base.Caches<INItemPlan>().Update(demandPlan);
					}
					else if (line.LineType == POLineType.NonStockForSalesOrder)
					{
						var childSOSplits = 
						SelectFrom<SOLineSplit>.
							Where<SOLineSplit.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>.
								And<SOLineSplit.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.FromCurrent>>.
								And<POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault.IsNull.
									Or<POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault.IsEqual<EmptyString>>.
									Or<SOLineSplit.lotSerialNbr.IsNull>.
									Or<SOLineSplit.lotSerialNbr.IsEqual<EmptyString>>.
									Or<SOLineSplit.lotSerialNbr.IsEqual<POReceiptLineSplit.lotSerialNbr.AsOptional.NoDefault>>>.
								And<SOLineSplit.orderType.IsEqual<SOLineSplit.orderType.FromCurrent>>.
								And<SOLineSplit.orderNbr.IsEqual<SOLineSplit.orderNbr.FromCurrent>>.
								And<SOLineSplit.lineNbr.IsEqual<SOLineSplit.lineNbr.FromCurrent>>.
								And<SOLineSplit.parentSplitLineNbr.IsEqual<SOLineSplit.splitLineNbr.FromCurrent>>>.
							OrderBy<SOLineSplit.lotSerialNbr.Desc>
						.View.SelectMultiBound(Base, new object[] { line, soSplitForPOLine }, new[] { poLine.LotSerialNbr, poLine.LotSerialNbr, poLine.LotSerialNbr })
						.AsEnumerable().RowCast<SOLineSplit>().ToList();

						foreach (var childSplit in childSOSplits)
						{
							INItemPlan plan = SelectFrom<INItemPlan>.
								Where<INItemPlan.planID.IsEqual<SOLineSplit.planID.FromCurrent>>.
								View.SelectSingleBound(Base, new object[] { childSplit });

							if (plan == null || plan.PlanType.IsNotIn(INPlanConstants.Plan61, INPlanConstants.Plan60))
								continue;

							decimal returnQty = line.BaseReceiptQty ?? 0;
							SO2POSync purchaseSupplyExt = Base.FindImplementation<SO2POSync>();
							returnQty = purchaseSupplyExt.SplitAllocation(childSplit, plan, returnQty);
							if (soSplitForPOLine.PONbr == poLine.OrderNbr && soSplitForPOLine.POType == poLine.OrderType
								&& soSplitForPOLine.POLineNbr == poLine.LineNbr)
							{
								soSplitForPOLine.POCompleted = poLine.Completed;
							}
							purchaseSupplyExt.UpdateParent(soSplitForPOLine, poLine, returnQty);
						}
					}

					var preAllocatedPlans = SelectFrom<INItemPlan>.
												  InnerJoin<INTranSplit>.On<INTranSplit.planID.IsEqual<INItemPlan.supplyPlanID>>.
												  InnerJoin<INTran>.On<INTranSplit.FK.Tran>.
												  Where<INTran.refNbr.IsEqual<POReceipt.invtRefNbr.FromCurrent>.
													  And<INTran.docType.IsEqual<POReceipt.invtDocType.FromCurrent>>.
													  And<INItemPlan.demandPlanID.IsEqual<SOLineSplit.planID.FromCurrent>>.
													  And<INTran.FK.POReceiptLine.SameAsCurrent>>
												 .View.SelectMultiBound(Base, new object[] { receipt, soSplitForPOLine, line });
					foreach(INItemPlan preAllocatedPlan in preAllocatedPlans)
					{
						Base.Caches<INItemPlan>().Delete(preAllocatedPlan);
					}
				}
			}

			INReceiptEntry iNReceiptEntry = PXGraph.CreateInstance<INReceiptEntry>();
			iNReceiptEntry.INRegisterDataMember.Current = iNReceiptEntry.INRegisterDataMember.Search<INRegister.refNbr>(inDocument.RefNbr);
			if (iNReceiptEntry.INRegisterDataMember.Current.Released == true)
			{
				var keys = Base.Document.Cache.Keys.Select(f => Base.Document.Cache.GetValue(receipt, f)).ToArray();
				throw new PXLockViolationException(typeof(POReceipt), PXDBOperation.Update, keys);
			}

			iNReceiptEntry.INRegisterDataMember.Cache.AllowDelete = true;
			iNReceiptEntry.Delete.Press();

			return true;
		}
		#endregion

		#region Validations

		protected virtual void EnsureCanCorrect(POReceipt receipt, bool isCancellation = false)
		{
			if (!ReceiptTypeAndStatusAllowCorrection(receipt))
			{
				throw new PXInvalidOperationException();
			}

			if (!isCancellation)
			{
				ThrowIfINReceiptNotReleased(receipt);
			}
			ThrowIfNotAppropriateLineTypeExist(receipt, isCancellation);

			ThrowIfReceiptHasAPDoc(receipt, isCancellation);
			ThrowIfReceiptIsReferencedInLandedCost(receipt, isCancellation);
			ThrowIfReceiptIsReturnedOrHasUnreleasedReturn(receipt, isCancellation);
			ThrowIfReceiptIsBeingPutAway(receipt, isCancellation);
			ThrowIfReceiptWithReversedAPBillHasNotReleasedINAdjustments(receipt);
		}

		protected virtual void EnsureCanCorrectByOriginalReceipt(POReceipt correctionReceipt, POReceipt originalReceipt, bool useMessageForSave = false)
		{
			ThrowIfReceiptHasAPDoc(originalReceipt, useMessageForSave: useMessageForSave);
			ThrowIfReceiptIsReferencedInLandedCost(originalReceipt, useMessageForSave: useMessageForSave);
			ThrowIfReceiptIsReturnedOrHasUnreleasedReturn(originalReceipt, useMessageForSave: useMessageForSave);
			ThrowIfReceiptIsBeingPutAway(originalReceipt, useMessageForSave: useMessageForSave);
		}

		private bool ReceiptTypeAndStatusAllowCorrection(POReceipt receipt)
		{
			return receipt.ReceiptType == POReceiptType.POReceipt && receipt.Released == true && receipt.Canceled == false
				&& receipt.IsUnderCorrection == false;
		}

		private void ThrowIfINReceiptNotReleased(POReceipt receipt)
		{
			if (!string.IsNullOrEmpty(receipt.InvtRefNbr) && !string.IsNullOrEmpty(receipt.InvtDocType))
			{
				var inReceipt = INRegister.PK.Find(Base, receipt.InvtDocType, receipt.InvtRefNbr);
				if (inReceipt?.Released == false)
				{
					throw new PXException(Messages.CannotCorrectWithUnreleasedINReceipt, inReceipt.RefNbr);
				}
			}
		}

		private void ThrowIfReceiptHasAPDoc(POReceipt receipt, bool isCancellation = false, bool useMessageForSave = false)
		{
			POReceiptLine billedLine =
				SelectFrom<POReceiptLine>.
				Where<POReceiptLine.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceiptLine.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>.
					And<POReceiptLine.unbilledQty.IsNotEqual<POReceiptLine.receiptQty>>>
				.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });
			if (billedLine != null)
			{
				ThrowException(billedLine);
			}

			POReceiptLine lineWithUnreleasedAPTran =
				SelectFrom<POReceiptLine>.
				InnerJoin<APTran>.
					On<APTran.pOAccrualType.IsEqual<POReceiptLine.pOAccrualType>.
						And<APTran.pOAccrualRefNoteID.IsEqual<POReceiptLine.pOAccrualRefNoteID>>.
						And<APTran.pOAccrualLineNbr.IsEqual<POReceiptLine.pOAccrualLineNbr>>>.
				Where<POReceiptLine.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceiptLine.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>.
					And<APTran.released.IsEqual<False>>>>
				.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });

			if (lineWithUnreleasedAPTran != null)
			{
				ThrowException(lineWithUnreleasedAPTran);
			}

			void ThrowException(POReceiptLine line)
			{
				bool isReceiptAccrual = line.POAccrualType == POAccrualType.Receipt;
				if (useMessageForSave)
				{
					throw new PXException(
						isReceiptAccrual
							? Messages.CannotSaveCorrectionWithBill
							: Messages.CannotSaveCorrectionWithBilledPOOrder,
						isReceiptAccrual ? line.ReceiptNbr : line.PONbr);
				}

				if (isCancellation)
				{
					throw new PXException(
						isReceiptAccrual
							? Messages.CannotCancelBilledReceipt
							: Messages.CannotCancelReceiptWithBilledPOOrder, line.ReceiptNbr, line.PONbr);
				}

				throw new PXException(
					isReceiptAccrual
						? Messages.CannotCorrectBilledReceipt
						: Messages.CannotCorrectReceiptWithBilledPOOrder, line.ReceiptNbr, line.PONbr);
			}
		}

		private void ThrowIfReceiptIsReferencedInLandedCost(POReceipt receipt, bool isCancellation = false, bool useMessageForSave = false)
		{
			POLandedCostReceiptLine landedCostReference =
				SelectFrom<POLandedCostReceiptLine>.
				InnerJoin<POReceipt>.
					On<POLandedCostReceiptLine.FK.Receipt>.
				Where<POReceipt.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceipt.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>>
				.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });

			if (landedCostReference != null)
			{
				throw new PXException(
					isCancellation
						? Messages.CannotCancelReceiptReferencedInLandedCost
						: useMessageForSave ? Messages.CannotSaveCorrectionWithLandedCost : Messages.CannotCorrectReceiptReferencedInLandedCost,
					landedCostReference.POReceiptNbr, landedCostReference.RefNbr);
			}
		}

		private void ThrowIfReceiptIsReturnedOrHasUnreleasedReturn(POReceipt receipt, bool isCancelation = false, bool useMessageForSave = false)
		{
			POReceiptLine returnLine =
				SelectFrom<POReceiptLine>.
				InnerJoin<POReceiptLine2>.
					On<POReceiptLine.origReceiptNbr.IsEqual<POReceiptLine2.receiptNbr>.
						And<POReceiptLine.origReceiptType.IsEqual<POReceiptLine2.receiptType>>.
						And<POReceiptLine.origReceiptLineNbr.IsEqual<POReceiptLine2.lineNbr>>>.
				Where<POReceiptLine2.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceiptLine2.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>.
					And<POReceiptLine.receiptType.IsEqual<POReceiptType.poreturn>>.
					And<POReceiptLine.released.IsEqual<False>>>
			.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });

			if (returnLine != null)
			{
				if (useMessageForSave)
				{
					throw new PXException(Messages.CannotSaveCorrectionWithUnreleasedReturn, returnLine.ReceiptNbr, receipt.ReceiptNbr);
				}

				throw new PXException(isCancelation ? Messages.CannotCancelReceiptWithUnreleasedReturn : Messages.CannotCorrectReceiptWithUnreleasedReturn, receipt.ReceiptNbr, returnLine.ReceiptNbr);
			}

			if (isCancelation == true)
			{
				bool hasReturnedQty = Base.transactions.Select().AsEnumerable().RowCast<POReceiptLine>()
					.Any(line => line.BaseReturnedQty != 0);

				if (hasReturnedQty)
				{
					throw new PXException(Messages.CannotCancelReceiptWillFullOrPartialReturn, receipt.ReceiptNbr);
				}
			}
		}

		protected virtual void ThrowIfNotAppropriateLineTypeExist(POReceipt receipt, bool isCancellation)
		{
			foreach (POReceiptLine line in Base.transactions.Select().AsEnumerable().RowCast<POReceiptLine>())
			{
				if (line.LineType.IsIn(POLineType.GoodsForReplenishment, POLineType.GoodsForProject, POLineType.NonStockForProject))
				{
					throw new PXException(isCancellation ? Messages.CannotCancelWithInappropriateLineTypes : Messages.CannotCorrectWithInappropriateLineTypes, receipt.ReceiptNbr);
				}
				if (line.LineType.IsIn(POLineType.GoodsForServiceOrder, POLineType.NonStockForServiceOrder,
									   POLineType.GoodsForManufacturing, POLineType.NonStockForManufacturing))
				{
					throw new PXException(Messages.CannotCorrectOrCancelManufacturingAndFSLines, receipt.ReceiptNbr);
				}
				if (isCancellation && line.IsKit == true && line.IsStockItem == false)
				{
					throw new PXException(Messages.CannotCorrectOrCancelNonStockKit, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(line));
				}
			}
		}

		private void ThrowIfReceiptIsBeingPutAway(POReceipt receipt, bool isCancelation = false, bool useMessageForSave = false)
		{
			if (receipt.POType == POOrderType.DropShip) return;

			List<INRegister> transfers = Base.RelatedTransfers.View.SelectMultiBound(new[] { receipt }).AsEnumerable().RowCast<INRegister>().ToList();
			if (transfers.Any(transfer => transfer.Released != true))
			{
				throw new PXException(
					isCancelation
						? Messages.CannotCancelReceiptUndergoingPutAway
						: useMessageForSave ? Messages.CannotSaveCorrectionWithUndergoingPutAway : Messages.CannotCorrectReceiptUndergoingPutAway,
					receipt.ReceiptNbr);
			}
			else
			{
				INRegister releasedTransfer = transfers.FirstOrDefault();
				if (releasedTransfer != null)
				{
					throw new PXException(
						Messages.CannotCorrectOrCancelReceiptWithReleasedPutAwayTransfer,
						receipt.ReceiptNbr, releasedTransfer.RefNbr);
				}
			}
		}

		protected virtual void ThrowIfReceiptWithReversedAPBillHasNotReleasedINAdjustments(POReceipt receipt)
		{
			INTran notReleasedAdjustment = SelectFrom<INTran>
				.Where<INTran.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>
					.And<INTran.pOReceiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>
					.And<INTran.docType.IsEqual<INDocType.adjustment>
					.And<INTran.released.IsEqual<False>>>>>
				.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });

			if (notReleasedAdjustment != null)
			{
				POAccrualDetail accrualDetail = SelectFrom<POAccrualDetail>
					.Where<POAccrualDetail.pPVAdjRefNbr.IsEqual<INTran.refNbr.FromCurrent>
						.Or<POAccrualDetail.taxAdjRefNbr.IsEqual<INTran.refNbr.FromCurrent>>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { notReleasedAdjustment });

				throw new PXException(Messages.CannotCorrectOrCancelReceiptWithNotReleasedINAdjustments, accrualDetail?.APRefNbr, receipt.ReceiptNbr, notReleasedAdjustment.RefNbr);
			}
		}
		#endregion

		#region EventHandlers

		protected virtual void _(Events.RowPersisting<POReceipt> e)
		{
			if (e.Row.Released == true)
			{
				PXDefaultAttribute.SetPersistingCheck<POReceipt.invoiceNbr>(Base.Document.Cache, e.Row, PXPersistingCheck.Nothing);
			}

			if ((e.Operation & PXDBOperation.Command).IsIn(PXDBOperation.Insert, PXDBOperation.Update) && e.Row.OrigReceiptNbr != null)
			{
				if (e.Row.OrderQty == 0)
				{
					throw new PXRowPersistingException(nameof(POReceipt.OrderQty), e.Row.OrderQty,
						Messages.TotalQtyCannotBeZeroInCorrectionReceipt, e.Row.OrigReceiptNbr);
				}
				if (e.Row.POType != POOrderType.DropShip)
				{
					ValidateFinPeriodID(e.Row, isRowPersisting: true);
				}
			}

			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert)
			{
				if (e.Row.OrigReceiptNbr != null)
				{
					var origReceipt = POReceipt.PK.Find(Base, e.Row.ReceiptType, e.Row.OrigReceiptNbr);
					EnsureCanCorrectByOriginalReceipt(e.Row, origReceipt, useMessageForSave: true);
				}
			}
		}

		protected virtual void _(Events.RowPersisting<POReceiptLine> e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert && e.Row.ReceiptType == POReceiptType.POReturn)
			{
				var origReceipt = POReceipt.PK.Find(Base, e.Row.OrigReceiptType, e.Row.OrigReceiptNbr);
				if (origReceipt?.IsUnderCorrection == true || origReceipt?.Canceled == true)
				{
					throw new PXLockViolationException(typeof(POReceipt), PXDBOperation.Insert, new[] { origReceipt.ReceiptType, origReceipt.ReceiptNbr });
				}
			}
					}

		protected virtual void _(Events.RowInserted<POReceipt> e)
		{
			if (e.Row != null && e.Row.OrigReceiptNbr != null)
				POReceipt.Events.Select(ev => ev.CorrectionReceiptCreated).FireOn(Base, e.Row);
		}

		protected virtual void _(Events.RowDeleted<POReceipt> e)
		{
			if (e.Row != null && e.Row.OrigReceiptNbr != null)
				POReceipt.Events.Select(ev => ev.CorrectionReceiptDeleted).FireOn(Base, e.Row);
		}

		protected virtual void _(Events.RowSelecting<POReceipt> e)
		{
			if (e.Row.IsUnderCorrection == true || e.Row.Canceled == true)
			{
				// Acuminator disable once PX1042 DatabaseQueriesInRowSelecting [not needed after AC-201935]
				POReceipt correctionReceipt =
					SelectFrom<POReceipt>.
					Where<POReceipt.origReceiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { e.Row });
				e.Row.CorrectionReceiptNbr = correctionReceipt?.ReceiptNbr;
			}

			if (e.Row.Canceled == true)
					// Acuminator disable once PX1042 DatabaseQueriesInRowSelecting [not needed after AC-201935]
				LinkReversalInventoryDocument(e.Row);
					}

		protected virtual void LinkReversalInventoryDocument(POReceipt receipt)
				{
					INRegister reverseIN =
						SelectFrom<INRegister>.
							LeftJoin<INTran>.On<INTran.FK.INRegister.And<INTran.tranType.IsEqual<INTranType.receipt>>>.
				Where<
					INRegister.isCorrection.IsEqual<True>.
							And<INRegister.docType.IsEqual<INDocType.issue>>.
							And<INRegister.pOReceiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>.
							And<INRegister.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>>.
					And<
						POReceipt.invtRefNbr.FromCurrent.IsNull.
								Or<INRegister.refNbr.IsNotEqual<POReceipt.invtRefNbr.FromCurrent>>>.
					And<INTran.refNbr.IsNull>>.
				View.ReadOnly.SelectSingleBound(Base, new[] { receipt });
					if (reverseIN != null)
					{
				receipt.ReversalInvtDocType = reverseIN.DocType;
				receipt.ReversalInvtRefNbr = reverseIN.RefNbr;
					}
				}

		protected virtual void _(Events.RowSelected<POReceipt> e)
		{
			if (e.Row == null) return;

			if (e.Row.CorrectionReceiptNbr != null && e.Row.Canceled == true)
			{
				e.Cache.RaiseExceptionHandling<POReceipt.receiptType>(e.Row, null,
					new PXSetPropertyException(e.Row, Messages.ReceiptHasBeenCorrected, PXErrorLevel.RowWarning));
			}

			bool showCorrectionFields = e.Row.ReceiptType == POReceiptType.POReceipt && !HideCorrectionUI;
			PXUIFieldAttribute.SetVisible<POReceipt.origReceiptNbr>(e.Cache, e.Row, showCorrectionFields);
			PXUIFieldAttribute.SetVisible<POReceipt.correctionReceiptNbr>(e.Cache, e.Row, showCorrectionFields);
			PXUIFieldAttribute.SetVisible<POReceipt.reversalInvtRefNbr>(e.Cache, e.Row, showCorrectionFields);
			PXUIFieldAttribute.SetVisibility<POReceiptLine.isAdjusted>(Base.transactions.Cache, null, showCorrectionFields ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
			correctReceipt.SetVisible(showCorrectionFields);
			cancelReceipt.SetVisible(showCorrectionFields);
			correctReceipt.SetEnabled(showCorrectionFields);
			cancelReceipt.SetEnabled(showCorrectionFields);

			bool isCorrection = (e.Row.OrigReceiptNbr != null);
			if (isCorrection)
			{
				Base.transactions.AllowInsert = false;
				Base.addPOOrder.SetEnabled(false);
				Base.addPOOrderLine.SetEnabled(false);
				Base.addPOReceiptLine.SetEnabled(false);

				PXUIFieldAttribute.SetEnabled<POReceipt.vendorID>(e.Cache, e.Row, false);
				PXUIFieldAttribute.SetEnabled<POReceipt.vendorLocationID>(e.Cache, e.Row, false);
			}
			bool isReleased = e.Row.Released == true;
			resetCorrectionLine.SetVisible(isCorrection);
			resetCorrectionLine.SetEnabled(isCorrection && !isReleased);

			ItemLotSerial.AccumulatorAttribute.SuppressValidateDuplicatesOnReceipt(Base, isCorrection);
			SiteLotSerial.AccumulatorAttribute.SuppressValidateDuplicatesOnReceipt(Base, isCorrection);
		}

		protected virtual void _(Events.FieldVerifying<POReceiptLine, POReceiptLine.receiptQty> e)
		{
			if (e.NewValue != null && e.Row.ReturnedQty != 0m
				&& !string.IsNullOrEmpty(e.Row?.OrigReceiptNbr)
				&& e.Row.IsCorrection == true
				&& (decimal?)e.NewValue < e.Row.ReturnedQty)
			{
				throw new PXSetPropertyException(e.Row, Messages.CorrectionReceiptQtyCannotBeLessOrigReturn,
					e.Row.ReturnedQty.ToString(), e.Row.OrigReceiptNbr);
			}
		}

		protected virtual void _(Events.FieldVerifying<POReceipt, POReceipt.receiptDate> e)
		{
			if (!_creatingCorrectionReceipt && !string.IsNullOrEmpty(e.Row?.OrigReceiptNbr) && e.NewValue != null)
			{
				POReceipt origReceipt = POReceipt.PK.Find(Base, e.Row.ReceiptType, e.Row.OrigReceiptNbr);
				if (origReceipt.ReceiptDate != (DateTime?) e.NewValue)
				{
					PXResultset<POReceiptLine> nonStockLines =
						SelectFrom<POReceiptLine>.
						Where<POReceiptLine.FK.Receipt.SameAsCurrent.And<POReceiptLine.isStockItem.IsEqual<False>>>
						.View.SelectMultiBound(Base, new[] { e.Row });
					foreach (POReceiptLine line in nonStockLines)
					{
						if (line.IsKit == true)
						{
							throw new PXSetPropertyException(e.Row, Messages.CannotCorrectOrCancelNonStockKit, PXErrorLevel.Error, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(line));
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<POReceipt, POReceipt.finPeriodID> e)
		{
			if (!string.IsNullOrEmpty(e.Row?.OrigReceiptNbr) && !string.IsNullOrEmpty(e.Row.FinPeriodID)
				&& e.Row.POType != POOrderType.DropShip)
			{
				ValidateFinPeriodID(e.Row);
			}
		}

		private void ValidateFinPeriodID(POReceipt receipt, bool isRowPersisting = false)
		{
			POReceipt origReceipt = POReceipt.PK.Find(Base, receipt.ReceiptType, receipt.OrigReceiptNbr);
			if (origReceipt.FinPeriodID != receipt.FinPeriodID)
			{
				PXCache cache = Base.Caches<POReceipt>();
				PXSetPropertyException ex = new PXSetPropertyException(receipt, Messages.CannotChangePostPeriodInCorrectionReceipt,
						PXErrorLevel.Error, cache.GetValueExt<POReceipt.finPeriodID>(origReceipt), receipt.OrigReceiptNbr);
				if (cache.RaiseExceptionHandling<POReceipt.finPeriodID>(receipt, FinPeriodIDFormattingAttribute.FormatForDisplay(receipt.FinPeriodID), ex)
				   && isRowPersisting)
				{
					throw new PXRowPersistingException(nameof(POReceipt.FinPeriodID),
						FinPeriodIDFormattingAttribute.FormatForDisplay(receipt.FinPeriodID),
						Messages.CannotChangePostPeriodInCorrectionReceipt, cache.GetValueExt<POReceipt.finPeriodID>(origReceipt), receipt.OrigReceiptNbr);
				}
			}
		}

		protected virtual void _(Events.RowDeleting<POReceiptLine> e)
		{
			if (e.Row?.OrigReceiptNbr == null || Base.Document.Current?.OrigReceiptNbr == null)
			{
				return;
			}

			PXEntryStatus receiptStatus = Base.Document.Cache.GetStatus(Base.Document.Current);
			if (receiptStatus.IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
			{
				throw new PXSetPropertyException(e.Row, Messages.RemovingLineFromOrigReceiptIsNotAllowed, e.Row.OrigReceiptNbr);
			}
		}

		protected virtual void _(Events.RowSelected<POReceiptLine> e)
		{
			if (e.Row == null || Base.Document.Current?.OrigReceiptNbr == null)
			{
				return;
			}

			if (e.Row.IsStockItem == false && e.Row.IsKit == true)
			{
				if (e.Row.IsAdjustedIN == true)
				{
					e.Cache.RaiseExceptionHandling<POReceiptLine.isAdjusted>(e.Row, null,
						new PXSetPropertyException(e.Row, Messages.CannotCorrectOrCancelNonStockKit, PXErrorLevel.RowError, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(e.Row)));
				}
				else
				{
					Base.transactions.Cache.RaiseExceptionHandling<POReceiptLine.isAdjusted>(e.Row, null, null);
				}
			}

			if (e.Row.OrigReceiptNbr != null)
			{
				PXUIFieldAttribute.SetEnabled<POReceiptLine.projectID>(e.Cache, e.Row, false);
				PXUIFieldAttribute.SetEnabled<POReceiptLine.taskID>(e.Cache, e.Row, false);
				PXUIFieldAttribute.SetEnabled<POReceiptLine.costCodeID>(e.Cache, e.Row, false);
				PXUIFieldAttribute.SetEnabled<POReceiptLine.allowOpen>(e.Cache, e.Row, false);
			}
		}

		protected virtual void _(Events.RowUpdated<POReceipt> e)
		{
			if (e.Row.OrigReceiptNbr != null && !e.Cache.ObjectsEqual<POReceipt.receiptDate>(e.Row, e.OldRow))
			{
				foreach (POReceiptLine line in Base.transactions.View.SelectMultiBound(new[] { e.Row }))
				{
					var copy = PXCache<POReceiptLine>.CreateCopy(line);
					copy.ReceiptDate = e.Row.ReceiptDate;
					Base.transactions.Update(copy);
				}
			}
		}

		private void OnReceiptLineINAdjusted<Field>(POReceiptLine row, object oldValue, object newValue = null)
			where Field : IBqlField
		{
			if (row.IsCorrection != true || _creatingCorrectionReceipt) return;

			bool raiseRowUpdated = newValue != null;

			newValue ??= Base.transactions.Cache.GetValue<Field>(row);
			if (oldValue == null && newValue == null) return;

			if (oldValue == null || newValue == null || !oldValue.Equals(newValue))
			{
				var rowCopy = raiseRowUpdated ? PXCache<POReceiptLine>.CreateCopy(row) : null;
				bool rowChanged = false;
				if (row.IsAdjusted != true)
				{
					Base.transactions.Cache.SetValueExt<POReceiptLine.isAdjusted>(row, true);
					rowChanged = true;
				}
				if (row.IsAdjustedIN != true)
				{
					Base.transactions.Cache.SetValueExt<POReceiptLine.isAdjustedIN>(row, true);
					rowChanged = true;
				}
				if (raiseRowUpdated && rowChanged)
				{
					Base.transactions.Cache.MarkUpdated(row);
					Base.transactions.Cache.RaiseRowUpdated(row, rowCopy);
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.siteID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.siteID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.locationID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.locationID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.receiptQty> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.receiptQty>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.uOM> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.uOM>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.curyUnitCost> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.curyUnitCost>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.curyExtCost> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.curyExtCost>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.lotSerialNbr> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.lotSerialNbr>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.expireDate> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.expireDate>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.receiptDate> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.receiptDate>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.curyTranCost> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.curyTranCost>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.pOAccrualAcctID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.pOAccrualAcctID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.pOAccrualSubID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.pOAccrualSubID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.expenseAcctID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.expenseAcctID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.expenseSubID> e)
		{
			OnReceiptLineINAdjusted<POReceiptLine.expenseSubID>(e.Row, e.OldValue);
		}

		protected virtual void _(Events.FieldUpdating<POReceiptLine, POReceiptLine.tranCost> e)
		{
			// subscription to FieldUpdating is justified by the fact that only FieldUpdating event is raised by MultiCurrency
			/// <see cref="Extensions.MultiCurrency.CuryField.RecalculateFieldBaseValue"/>
			OnReceiptLineINAdjusted<POReceiptLine.tranCost>(e.Row, e.OldValue, e.NewValue);
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.tranDesc> e)
		{
			if (e.Row.IsCorrection != true || _creatingCorrectionReceipt) return;

			if (e.Row.IsAdjusted == false && (string)e.NewValue != (string)e.OldValue)
			{
				if (e.Row.IsAdjusted != true)
				{
					Base.transactions.Cache.SetValueExt<POReceiptLine.isAdjusted>(e.Row, true);
				}
			}
		}

		protected virtual void _(Events.RowUpdated<POReceiptLine> e)
		{
			if (e.Row.IsCorrection != true || _creatingCorrectionReceipt) return;

			bool isAdjustedINChanged = !e.Cache.ObjectsEqual<POReceiptLine.isAdjustedIN>(e.Row, e.OldRow);
			if (isAdjustedINChanged)
			{
				if (e.Row.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder))
				{
					var supplyPlanExtension = Base.FindImplementation<ItemPlan<POReceiptEntry, POOrder, POLine>>();
					POLine poLine = Base.GetReferencedPOLine(e.Row.POType, e.Row.PONbr, e.Row.POLineNbr);
					Base.poline.Cache.MarkUpdated(poLine);
					supplyPlanExtension.RaiseRowUpdated(poLine);
				}
				if (e.Row.IsAdjustedIN == true)
				{
					GenerateReverseSplits(e.Row);
				}
				GeneratePlansForAdjustedLine(e.Row);
			}
		}

		protected virtual void _(Events.RowInserted<POReceiptLineSplit> e) => SetLineCorrectedFromSplit(e.Row);

		protected virtual void _(Events.RowUpdated<POReceiptLineSplit> e)
		{
			if (!e.Cache.ObjectsEqual<POReceiptLineSplit.locationID, POReceiptLineSplit.qty,
				POReceiptLineSplit.lotSerialNbr, POReceiptLineSplit.expireDate>(e.Row, e.OldRow))
			{
				SetLineCorrectedFromSplit(e.Row);
			}
		}

		protected virtual void _(Events.FieldVerifying<POReceiptLine, POReceiptLine.isAdjusted> e)
		{
			if (_creatingCorrectionReceipt == false && e.Row?.IsCorrection == true &&
				e.Row.IsStockItem == false && e.Row.IsKit == true && (bool)e.NewValue == true && !_updatingCurrencyInfo)
			{
				throw new PXException(Messages.CannotCorrectOrCancelNonStockKit, Base.transactions.Cache.GetValueExt<POReceiptLine.inventoryID>(e.Row));
			}
		}

		protected virtual void _(Events.RowDeleted<POReceiptLineSplit> e) => SetLineCorrectedFromSplit(e.Row);

		public virtual void SetLineCorrectedFromSplit(POReceiptLineSplit row)
		{
			if (Base.Document.Current.OrigReceiptNbr == null || Base3.SuppressedMode
				|| _creatingCorrectionReceipt) return;

			var line = PXParentAttribute.SelectParent<POReceiptLine>(Base.splits.Cache, row);
			if (line.IsAdjusted == false)
			{
				line.IsAdjusted = true;
				using (Base3.SuppressedModeScope(true))
				{
					line = Base.transactions.Update(line);
				}
			}
			if (line.IsAdjustedIN == false)
			{
				line.IsAdjustedIN = true;
				using (Base3.SuppressedModeScope(true))
				{
					line = Base.transactions.Update(line);
				}
			}
		}

		protected virtual void GenerateReverseSplits(POReceiptLine row)
		{
			if (!POLineType.IsStockNonDropShip(row.LineType)) return;
			var existingReverseSplit = ReverseSplits.View.SelectSingleBound(new[] { row });
			if (existingReverseSplit != null) return;

			var origSplits = SelectFrom<POReceiptLineSplit>
				.Where<POReceiptLineSplit.receiptType.IsEqual<POReceiptLine.origReceiptType.FromCurrent>
					.And<POReceiptLineSplit.receiptNbr.IsEqual<POReceiptLine.origReceiptNbr.FromCurrent>
					.And<POReceiptLineSplit.lineNbr.IsEqual<POReceiptLine.origReceiptLineNbr.FromCurrent>>>>
				.View.ReadOnly.SelectMultiBound(Base, new[] { row });
			foreach (POReceiptLineSplit origSplit in origSplits)
			{
				var newReverseSplit = new Reverse.POReceiptLineSplit
				{
					ReceiptType = row.ReceiptType,
					ReceiptNbr = row.ReceiptNbr,
					LineNbr = row.LineNbr,
					ReceiptDate = row.ReceiptDate,
					PONbr = row.PONbr,
					LineType = origSplit.LineType,
					InvtMult = -1,
					InventoryID = origSplit.InventoryID,
					SubItemID = origSplit.SubItemID,
					SiteID = origSplit.SiteID,
					LocationID = origSplit.LocationID,
					LotSerialNbr = origSplit.LotSerialNbr,
					ExpireDate = origSplit.ExpireDate,
					UOM = origSplit.UOM,
					BaseQty = origSplit.BaseQty,
					Qty = origSplit.Qty,
				};

				newReverseSplit = ReverseSplits.Insert(newReverseSplit);
			}
		}

		protected virtual void GeneratePlansForAdjustedLine(POReceiptLine row)
		{
			var planExt = Base.FindImplementation<POReceiptLineSplitPlan>();
			if (planExt != null)
			{
				foreach (POReceiptLineSplit split in Base.splits.View.SelectMultiBound(new[] { row }))
				{
					planExt.RaiseRowUpdated(split);
					Base.splits.Cache.MarkUpdated(split);
				}
			}
			var unassignedPlanExt = Base.FindImplementation<POReceiptLineSplitPlanUnassigned>();
			if (unassignedPlanExt != null)
			{
				foreach (Unassigned.POReceiptLineSplit split in
					SelectFrom<Unassigned.POReceiptLineSplit>
						.Where<Unassigned.POReceiptLineSplit.FK.ReceiptLine.SameAsCurrent>
						.View.SelectMultiBound(Base, new[] { row }))
				{
					unassignedPlanExt.RaiseRowUpdated(split);
					Base.Caches<Unassigned.POReceiptLineSplit>().MarkUpdated(split);
				}
			}
		}

		#endregion

		#region Overrides

		/// Overrides <seealso cref="PXGraph.PrePersist()"/>
		[PXOverride]
		public bool PrePersist(
			Func<bool> base_PrePersist)
		{
			foreach (POReceipt row in Base.Document.Cache.Inserted)
			{
				if (row.OrigReceiptNbr != null)
				{
					POReceipt origReceipt = POReceipt.PK.Find(Base, row.ReceiptType, row.OrigReceiptNbr);
					if (origReceipt.Released != true || origReceipt.Canceled == true || origReceipt.IsUnderCorrection == true)
					{
						throw new PXLockViolationException(typeof(POReceipt), PXDBOperation.Insert, new[] { row.ReceiptType, row.OrigReceiptNbr });
					}
				}
			}

			return base_PrePersist();
		}

		/// Overrides <seealso cref="POReceiptLineSplittingExtension.GetOpenQtyForReceiptWithPO(POReceiptLine, POLine)"/>
		[PXOverride]
		public decimal? GetOpenQtyForReceiptWithPO(POReceiptLine receiptLine, POLine poLine,
			Func<POReceiptLine, POLine, decimal?> base_GetOpenQtyForReceiptWithPO)
		{
			if (receiptLine.IsCorrection == true)
			{
				POReceiptLine origReceiptLine = POReceiptLine.PK.Find(Base, receiptLine.OrigReceiptType, receiptLine.OrigReceiptNbr, receiptLine.OrigReceiptLineNbr);
				decimal returnedQty;
				if (receiptLine.UOM == origReceiptLine.UOM)
				{
					returnedQty = origReceiptLine.ReturnedQty ?? 0m;
				}
				else
				{
					returnedQty = INUnitAttribute.ConvertFromBase<POReceiptLine.inventoryID>(Base.Caches<POReceiptLine>(), receiptLine, receiptLine.UOM,
															origReceiptLine.BaseReturnedQty ?? 0, INPrecision.QUANTITY);
				}
				return base_GetOpenQtyForReceiptWithPO(receiptLine, poLine) - returnedQty;
			}
			else
			{
				return base_GetOpenQtyForReceiptWithPO(receiptLine, poLine);
			}
		}

		/// Overrides <seealso cref="POReceiptLineSplittingExtension.AllowInsertAndDelete(POReceiptLine)"/>
		[PXOverride]
		public bool AllowInsertAndDelete(POReceiptLine receiptLine,
			Func<POReceiptLine, bool> base_AllowInsertAndDelete)
		{
			return receiptLine?.IsCorrection == false || receiptLine?.IsStockItem == true || receiptLine?.IsKit == false;
		}

		private bool _updatingCurrencyInfo = false;

		protected IDisposable CreatingUpdatingCurrencyInfo() => new SimpleScope(
			onOpen: () => _updatingCurrencyInfo = true,
			onClose: () => _updatingCurrencyInfo = false);

		/// Overrides <seealso cref="MultiCurrencyGraph{TGraph, TPrimary}.recalculateRowBaseValues(PXCache, object, IEnumerable{CuryField})"/>
		[PXOverride]
		public void recalculateRowBaseValues(PXCache sender, object row, IEnumerable<CuryField> fields,
			Action<PXCache, object, IEnumerable<CuryField>> base_recalculateRowBaseValues)
		{
			using (CreatingUpdatingCurrencyInfo())
			{
				base_recalculateRowBaseValues(sender, row, fields);
			}
		}


		#endregion

		#region Release

		/// Overrides <seealso cref="POReceiptEntry.UpdateReceiptReleased(INRegister)"/>
		[PXOverride]
		public POReceipt UpdateReceiptReleased(INRegister inRegister,
			Func<INRegister, POReceipt> base_UpdateReceiptReleased)
		{
			POReceipt receipt = base_UpdateReceiptReleased(inRegister);
			if (receipt.OrigReceiptNbr == null)
			{
				return receipt;
			}

			POReceipt.Events
				.Select(ev => ev.CorrectionReceiptReleased)
				.FireOn(Base, receipt);

			if (receipt.IsIntercompany == true)
			{
				var origReceipt = POReceipt.PK.Find(Base, receipt.ReceiptType, receipt.OrigReceiptNbr);
				receipt.IntercompanyShipmentNbr = origReceipt?.IntercompanyShipmentNbr;
			}

			receipt = Base.Document.Update(receipt);
			return receipt;
		}

		/// Overrides <seealso cref="POReceiptEntry.OnBeforeReleaseReceiptCommit(INRegister, DocumentList{INRegister}, List{INRegister})"/>
		[PXOverride]
		public void OnBeforeReleaseReceiptCommit(INRegister inRegister, DocumentList<INRegister> aINCreated, List<INRegister> forReleaseIN,
			Action<INRegister, DocumentList<INRegister>, List<INRegister>> base_OnBeforeReleaseReceiptCommit)
		{
			POReceipt receipt = Base.Document.Current;
			bool isCorrection = receipt.OrigReceiptNbr != null;
			if (!isCorrection)
			{
				base_OnBeforeReleaseReceiptCommit(inRegister, aINCreated, forReleaseIN);
			}
			else
			{
				ReleaseCorrectingInventoryDocument(receipt, inRegister, aINCreated, forReleaseIN);
				}
			}

		protected virtual void ReleaseCorrectingInventoryDocument(POReceipt receipt, INRegister inRegister, DocumentList<INRegister> aINCreated, List<INRegister> forReleaseIN)
			{
			if (inRegister != null)
			{
				Base.ReleaseINDocuments(new List<INRegister>() { inRegister },
					Messages.INDocumentFailedToReleaseDuringPOReceiptReleaseInTransaction);
			}
		}

		private POReceiptLine GetOrigPOReceiptLine(POReceiptLine line)
		{
			var origLine = POReceiptLine.PK.Find(Base, line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
			if (origLine == null)
			{
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<POReceiptLine>(),
					line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
			}
			return origLine;
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.GetCompletedQtyDelta(POReceiptLine, POLine)"/>
		[PXOverride]
		public decimal? GetCompletedQtyDelta(POReceiptLine line, POLine poLine,
			Func<POReceiptLine, POLine, decimal?> base_GetCompletedQtyDelta)
		{
			decimal? ret = base_GetCompletedQtyDelta(line, poLine);
			if (line.IsCorrection == true)
			{
				var origLine = GetOrigPOReceiptLine(line);
				ret -= base_GetCompletedQtyDelta(origLine, poLine);
			}
			return ret;
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.UpdatePOLineOnReceipt(PXResult{POReceiptLine}, POLine)"/>
		[PXOverride]
		public POLine UpdatePOLineOnReceipt(PXResult<POReceiptLine> res, POLine poLine,
			Func<PXResult<POReceiptLine>, POLine, POLine> base_UpdatePOLineOnReceipt)
		{
			poLine = base_UpdatePOLineOnReceipt(res, poLine);
			POReceiptLine line = res;
			if (line.IsCorrection != true) return poLine;

			poLine = Base.ReopenPOLineIfNeeded(poLine);

			//If a POLine was completed before the correction and remains completed after it,
			//the corresponding plan may still exist with a Zero quantity and must be deleted.
			if (line.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder)
				&& poLine.Completed == true && poLine.PlanID != null)
			{
				INItemPlan supplyPlan = INItemPlan.PK.Find(Base, poLine.PlanID, PKFindOptions.IncludeDirty);
				if (supplyPlan == null || supplyPlan.PlanQty == 0)
				{
					poLine.PlanID = null;
					Base.poline.Cache.MarkUpdated(poLine, assertError: true);

					if (supplyPlan != null)
					{
						List<INItemPlan> demandPlans =
							SelectFrom<INItemPlan>.Where<INItemPlan.supplyPlanID.IsEqual<INItemPlan.planID.FromCurrent>>
							.View.SelectMultiBound(Base, new[] { supplyPlan }).AsEnumerable().RowCast<INItemPlan>().ToList();
						foreach(INItemPlan demandPlan in demandPlans)
						{
							demandPlan.SupplyPlanID = null;
							Base.Caches<INItemPlan>().Update(demandPlan);
						}
						Base.Caches<INItemPlan>().Delete(supplyPlan);
					}
				}
			}

			return poLine;
		}

		/// Overrides <seealso cref="POReceiptEntry.ActualizeAndValidatePOReceiptForReleasing(POReceipt)"/>
		[PXOverride]
		public POReceipt ActualizeAndValidatePOReceiptForReleasing(POReceipt receipt,
			Func<POReceipt, POReceipt> base_ActualizeAndValidatePOReceiptForReleasing)
		{
			if (receipt.OrigReceiptNbr != null)
				ThrowIfOriginalIssueIsNotReleased(receipt);

			return base_ActualizeAndValidatePOReceiptForReleasing(receipt);
		}

		private void ThrowIfOriginalIssueIsNotReleased(POReceipt receipt)
		{
			INRegister origIssue =
							SelectFrom<INRegister>.
							Where<INRegister.released.IsEqual<False>.
								And<INRegister.pOReceiptNbr.IsEqual<POReceipt.origReceiptNbr.FromCurrent>>.
								And<INRegister.pOReceiptType.IsEqual<POReceipt.receiptType.FromCurrent>>>
							.View.ReadOnly.SelectSingleBound(Base, new[] { receipt });
			if (origIssue != null)
			{
				throw new PXException(Messages.OriginalIssueIsNotReleased, receipt.ReceiptNbr, origIssue.RefNbr);
			}
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.UpdatePOAccrualStatus(POAccrualStatus, POLine, POReceiptLine, POOrder, POReceipt)"/>
		[PXOverride]
		public POAccrualStatus UpdatePOAccrualStatus(POAccrualStatus origRow, POLine poLine, POReceiptLine rctLine, POOrder order, POReceipt receipt,
			Func<POAccrualStatus, POLine, POReceiptLine, POOrder, POReceipt, POAccrualStatus> base_UpdatePOAccrualStatus)
		{
			if (rctLine.IsCorrection == true && origRow != null)
			{
				POReceiptLine origLine =
				SelectFrom<POReceiptLine>.
				Where<POReceiptLine.receiptType.IsEqual<POReceiptLine.origReceiptType.FromCurrent>.
					And<POReceiptLine.receiptNbr.IsEqual<POReceiptLine.origReceiptNbr.FromCurrent>>.
					And<POReceiptLine.lineNbr.IsEqual<POReceiptLine.origReceiptLineNbr.FromCurrent>>>
				.View.SelectSingleBound(Base, new[] { rctLine });

				POAccrualStatus row = (POAccrualStatus)Base2.poAccrualUpdate.Cache.CreateCopy(origRow);
				if (row.Type == POAccrualType.Receipt)
				{
					row.ReceiptNbr = receipt.ReceiptNbr;
					row.ReceiptType = receipt.ReceiptType;
				}

				bool isDropShip = receipt.POType == POOrderType.DropShip;
				bool nulloutReceivedQty = (origRow != null && (origRow.ReceivedQty == null || !origRow.ReceivedUOM.IsIn(null, rctLine.UOM)));
				SubtractReceiptLineFromPOAccrualStatus(origLine, row, nulloutReceivedQty, isDropShip);
				if (isDropShip)
				{
					if (origLine.ReceiptQty != 0 && rctLine.ReceiptQty == 0)
					{
						row.UnreleasedReceiptCntr--;
					}
					if (origLine.ReceiptQty == 0 && rctLine.ReceiptQty != 0)
					{
						row.UnreleasedReceiptCntr++;
					}
				}

				row = Base2.poAccrualUpdate.Update(row);
			}

			return base_UpdatePOAccrualStatus(origRow, poLine, rctLine, order, receipt);
		}

		private void SubtractReceiptLineFromPOAccrualStatus(POReceiptLine receiptLine, POAccrualStatus accrualStatus, bool nulloutReceivedQty, bool isDSReceipt, bool isCancelation = false)
		{
			accrualStatus.ReceivedQty -= nulloutReceivedQty ? null : receiptLine.InvtMult * receiptLine.ReceiptQty;
			accrualStatus.BaseReceivedQty -= receiptLine.InvtMult * receiptLine.BaseReceiptQty;
			accrualStatus.ReceivedCost -= receiptLine.InvtMult * (receiptLine.TranCostFinal ?? receiptLine.TranCost);

			if (receiptLine.LineType.IsIn(POLineType.Freight, POLineType.Service)) return;

			if (!isDSReceipt)
			{
				//On release of INTran the corresponding UnreleasedReceiptCntr will be decremented
				if (isCancelation && receiptLine.BaseQty != 0 && (receiptLine.INReleased == true || receiptLine.IsCorrection == true))
				{
					accrualStatus.UnreleasedReceiptCntr++;
				}
				return;
			}

			INTran inTran = SelectFrom<INTran>.
							Where<INTran.FK.POReceiptLine.SameAsCurrent.
								And<INTran.docType.IsEqual<INDocType.issue>>>
							.View.ReadOnly.SelectSingleBound(Base, new[] { receiptLine });
			if (inTran == null)
			{
				if (!isCancelation || receiptLine.ReceiptQty != 0m)
				{
					accrualStatus.UnreleasedReceiptCntr--;
				}
			}
			else
			{
				accrualStatus.UnreleasedReceiptCntr++;
			}
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.UpdatePOReceiptLineAccrualDetail(POReceiptLine)"/>
		[PXOverride]
		public POAccrualDetail UpdatePOReceiptLineAccrualDetail(POReceiptLine receiptLine,
			Func<POReceiptLine, POAccrualDetail> base_UpdatePOReceiptLineAccrualDetail)
		{
			if (receiptLine.IsCorrection == false) return base_UpdatePOReceiptLineAccrualDetail(receiptLine);

			ReverseAccrualDetail(receiptLine, isCancelation: false);

			POAccrualDetail accrualDetail = base_UpdatePOReceiptLineAccrualDetail(receiptLine);
			if (Base.Document.Current.POType != POOrderType.DropShip &&
				receiptLine.IsAdjustedIN == false && receiptLine.BaseReceiptQty != 0m)
			{
				INTran origINTran = Base.GetOriginalTran(receiptLine);
				if (origINTran != null)
				{
					accrualDetail.Posted = true;
					accrualDetail.UseOrigINDoc = true;
					accrualDetail.OrigINDocRefNbr = origINTran.RefNbr;
					accrualDetail.OrigINDocType = origINTran.DocType;
					accrualDetail = Base2.poAccrualDetailUpdate.Update(accrualDetail);
				}
			}

			return accrualDetail;
		}

		private void ReverseAccrualDetail(POReceiptLine receiptLine, bool isCancelation)
		{
			POAccrualDetail poAccrualDetail =
			SelectFrom<POAccrualDetail>.
			Where<POAccrualDetail.pOReceiptType.IsEqual<POReceiptLine.receiptType.AsOptional>.
				And<POAccrualDetail.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.AsOptional>>.
				And<POAccrualDetail.lineNbr.IsEqual<POReceiptLine.lineNbr.AsOptional>>>
			.View.SelectSingleBound(Base, null,
				isCancelation ? receiptLine.ReceiptType : receiptLine.OrigReceiptType,
				isCancelation ? receiptLine.ReceiptNbr : receiptLine.OrigReceiptNbr,
				isCancelation ? receiptLine.LineNbr : receiptLine.OrigReceiptLineNbr);

			if (poAccrualDetail != null)
			{
				poAccrualDetail.IsReversed = true;
				poAccrualDetail.ReversedFinPeriodID = Base.Document.Current.FinPeriodID;
				Base2.poAccrualDetailUpdate.Update(poAccrualDetail);
			}
		}

		/// Overrides <seealso cref="POReceiptEntry.PreReleaseReceipt(POReceipt, Lazy{INRegisterEntryBase})"/>
		[PXOverride]
		public void PreReleaseReceipt(POReceipt doc, Lazy<INRegisterEntryBase> inRegisterEntry,
			Action<POReceipt, Lazy<INRegisterEntryBase>> base_PreReleaseReceipt)
		{
			base_PreReleaseReceipt(doc, inRegisterEntry);

			bool isCorrection = doc.ReceiptType == POReceiptType.POReceipt && doc.OrigReceiptNbr != null;
			if (!isCorrection || doc.POType == POOrderType.DropShip)
				return;

			AddReversalLinesToInventory(inRegisterEntry);
		}

		protected virtual void AddReversalLinesToInventory(Lazy<INRegisterEntryBase> inRegisterEntry, bool isCancellation = false)
		{
			INTran newLine = null;
			POReceiptLine prevLine = null;
			PXResultset<POReceiptLine> receiptLines;
			//Correction
			if (!isCancellation)
			{
				receiptLines =
					PXSelectJoin<POReceiptLine,
					LeftJoin<Reverse.POReceiptLineSplit, On<Reverse.POReceiptLineSplit.FK.ReceiptLine>,
					LeftJoin<INTran, On<INTran.FK.POReceiptLine>,
					LeftJoin<INItemPlan, On<INItemPlan.planID, Equal<POReceiptLineSplit.planID>>,
					InnerJoin<POReceiptLine2,
						On<POReceiptLine2.receiptType, Equal<POReceiptLine.origReceiptType>,
						And<POReceiptLine2.receiptNbr, Equal<POReceiptLine.origReceiptNbr>,
						And<POReceiptLine2.lineNbr, Equal<POReceiptLine.origReceiptLineNbr>>>>>>>>,
					Where2<POReceiptLine.FK.Receipt.SameAsCurrent,
						And<POReceiptLine.isAdjustedIN, Equal<True>,
						And<INTran.refNbr, IsNull>>>,
					OrderBy<Asc<POReceiptLine.receiptType, Asc<POReceiptLine.receiptNbr, Asc<POReceiptLine.lineNbr>>>>>
					.Select(Base);
			}
			//Cancellation
			else
			{
				receiptLines =
					SelectFrom<POReceiptLine>.
					LeftJoin<POReceiptLineSplit>.On<POReceiptLineSplit.FK.ReceiptLine>.
					Where<POReceiptLine.FK.Receipt.SameAsCurrent>.
					OrderBy<Asc<POReceiptLine.receiptType, Asc<POReceiptLine.receiptNbr, Asc<POReceiptLine.lineNbr>>>>
					.View.Select(Base);
			}

			foreach (PXResult<POReceiptLine> res in receiptLines)
			{
				var line = (POReceiptLine)res;
				IItemPlanPOReceiptSource split = !isCancellation ? res.GetItem<Reverse.POReceiptLineSplit>() : res.GetItem<POReceiptLineSplit>();
				POReceiptLine origLine = !isCancellation ? res.GetItem<POReceiptLine2>() : line;

				OnBeforeAddingReversalLine(line, origLine, split);

				var origTran = Lazy.By(() => Base.GetOriginalTran(line));

				bool isStock = POLineType.IsStockNonDropShip(line.LineType);
				bool isNonStock = POLineType.IsNonStockNonServiceNonDropShip(line.LineType);
				bool postToIN = (isStock || isNonStock) && (origLine.ReceiptQty != 0m || origLine.BaseReceiptQty != 0m);

				bool reattachExistingPlan = false;
				INItemPlan plan = null;
				if (!isCancellation)
				{
					plan = PXCache<INItemPlan>.CreateCopy(res.GetItem<INItemPlan>());
					INPlanType plantype = INPlanType.PK.Find(Base, plan.PlanType) ?? new INPlanType();
					reattachExistingPlan = postToIN && !string.IsNullOrEmpty(plantype.PlanType) && plantype.DeleteOnEvent == true;
					Base.ProcessPlanOnRelease(ReverseSplits.Cache, split, plan, plantype, reattachExistingPlan);
				}

				bool rctLineChange = !Base.transactions.Cache.ObjectsEqual(prevLine, line);
				bool isNonStockKit = split.InventoryID != null && line.InventoryID != split.InventoryID;
				if (rctLineChange || isNonStockKit)
				{
					if (postToIN)
					{
						newLine = new INTran()
						{
							BranchID = line.BranchID,
							TranType = INTranType.Issue,
							POReceiptType = line.ReceiptType,
							POReceiptNbr = line.ReceiptNbr,
							POReceiptLineNbr = line.LineNbr,
							POLineType = line.LineType,

							OrigRefNbr = inRegisterEntry.Value.INRegisterDataMember.Current.OrigReceiptNbr,
							AcctID = origLine.POAccrualAcctID,
							SubID = origLine.POAccrualSubID,
							ReclassificationProhibited = true,
							InvtAcctID = isNonStock ? origLine.ExpenseAcctID : origTran.Value?.InvtAcctID,
							InvtSubID = isNonStock ? origLine.ExpenseSubID : origTran.Value?.InvtSubID,
							OrigPlanType = null,
							IsStockItem = isNonStockKit && POLineType.IsStockNonDropShip(line.LineType) ? null : origLine.IsStockItem,
							InventoryID = isNonStockKit && POLineType.IsStockNonDropShip(line.LineType) ? split.InventoryID : origLine.InventoryID,
							SiteID = origLine.SiteID,
							SubItemID = isNonStockKit && !POLineType.IsNonStockNonServiceNonDropShip(line.LineType) ? split.SubItemID : origLine.SubItemID,
							LocationID = isNonStockKit && !POLineType.IsNonStockNonServiceNonDropShip(line.LineType) ? split.LocationID : origLine.LocationID,
							UOM = isNonStockKit && !POLineType.IsNonStockNonServiceNonDropShip(line.LineType) ? split.UOM : origLine.UOM,
							UnitCost = isNonStockKit && !POLineType.IsNonStockNonServiceNonDropShip(line.LineType) ? 0m : origLine.UnitCost,
							TranDesc = isNonStockKit && !POLineType.IsNonStockNonServiceNonDropShip(line.LineType) ? null : line.TranDesc,

							ReasonCode = line.ReasonCode,
							InvtMult = INTranType.InvtMult(INTranType.Issue),
							Qty = POLineType.IsStockNonDropShip(line.LineType) ? 0m : origLine.Qty,
							AccrueCost = line.AccrueCost,
							ProjectID = origLine.ProjectID,
							TaskID = origLine.TaskID,
							CostCodeID = origLine.CostCodeID,
							IsIntercompany = line.IsIntercompany,
							ExactCost = true,
						};
						inRegisterEntry.Value.CostCenterDispatcherExt?.SetInventorySource(newLine);

						try
						{
							newLine = inRegisterEntry.Value.LSSelectDataMember.Insert(newLine);
						}
						catch (PXException exception)
						{
							throw new Common.Exceptions.ErrorProcessingEntityException(Base.Caches[line.GetType()], line, exception);
						}
					}
					else
					{
						newLine = null;
					}
				}
				prevLine = line;
				if (newLine != null && !string.IsNullOrEmpty(split.ReceiptNbr) && line.IsStockItem == true)
				{
					INTranSplit newSplit = INTranSplit.FromINTran(newLine);
					newSplit.SplitLineNbr = null;
					newSplit.SubItemID = split.SubItemID;
					newSplit.LocationID = split.LocationID;
					newSplit.LotSerialNbr = split.LotSerialNbr;
					newSplit.InventoryID = split.InventoryID;
					newSplit.UOM = split.UOM;
					newSplit.Qty = split.Qty;
					newSplit.ExpireDate = split.ExpireDate;
					newSplit.POLineType = line.LineType;
					newSplit.OrigPlanType = null;

					if (reattachExistingPlan)
					{
						newSplit.PlanID = plan.PlanID;
						plan.OrigPlanID = null;
						plan.OrigPlanType = null;
						plan.OrigNoteID = null;
						plan.OrigPlanLevel = null;
						plan.IgnoreOrigPlan = false;
						plan.Reverse = false;
						plan.RefNoteID = inRegisterEntry.Value.INRegisterDataMember.Current.NoteID;
						plan.RefEntityType = typeof(INRegister).FullName;
						inRegisterEntry.Value.Caches[typeof(INItemPlan)].Update(plan);
					}
					try
					{
						newSplit = inRegisterEntry.Value.INTranSplitDataMember.Insert(newSplit);
						inRegisterEntry.Value.INTranSplitDataMember.Cache.RaiseRowUpdated(newSplit, newSplit);
					}
					catch (PXException exception)
					{
						throw new Common.Exceptions.ErrorProcessingEntityException(Base.Caches[line.GetType()], line, exception);
					}
				}
				else if (reattachExistingPlan)
				{
					throw new PXInvalidOperationException();
				}
				if (newLine != null && newLine.InventoryID == line.InventoryID)
				{
					//This needs to be done after splits insert - to override recalculation made by them
					newLine.TranCost = origLine.TranCostFinal;
				}
			}
		}

		protected virtual void OnBeforeAddingReversalLine(POReceiptLine line, POReceiptLine origLine, IItemPlanPOReceiptSource split)
		{
		}

		/// Overrides <seealso cref="POReceiptEntry.GetOriginalTran(POReceiptLine)"/>
		[PXOverride]
		public INTran GetOriginalTran(POReceiptLine line,
			Func<POReceiptLine, INTran> base_GetOriginalTran)
		{
			if (line.Released == true)
			{
				// cancellation scenario
				INTran origINTran = SelectFrom<INTran>
					.Where<INTran.docType.IsIn<INDocType.receipt, INDocType.issue>
					.And<INTran.tranType.IsEqual<INTranType.receipt>>
					.And<INTran.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>>
					.And<INTran.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.FromCurrent>>
					.And<INTran.pOReceiptLineNbr.IsEqual<POReceiptLine.lineNbr.FromCurrent>>>
					.View.ReadOnly.SelectSingleBound(Base, new[] { line });
				if (origINTran != null) return origINTran;
			}

			while (line != null)
			{
				var ret = base_GetOriginalTran(line);
				if (ret != null)
				{
					return ret;
				}
				else
				{
					line = POReceiptLine.PK.Find(Base, line.OrigReceiptType, line.OrigReceiptNbr, line.OrigReceiptLineNbr);
				}
			}
			return null;
		}

		/// Overrides <seealso cref="POReceiptEntry.HandleINReleaseException(List{INRegister}, string, PXException)"/>
		[PXOverride]
		public void HandleINReleaseException(List<INRegister> forReleaseIN, string defaultErrorMessage, PXException ex,
			Action<List<INRegister>, string, PXException> base_HandleINReleaseException)
		{
			if (forReleaseIN[0].IsCorrection == true && ex.InnerException is UpdateQtyCostStatusImbalanceException qtyCostExc)
			{
				POReceipt current = Base.Document.Current;
				foreach (POReceiptLine line in Base.transactions.Cache.Cached.Cast<POReceiptLine>()
					.Where(line => Base.transactions.Cache.GetStatus(line).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted)
						&& line.ReceiptType == current.ReceiptType && line.ReceiptNbr == current.ReceiptNbr
						&& line.InventoryID == qtyCostExc.InventoryID && line.SubItemID == qtyCostExc.SubItemID))
				{
					INTran origTran = Base.GetOriginalTran(line);
					if (origTran?.SiteID == qtyCostExc.SiteID)
					{
						throw new PXException(ex, Messages.ItemCannotIssueWithOrigCost,
							PXForeignSelectorAttribute.GetValueExt<INTran.inventoryID>(Base.Caches<INTran>(), origTran),
							PXForeignSelectorAttribute.GetValueExt<INTran.siteID>(Base.Caches<INTran>(), origTran),
							origTran.UnitCost.Value.ToString("0.######"));
					}
				}
			}
			else if (forReleaseIN[0].IsCorrection == true && ex.InnerException is CorrectionOversoldException)
			{
				throw ex;
			}

			base_HandleINReleaseException(forReleaseIN, defaultErrorMessage, ex);
		}

		#endregion
	}
}

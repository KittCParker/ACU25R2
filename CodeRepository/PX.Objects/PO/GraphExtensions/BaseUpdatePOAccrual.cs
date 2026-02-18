using System;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.Extensions.MultiCurrency;
using PX.Objects.IN;
using PX.Objects.PM;

using Amount = PX.Objects.AR.ARReleaseProcess.Amount;

namespace PX.Objects.PO.GraphExtensions
{
	public abstract class BaseUpdatePOAccrual<TMultiCurrencyExtension, TGraph, TPrimaryDAC> : PXGraphExtension<TMultiCurrencyExtension, TGraph>
		where TMultiCurrencyExtension: MultiCurrencyGraph<TGraph, TPrimaryDAC>
		where TGraph : PXGraph
		where TPrimaryDAC : class, IBqlTable, new()
	{
		#region Cache Attached

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[POUnbilledTaxR(typeof(POOrder), typeof(POTax), typeof(POTaxTran),
			//Per Unit Tax settings
			Inventory = typeof(POLine.inventoryID), UOM = typeof(POLine.uOM), LineQty = typeof(POLine.unbilledQty))]
		protected virtual void _(Events.CacheAttached<POLine.taxCategoryID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBQuantityAttribute))]
		[PXDBQuantity]
		protected virtual void _(Events.CacheAttached<POLine.orderedQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBDecimalAttribute))]
		[SO.PXDBBaseQtyWithOrigQty(typeof(POLine.uOM), typeof(POLine.orderedQty), typeof(POLine.uOM), typeof(POLine.baseOrderQty), typeof(POLine.orderQty), HandleEmptyKey = true, MinValue = 0)]
		protected virtual void _(Events.CacheAttached<POLine.baseOrderedQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[POCommitment]
		protected virtual void _(Events.CacheAttached<POLine.commitmentID> e) { }

		#endregion

		public virtual POAccrualRecord GetAccrualStatusSummary(POLine poLine)
		{
			string orderType = poLine.OrderType;
			string orderNbr = poLine.OrderNbr;
			int? orderLineNbr = poLine.LineNbr;
			string poAccrualType = poLine.POAccrualType;

			if (!poAccrualType.IsIn(POAccrualType.Order, POAccrualType.Receipt))
				return new POAccrualRecord();

			// works for both order-based and receipt-based billing
			var accrualRecords = PXSelect<POAccrualStatus,
				Where<POAccrualStatus.orderType, Equal<Required<POAccrualStatus.orderType>>,
					And<POAccrualStatus.orderNbr, Equal<Required<POAccrualStatus.orderNbr>>,
					And<POAccrualStatus.orderLineNbr, Equal<Required<POAccrualStatus.orderLineNbr>>>>>>
				.Select(Base, orderType, orderNbr, orderLineNbr)
				.RowCast<POAccrualStatus>()
				.Select(POAccrualRecord.FromPOAccrualStatus)
				.ToList();

			return Accumulate(accrualRecords);
		}

		protected virtual POAccrualRecord Accumulate(IEnumerable<POAccrualRecord> records)
		{
			var result = new POAccrualRecord();
			foreach (var r in records)
			{
				bool nulloutReceivedQty = result.ReceivedQty == null || r.ReceivedQty == null
					|| result.ReceivedUOM != null && r.ReceivedUOM != null && !string.Equals(result.ReceivedUOM, r.ReceivedUOM, StringComparison.OrdinalIgnoreCase);
				if (nulloutReceivedQty)
				{
					result.ReceivedUOM = null;
					result.ReceivedQty = null;
				}
				else if (r.ReceivedQty != 0m)
				{
					result.ReceivedUOM = r.ReceivedUOM;
					result.ReceivedQty += r.ReceivedQty;
				}
				result.BaseReceivedQty += r.BaseReceivedQty;
				result.ReceivedCost += r.ReceivedCost;
				bool nulloutBilledQty = result.BilledQty == null || r.BilledQty == null
					|| result.BilledUOM != null && r.BilledUOM != null && !string.Equals(result.BilledUOM, r.BilledUOM, StringComparison.OrdinalIgnoreCase);
				if (nulloutBilledQty)
				{
					result.BilledUOM = null;
					result.BilledQty = null;
				}
				else if (r.BilledQty != 0m)
				{
					result.BilledUOM = r.BilledUOM;
					result.BilledQty += r.BilledQty;
				}
				result.BaseBilledQty += r.BaseBilledQty;
				bool nulloutBilledCuryAmt = result.CuryBilledAmt == null || r.CuryBilledAmt == null
					|| result.BillCuryID != null && r.BillCuryID != null && !string.Equals(result.BillCuryID, r.BillCuryID, StringComparison.OrdinalIgnoreCase);
				if (nulloutBilledCuryAmt)
				{
					result.BillCuryID = null;
					result.CuryBilledAmt = null;
					result.CuryBilledCost = null;
					result.CuryBilledDiscAmt = null;
				}
				else if (r.CuryBilledAmt != 0m)
				{
					result.BillCuryID = r.BillCuryID;
					result.CuryBilledAmt += r.CuryBilledAmt;
					result.CuryBilledCost += r.CuryBilledCost;
					result.CuryBilledDiscAmt += r.CuryBilledDiscAmt;
				}
				result.BilledAmt += r.BilledAmt;
				result.BilledCost += r.BilledCost;
				result.BilledDiscAmt += r.BilledDiscAmt;
				result.PPVAmt += r.PPVAmt;
			}
			return result;
		}

		protected void SetIfNotNull<TField>(PXCache cache, POAccrualStatus row, object value)
			where TField : IBqlField
		{
			if (value != null)
			{
				cache.SetValue<TField>(row, value);
			}
		}

		protected void SetIfNotEmpty<TField>(PXCache cache, POAccrualStatus row, decimal? value)
			where TField : IBqlField
		{
			if (value != null && value != 0m)
			{
				cache.SetValue<TField>(row, value);
			}
		}

		#region PPV Calculation

		public virtual PPVCalculationResult CalculatePPV(APInvoice apdoc, APTran tran, POAccrualStatus poAccrual, Action<OnAccrualSplitDefinedArgs> onAccrualSplitDefined = null)
		{
			var rctLinesToBill = CollectReceiptLinesForBilling(apdoc, tran, poAccrual);

			if (tran.POAccrualType == POAccrualType.Receipt)
			{
				var rctLine = rctLinesToBill.First().Item1;
				if (rctLine.TranCostFinal == null)
				{
					if (POLineType.UsePOAccrual(rctLine.LineType))
					{
						// that means that the corresponding IN Issue was not released before the upgrade
						throw new PXException(Messages.INIssueMustReleasedPriorBilling);
					}
				}
				else if (poAccrual.ReceivedCost != GetAPSign(rctLine) * rctLine.TranCostFinal)
				{
					// pass actual cost which can be updated during releasing IN Issue
					poAccrual.ReceivedCost = GetAPSign(rctLine) * rctLine.TranCostFinal;
				}
			}

			decimal sign = tran.Sign; // for the correct application of the APDebitAdjustment to POReceipt
			if (rctLinesToBill.Any(r => GetAPSign(r.Item1) < 0m))
			{
				if (tran.POAccrualType == POAccrualType.Order)
				{
					throw new InvalidOperationException("PO Return cannot be Order-based, it must create its own separate PO Accrual.");
				}
				else
				{
					sign *= decimal.MinusOne; // for the correct application of the APDebitAdjustment to POReturn 
				}
			}

			bool closingPOAccrual;
			bool uomCoincide = rctLinesToBill.All(rl => string.Equals(rl.Item1.UOM, tran.UOM, StringComparison.OrdinalIgnoreCase));
			decimal? accrualBilledQty;
			if (uomCoincide && poAccrual.ReceivedQty != null && poAccrual.ReceivedUOM.IsIn(null, tran.UOM) && poAccrual.BilledQty != null && poAccrual.BilledUOM.IsIn(null, tran.UOM))
			{
				// means that all APTran and POReceiptLine records of the accrual have the same UOM
				// and therefore Qty can be calculated in the documents UOM
				accrualBilledQty = poAccrual.BilledQty + tran.Sign * tran.Qty;
				closingPOAccrual = poAccrual.ReceivedQty == accrualBilledQty;
			}
			else
			{
				accrualBilledQty = poAccrual.BaseBilledQty + tran.Sign * tran.BaseQty;
				closingPOAccrual = poAccrual.BaseReceivedQty == accrualBilledQty;
			}

			decimal? billQty = (uomCoincide ? tran.Qty : tran.BaseQty) * sign;
			decimal? accrualAmt = GetExpensePostingAmount(Base, tran, apdoc).Base;
			decimal? billAmt = accrualAmt * sign;
			decimal? ppvAmtSum = 0m;

			foreach (var rctLineToBillTuple in rctLinesToBill)
			{
				if (billQty == 0m)
					break;

				POReceiptLine rctLineToBill = rctLineToBillTuple.Item1;
				POAccrualSplit splitToReverse = rctLineToBillTuple.Item2;

				decimal? rctLineQty = (uomCoincide ? rctLineToBill.ReceiptQty : rctLineToBill.BaseReceiptQty);
				decimal? rctLineBillQty;
				if (splitToReverse != null)
				{
					rctLineBillQty = -(uomCoincide ? splitToReverse.AccruedQty : splitToReverse.BaseAccruedQty);
				}
				else
				{
					decimal? rctLineUnbilledQty = (uomCoincide ? rctLineToBill.UnbilledQty : rctLineToBill.BaseUnbilledQty);
					decimal? rctLineBilledQty = rctLineQty - rctLineUnbilledQty;
					rctLineBillQty = (billQty < 0m)
						? (billQty <= -rctLineBilledQty) ? -rctLineBilledQty : billQty
						: (billQty >= rctLineUnbilledQty) ? rctLineUnbilledQty : billQty;
				}

				if (rctLineBillQty == 0m)
					continue;

				decimal? rctLineBillAmt = (rctLineBillQty == billQty) ? billAmt
					: CM.PXCurrencyAttribute.BaseRound(Base, billAmt * rctLineBillQty / billQty);

				bool lineClosingPOAccrual = closingPOAccrual && (rctLineBillQty == billQty) && (splitToReverse == null);
				decimal? ppvAmt;
				if (!POLineType.UsePOAccrual(rctLineToBill.LineType)
					|| (POLineType.IsProjectDropShip(tran.LineType) && tran.DropshipExpenseRecording != PM.DropshipExpenseRecordingOption.OnReceiptRelease))
				{
					ppvAmt = 0m;
				}
				else if (splitToReverse != null)
				{
					ppvAmt = -splitToReverse.PPVAmt;
				}
				else if (lineClosingPOAccrual)
				{
					// eliminate rounding difference if po accrual status is closing
					// POAccrualStatus: ReceivedCost = BilledCost + PPVAmt
					ppvAmt = poAccrual.ReceivedCost
						- (poAccrual.BilledCost + tran.Sign * accrualAmt)
						- poAccrual.PPVAmt - ppvAmtSum;
				}
				else
				{
					decimal? origRctTranCost = tran.POAccrualType == POAccrualType.Receipt
						? rctLineToBill.TranCostFinal
						: rctLineToBill.TranCost;
					decimal? origRctUnitCost = origRctTranCost / rctLineQty;
					decimal? origRctAmt = rctLineBillQty * origRctUnitCost;
					origRctAmt = CM.PXCurrencyAttribute.BaseRound(Base, origRctAmt);

					ppvAmt = (origRctAmt - rctLineBillAmt) * GetAPSign(rctLineToBill);
				}

				ppvAmtSum += ppvAmt;

				billQty -= rctLineBillQty;
				billAmt -= rctLineBillAmt;

				onAccrualSplitDefined?.Invoke(new OnAccrualSplitDefinedArgs
				{
					ReceiptLineToBill = rctLineToBill,
					SplitToReverse = splitToReverse,
					IsBaseQty = !uomCoincide,
					ReceiptLineBillQty = rctLineBillQty,
					ReceiptLineBillAmount = rctLineBillAmt,
					PPVAmount = ppvAmt
				});
			}

			return new PPVCalculationResult(ppvAmtSum ?? 0m)
			{
				IsBaseQty = !uomCoincide,
				Sign = sign,
				BillQty = billQty,
				AccrualBilledQty = accrualBilledQty
			};
		}

		protected virtual List<Tuple<POReceiptLine, POAccrualSplit>> CollectReceiptLinesForBilling(
			APInvoice apdoc, APTran tran, POAccrualStatus poAccrual)
		{
			var rctLinesToBill = new List<Tuple<POReceiptLine, POAccrualSplit>>();
			if (tran.POAccrualType == null)
				return rctLinesToBill;

			if (tran.POAccrualType == POAccrualType.Receipt)
			{
				var rctLine = PXSelectJoin<POReceiptLine,
						LeftJoin<POReceipt, On<POReceiptLine.FK.Receipt>>,
						Where<POReceiptLine.receiptType, Equal<Required<POReceiptLine.receiptType>>,
							And<POReceiptLine.receiptNbr, Equal<Required<POReceiptLine.receiptNbr>>,
							And<POReceiptLine.lineNbr, Equal<Required<POReceiptLine.lineNbr>>>>>>
						.Select(Base, tran.ReceiptType, tran.ReceiptNbr, tran.ReceiptLineNbr);

				rctLinesToBill.Add(new Tuple<POReceiptLine, POAccrualSplit>(rctLine, null));
				return rctLinesToBill;
			}

			var rctLines = SelectFrom<POReceiptLine>.
				InnerJoin<POReceipt>.On<POReceiptLine.FK.Receipt>.
				Where<POReceiptLine.pOType.IsEqual<APTran.pOOrderType.FromCurrent>.
					And<POReceiptLine.pONbr.IsEqual<APTran.pONbr.FromCurrent>>.
					And<POReceiptLine.pOLineNbr.IsEqual<APTran.pOLineNbr.FromCurrent>>.
					And<POReceiptLine.pOAccrualType.IsEqual<POAccrualType.order>>.
					And<POReceiptLine.released.IsEqual<True>>.
					And<POReceipt.isUnderCorrection.IsEqual<False>>.
					And<POReceipt.canceled.IsEqual<False>>>
				.View.SelectMultiBound(Base, new object[] { tran })
				.RowCast<POReceiptLine>();

			if (IsReverseAPTran(apdoc, tran))
			{
				var origAccrualSplits = PXSelectReadonly<POAccrualSplit,
					Where<POAccrualSplit.refNoteID, Equal<Required<POAccrualSplit.refNoteID>>,
						And<POAccrualSplit.lineNbr, Equal<Required<POAccrualSplit.lineNbr>>,
						And<POAccrualSplit.type, Equal<Required<POAccrualSplit.type>>,
						And<POAccrualSplit.aPDocType, Equal<Required<POAccrualSplit.aPDocType>>,
						And<POAccrualSplit.aPRefNbr, Equal<Required<POAccrualSplit.aPRefNbr>>,
						And<POAccrualSplit.aPLineNbr, Equal<Required<POAccrualSplit.aPLineNbr>>,
						And<POAccrualSplit.isReversed, Equal<False>>>>>>>>>
					.Select(Base, poAccrual.RefNoteID, poAccrual.LineNbr, poAccrual.Type, apdoc.OrigDocType, apdoc.OrigRefNbr, tran.OrigLineNbr)
					.RowCast<POAccrualSplit>();
				rctLinesToBill.AddRange(
					rctLines.Select(r => new Tuple<POReceiptLine, POAccrualSplit>(r,
						origAccrualSplits.FirstOrDefault(s => s.POReceiptType == r.ReceiptType && s.POReceiptNbr == r.ReceiptNbr && s.POReceiptLineNbr == r.LineNbr)))
					.Where(r => r.Item2 != null));
			}
			else
			{
				rctLinesToBill.AddRange(
					rctLines.Select(r => new Tuple<POReceiptLine, POAccrualSplit>(r, null)));
			}

			return rctLinesToBill;
		}

		protected virtual Amount GetExpensePostingAmount(PXGraph graph, APTran tran, APInvoice invoice)
		{
			return APReleaseProcess.GetExpensePostingAmount(graph, tran);
		}

		#endregion

		protected virtual bool IsReverseAPTran(APInvoice apdoc, APTran tran) => tran.Sign < 0m
			&& !string.IsNullOrEmpty(apdoc.OrigDocType) && !string.IsNullOrEmpty(apdoc.OrigRefNbr) && tran.OrigLineNbr != null;

		protected decimal GetAPSign(POReceiptLine rctLine) => rctLine.InvtMult < 0 ? Decimal.MinusOne : Decimal.One;

		protected POReceiptLine GetReceiptUnderCorrection(APTran tran)
		{
			if (string.IsNullOrEmpty(tran.POAccrualType) || tran.POAccrualRefNoteID == null || tran.POAccrualLineNbr == null)
				return null;

			PXSelectBase<POReceiptLine> cmd = new PXSelectReadonly2<POReceiptLine,
				InnerJoin<POReceipt, On<POReceiptLine.FK.Receipt>>,
				Where<POReceiptLine.pOAccrualType, Equal<Current<APTran.pOAccrualType>>,
					And<POReceiptLine.pOAccrualRefNoteID, Equal<Current<APTran.pOAccrualRefNoteID>>,
					And<POReceiptLine.pOAccrualLineNbr, Equal<Current<APTran.pOAccrualLineNbr>>>>>>(Base);

			if (tran.POAccrualType == POAccrualType.Order)
			{
				cmd.WhereAnd<Where<POReceipt.isUnderCorrection, Equal<True>>>();
			}
			else
			{
				cmd.WhereAnd<Where2<
					Where<POReceipt.isUnderCorrection, Equal<True>, Or<POReceipt.canceled, Equal<True>>>,
						And<POReceiptLine.receiptType, Equal<Current<APTran.receiptType>>,
						And<POReceiptLine.receiptNbr, Equal<Current<APTran.receiptNbr>>,
						And<POReceiptLine.lineNbr, Equal<Current<APTran.receiptLineNbr>>>>>>>();
			}

			var lineWithUnreleasedAPTran = PXResult.Unwrap<POReceiptLine>(cmd.View.SelectSingleBound(new[] { tran }));
			return lineWithUnreleasedAPTran;
		}
	}

	public class POAccrualRecord
	{
		public string ReceivedUOM { get; set; }
		public decimal? ReceivedQty { get; set; } = 0m;
		public decimal? BaseReceivedQty { get; set; } = 0m;
		public decimal? ReceivedCost { get; set; } = 0m;
		public string BilledUOM { get; set; }
		public decimal? BilledQty { get; set; } = 0m;
		public decimal? BaseBilledQty { get; set; } = 0m;
		public string BillCuryID { get; set; }
		public decimal? CuryBilledAmt { get; set; } = 0m;
		public decimal? BilledAmt { get; set; } = 0m;
		public decimal? CuryBilledCost { get; set; } = 0m;
		public decimal? BilledCost { get; set; } = 0m;
		public decimal? CuryBilledDiscAmt { get; set; } = 0m;
		public decimal? BilledDiscAmt { get; set; } = 0m;
		public decimal? PPVAmt { get; set; } = 0m;

		public static POAccrualRecord FromPOAccrualStatus(POAccrualStatus s)
		{
			return new POAccrualRecord
			{
				ReceivedUOM = s.ReceivedUOM,
				ReceivedQty = s.ReceivedQty,
				BaseReceivedQty = s.BaseReceivedQty,
				ReceivedCost = s.ReceivedCost,
				BilledUOM = s.BilledUOM,
				BilledQty = s.BilledQty,
				BaseBilledQty = s.BaseBilledQty,
				BillCuryID = s.BillCuryID,
				CuryBilledAmt = s.CuryBilledAmt,
				BilledAmt = s.BilledAmt,
				CuryBilledCost = s.CuryBilledCost,
				BilledCost = s.BilledCost,
				CuryBilledDiscAmt = s.CuryBilledDiscAmt,
				BilledDiscAmt = s.BilledDiscAmt,
				PPVAmt = s.PPVAmt,
			};
		}
	}

	public class PPVCalculationResult
	{
		public decimal PPVAmount { get; set; }

		public bool IsBaseQty { get; set; }

		public decimal Sign { get; set; }

		public decimal? BillQty { get; set; }

		public decimal? AccrualBilledQty { get; set; }

		public PPVCalculationResult(decimal ppvAmount)
		{
			PPVAmount = ppvAmount;
		}
	}

	public class OnAccrualSplitDefinedArgs
	{
		public POReceiptLine ReceiptLineToBill { get; set; }

		public POAccrualSplit SplitToReverse { get; set; }

		public bool IsBaseQty { get; set; }

		public decimal? ReceiptLineBillQty { get; set; }

		public decimal? ReceiptLineBillAmount { get; set; }

		public decimal? PPVAmount { get; set; }
	}
}

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using System.Collections.Generic;
using System.Linq;
using System;
using PX.Objects.IN;
namespace PX.Objects.AM
{
	public abstract class AMMoveLineSplittingExtension<TMoveGraph> : AMBatchLineSplittingExtension<TMoveGraph>
		where TMoveGraph : AMBatchEntryBase
	{
		#region Event Handlers
		#region AMMTran
		protected override void SubscribeForLineEvents()
		{
			base.SubscribeForLineEvents();
			Base.FieldDefaulting.AddAbstractHandler<AMMTran, AMMTran.tranType, string>(EventHandler);
			Base.FieldUpdated.AddAbstractHandler<AMMTran, AMMTran.lastOper, bool>(EventHandler);
			Base.FieldUpdated.AddAbstractHandler<AMMTran, AMMTran.operationID, int>(EventHandler);
			Base.FieldUpdated.AddAbstractHandler<AMMTran, AMMTran.isScrap, bool>(EventHandler);
			Base.FieldUpdated.AddAbstractHandler<AMMTran, AMMTran.qty, decimal>(EventHandler);
		}

		protected override void EventHandler(AbstractEvents.IRowSelected<AMMTran> e)
		{
			if (!string.IsNullOrWhiteSpace(e.Row?.ProdOrdID))
			{
				AllowSplits(!IsNegativeMove(e.Row) && (IsScrap(e.Row) || e.Row.LastOper == true));
			}
		}

		protected virtual void EventHandler(AbstractEvents.IFieldDefaulting<AMMTran, AMMTran.tranType, string> e) => SetTranTypeInvtMult(e.Row);

		protected virtual void EventHandler(AbstractEvents.IFieldUpdated<AMMTran, AMMTran.lastOper, bool?> e) => SetTranTypeInvtMult(e.Row);

		protected virtual void EventHandler(AbstractEvents.IFieldUpdated<AMMTran, AMMTran.qty, decimal?> e) => SetTranTypeInvtMult(e.Row);

		protected virtual void EventHandler(AbstractEvents.IFieldUpdated<AMMTran, AMMTran.isScrap, bool?> e) => SetTranTypeInvtMult(e.Row);

		protected virtual void EventHandler(AbstractEvents.IFieldUpdated<AMMTran, AMMTran.operationID, int?> e)
		{
			if (!string.IsNullOrWhiteSpace(e.Row?.ProdOrdID) && e.Row.OperationID != null)
				SetTranTypeInvtMult(e.Row);
		}

		#endregion
		#region AMMTranSplit
		protected override void SubscribeForSplitEvents()
		{
			base.SubscribeForSplitEvents();
			Base.FieldUpdated.AddAbstractHandler<AMMTranSplit, AMMTranSplit.invtMult, short>(EventHandler);
		}

		protected virtual void EventHandler(AbstractEvents.IFieldUpdated<AMMTranSplit, AMMTranSplit.invtMult, short?> e)
		{
			if (e.Row != null && LineCurrent != null && e.Row.LineNbr == LineCurrent.LineNbr)
				e.Row.TranType = e.Row.InvtMult < 1 ? AMTranType.Adjustment : AMTranType.Receipt;
		}

		protected override void EventHandler(AbstractEvents.IRowInserting<AMMTranSplit> e)
		{
			base.EventHandler(e);

			if (e.Row == null)
				return;

			var rowParent = PXParentAttribute.SelectParent<AMMTran>(e.Cache, e.Row);
			if (rowParent == null)
				return;

			e.Row.TranType = rowParent.TranType ?? e.Row.TranType;
			e.Row.InvtMult = AMTranType.InvtMult(e.Row.TranType, rowParent.Qty);
		}
		#endregion
		#endregion

		protected virtual bool IsNegativeMove(AMMTranSplit split) => IsNegativeMove(GetAMMTran(split));
		protected virtual bool IsNegativeMove(AMMTran line) => line?.InventoryID != null && line.Qty.GetValueOrDefault() < 0;

		protected virtual bool IsScrap(AMMTranSplit split) => IsScrap(GetAMMTran(split));
		protected virtual bool IsScrap(AMMTran line) => line?.InventoryID != null && line.IsScrap == true;

		protected virtual AMMTran GetAMMTran(AMMTranSplit split) => GetAMMTran(split.DocType, split.BatNbr, split.LineNbr.GetValueOrDefault());
		protected virtual AMMTran GetAMMTran(string docType, string batNbr, int lineNbr)
		{
			var line =
				(AMMTran)LineCache.Locate(new AMMTran()
				{
					DocType = docType,
					BatNbr = batNbr,
					LineNbr = lineNbr
				});

			if (line == null)
				line =
					SelectFrom<AMMTran>.
					Where<
						AMMTran.docType.IsEqual<@P.AsString.Fixed.ASCII>.
						And<AMMTran.batNbr.IsEqual<@AMP.AsUnicodeString>>.
						And<AMMTran.lineNbr.IsEqual<@P.AsInt>>>.
					View.Select(Base, docType, batNbr, lineNbr);

			return line;
		}

		protected virtual void AllowSplits(bool allow)
		{
			SplitCache.AllowInsert = allow && LineCache.AllowInsert;
			SplitCache.AllowUpdate = allow && LineCache.AllowUpdate;
		}

		protected virtual void SetTranTypeInvtMult(AMMTran line)
		{
			if (line == null)
				return;
#if DEBUG
			var tranTypeOld = line.TranType;
			var invtMultOld = line.InvtMult;
#endif
			var tranTypeNew = line.Qty.GetValueOrDefault() < 0 ?
				AMTranType.Adjustment : AMTranType.Receipt;
			var invtMultNew = (line.LastOper.GetValueOrDefault() || line.IsScrap == true) && line.Qty != 0m
				? AMTranType.InvtMult(tranTypeNew, line.Qty)
				: 0;

#if DEBUG
			AMDebug.TraceWriteMethodName($"TranType = {tranTypeNew} (old value = {tranTypeOld}); InvtMult = {invtMultNew} (old value = {invtMultOld})");
#endif
			var syncSplits = false;
			if (invtMultNew != line.InvtMult)
			{
				syncSplits |= line.InvtMult != null && invtMultNew != 0;
				LineCache.SetValueExt<AMMTran.invtMult>(line, invtMultNew);
			}

			if (tranTypeNew != line.TranType)
			{
				syncSplits |= line.TranType != null;
				LineCache.SetValueExt<AMMTran.tranType>(line, tranTypeNew);
			}

			if (syncSplits)
			{
				SyncSplitTranType(line);
			}
		}

		public override void CreateNumbers(AMMTran Row, decimal BaseQty) => base.CreateNumbers(Row, BaseQty);

		public override void CreateNumbers(AMMTran Row, decimal BaseQty, bool forceAutoNextNbr)
		{
			if (Row?.InventoryID == null) return;
			(var _, var lsClass) = ReadInventoryItem(Row.InventoryID);
			var isPreassignedLotSerialDefaulting = Row.IsLotSerialPreassigned == true && lsClass.LotSerTrack != INLotSerTrack.NotNumbered && lsClass.LotSerAssign != INLotSerAssign.WhenUsed;
			if(isPreassignedLotSerialDefaulting && lsClass.LotSerIssueMethod.Equals(INLotSerIssueMethod.UserEnterable) && string.IsNullOrEmpty(lsClass.LotSerFormatStr))
			{
				lsClass.LotSerFormatStr = "00000000";
			}
			base.CreateNumbers(Row, BaseQty, forceAutoNextNbr || isPreassignedLotSerialDefaulting);
			if (isPreassignedLotSerialDefaulting)
			{
				ProdItemSplitHelper.BuildPreassignNumbers(Base, Row, (AMMTranSplit)Row);
			}
		}

		public override void TruncateNumbers(AMMTran Row, decimal BaseQty)
		{
			base.TruncateNumbers(Row, BaseQty);
			if (Row.IsLotSerialPreassigned == true)
			{
				ProdItemSplitHelper.BuildPreassignNumbers(Base, Row, (AMMTranSplit)Row);
			}
		}

		[Obsolete("Moved to ProdItemSplitHelper as a generic method")]
		public void BuildPreassignNumbers(AMMTran Row)
		{
			Dictionary<string, (decimal? qty, DateTime? expireDate)> AssignedSplits = new Dictionary<string, (decimal? qty, DateTime? expireDate)>();
			foreach (AMProdItemSplit split in SelectFrom<AMProdItemSplit>.Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
			.And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>.View.Select(Base, Row.OrderType, Row.ProdOrdID))
			{
				if (split.QtyRemaining.GetValueOrDefault() > 0)
				{
					(decimal? qty, DateTime? expireDate) splitData = (qty: split.QtyRemaining, expireDate: split.ExpireDate);
					AssignedSplits.Add(split.LotSerialNbr, splitData);
				}
			}
			if (AssignedSplits.Count > 0)
			{
				foreach (AMMTranSplit detail in PXParentAttribute.SelectSiblings(SplitCache, (AMMTranSplit)Row, typeof(AMMTran)))
				{
					if (AssignedSplits.Count == 0)
                    {
						SplitCache.Delete(detail);
						continue;
					}
						
					if (AssignedSplits.ContainsKey(detail.LotSerialNbr) && AssignedSplits[detail.LotSerialNbr].qty > detail.Qty)
					{
						continue;
					}

					detail.LotSerialNbr = AssignedSplits.ElementAt(0).Key;
					if (detail.Qty >= AssignedSplits.ElementAt(0).Value.qty)
					{
						detail.Qty = AssignedSplits.ElementAt(0).Value.qty;
						if(AssignedSplits.ElementAt(0).Value.expireDate.HasValue)
						detail.ExpireDate = AssignedSplits.ElementAt(0).Value.expireDate;
					}
					AssignedSplits.Remove(detail.LotSerialNbr);
					SplitCache.MarkUpdated(detail);
				}
			}

		}
	}	
}

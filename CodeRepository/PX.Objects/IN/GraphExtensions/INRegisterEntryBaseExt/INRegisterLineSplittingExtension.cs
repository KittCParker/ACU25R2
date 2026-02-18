using System;

using PX.Common;
using PX.Data;
using PX.Objects.PO;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class INRegisterLineSplittingExtension<TRegisterGraph> : LineSplittingExtension<TRegisterGraph, INRegister, INTran, INTranSplit>
		where TRegisterGraph : INRegisterEntryBase
	{
		#region Configuration
		protected override Type SplitsToDocumentCondition => typeof(INTranSplit.FK.Register.SameAsCurrent);

		protected override Type LineQtyField => typeof(INTran.qty);

		public override INTranSplit LineToSplit(INTran line)
		{
			using (InvtMultModeScope(line))
			{
				INTranSplit ret = INTranSplit.FromINTran(line);
				//baseqty will be overriden in all cases but AvailabilityFetch
				ret.BaseQty = line.BaseQty - line.UnassignedQty;
				return ret;
			}
		}

		#endregion

		#region Initialization
		public override void Initialize()
		{
			base.Initialize();
			Base.RowSelected.AddAbstractHandler<INRegister>(EventHandler);
			Base.RowUpdated.AddAbstractHandler<INRegister>(EventHandler);
		}
		#endregion

		#region Event Handlers
		#region INRegister

		protected virtual void EventHandler(AbstractEvents.IRowSelected<INRegister> e)
		{
			LineCache.AdjustUI()
				.For<INTran.locationID>(a => a.Enabled = IsCorrectionMode || IsFullMode)
				.SameFor<INTran.lotSerialNbr>()
				.SameFor<INTran.expireDate>()
				.SameFor<INTran.reasonCode>()
				.SameFor<INTran.projectID>()
				.SameFor<INTran.taskID>()
				.SameFor<INTran.costCodeID>()
				.For<INTran.tranType>(a => a.Enabled = IsFullMode)
				.SameFor<INTran.branchID>()
				.SameFor<INTran.inventoryID>()
				.SameFor<INTran.subItemID>()
				.SameFor<INTran.siteID>()
				.SameFor<INTran.qty>()
				.SameFor<INTran.uOM>()
				.SameFor<INTran.unitPrice>()
				.SameFor<INTran.tranAmt>()
				.SameFor<INTran.unitCost>()
				.SameFor<INTran.tranCost>()
				.SameFor<INTran.tranDesc>();

			//Temporary crutch for INReceiptEntry.RowSelected()
			if (IsCorrectionMode && e.Row?.DocType == INDocType.Receipt && e.Row.TransferNbr != null && e.Row.OrigModule != GL.BatchModule.PO)
			{
				LineCache.AdjustUI()
					.For<INTran.qty>(a => a.Enabled = true);
			}

			SplitCache.AdjustUI()
				.For<INTranSplit.subItemID>(a => a.Enabled = IsCorrectionMode || IsFullMode)
				.SameFor<INTranSplit.qty>()
				.SameFor<INTranSplit.locationID>()
				.SameFor<INTranSplit.lotSerialNbr>()
				.SameFor<INTranSplit.expireDate>();

			if (e.Row?.DocType == INDocType.Transfer)
			{
				SplitCache.Adjust<INExpireDateAttribute>()
					.For<INTranSplit.expireDate>(a => a.ForceDisable = true);
				SplitCache.AdjustUI()
					.For<INTranSplit.expireDate>(a => a.Visible = false);
			}
		}

		protected virtual void EventHandler(AbstractEvents.IRowUpdated<INRegister> e)
		{
			if (e.Row.Hold != e.OldRow.Hold && e.Row.Hold == false)
			{
				foreach (INTran line in PXParentAttribute.SelectSiblings(LineCache, null, typeof(INRegister)))
				{
					if (Math.Abs(line.BaseQty.Value) >= 0.0000005m && (line.UnassignedQty >= 0.0000005m || line.UnassignedQty <= -0.0000005m))
					{
						LineCache.RaiseExceptionHandling<INTran.qty>(line, line.Qty, new PXSetPropertyException(Messages.BinLotSerialNotAssigned));
						LineCache.MarkUpdated(line, assertError: true);
					}
				}
			}
		} 
		#endregion
		#region INTran
		protected override void EventHandler(AbstractEvents.IRowSelected<INTran> e)
		{
			if (e.Row != null)
			{
				InventoryItem ii = InventoryItem.PK.Find(LineCache.Graph, e.Row.InventoryID);
				PXUIFieldAttribute.SetReadOnly<INTranSplit.inventoryID>(SplitCache, null, ii == null || !(ii.StkItem == false && (ii.KitItem ?? false)));
			}
		}

		protected override void EventHandler(AbstractEvents.IRowInserted<INTran> e)
		{
			if (e.Row.InvtMult != 0 || e.Row.TranType == INTranType.ReceiptCostAdjustment)
			{
				base.EventHandler(e);
			}
			else
			{
				//this piece of code supposed to support dropships and landed costs for dropships. ReceiptCostAdjustment is generated for landedcosts and ppv adjustments, so we need actual lotSerialNbr, thats why it has to stay
				e.Cache.SetValue<INTran.lotSerialNbr>(e.Row, null);
				e.Cache.SetValue<INTran.expireDate>(e.Row, null);
			}
		}

		protected override void EventHandler(AbstractEvents.IRowUpdated<INTran> e)
		{
			if (e.Row.InvtMult != 0)
			{
				if (Equals(e.Row.TranType, e.OldRow.TranType) == false)
				{
					e.Cache.SetDefaultExt<INTran.invtMult>(e.Row);

					foreach (INTranSplit split in PXParentAttribute.SelectSiblings(SplitCache, INTranSplit.FromINTran(e.Row), typeof(INTran)))
					{
						INTranSplit copy = PXCache<INTranSplit>.CreateCopy(split);

						split.TranType = e.Row.TranType;

						SplitCache.MarkUpdated(split, assertError: true);
						SplitCache.RaiseRowUpdated(split, copy);
					}
				}

				base.EventHandler(e);
			}
			else
			{
				bool nonStockPutAwayTransfer = e.Row.TranType == INTranType.Transfer &&
					POLineType.IsNonStockNonServiceNonDropShip(e.Row.POLineType);

				if (!nonStockPutAwayTransfer || !string.IsNullOrEmpty(e.Row.LotSerialNbr))
					e.Cache.SetValue<INTran.lotSerialNbr>(e.Row, null);

				e.Cache.SetValue<INTran.expireDate>(e.Row, null);
			}
		}

		protected override void EventHandler(AbstractEvents.IRowDeleted<INTran> e)
		{
			if (e.Row.InvtMult != 0)
				base.EventHandler(e);
		}

		protected override void EventHandler(AbstractEvents.IRowPersisting<INTran> e)
		{
			if (e.Operation.Command().IsIn(PXDBOperation.Insert, PXDBOperation.Update))
			{
				INRegister doc = PXParentAttribute.SelectParent<INRegister>(e.Cache, e.Row) ?? DocumentCurrent;

				if (doc.Hold == false && Math.Abs(e.Row.BaseQty.Value) >= 0.0000005m && (e.Row.UnassignedQty >= 0.0000005m || e.Row.UnassignedQty <= -0.0000005m))
					if (e.Cache.RaiseExceptionHandling<INTran.qty>(e.Row, e.Row.Qty, new PXSetPropertyException(Messages.BinLotSerialNotAssigned)))
						throw new PXRowPersistingException(typeof(INTran.qty).Name, e.Row.Qty, Messages.BinLotSerialNotAssigned);
			}

			base.EventHandler(e);
		}

		public override void EventHandlerQty(AbstractEvents.IFieldVerifying<INTran, IBqlField, decimal?> e)
		{
			if (e.NewValue < 0m)
				throw new PXSetPropertyException(CS.Messages.Entry_GE, PXErrorLevel.Error, 0);
		}
		#endregion
		#region INTranSplit
		protected override void SubscribeForSplitEvents()
		{
			base.SubscribeForSplitEvents();
			Base.FieldDefaulting.AddAbstractHandler<INTranSplit, INTranSplit.invtMult, short>(EventHandler);
			Base.FieldDefaulting.AddAbstractHandler<INTranSplit, INTranSplit.subItemID, int>(EventHandler);
			Base.FieldDefaulting.AddAbstractHandler<INTranSplit, INTranSplit.locationID, int>(EventHandler);
			Base.FieldDefaulting.AddAbstractHandler<INTranSplit, INTranSplit.lotSerialNbr, string>(EventHandler);
		}

		public override void EventHandler(AbstractEvents.IRowPersisting<INTranSplit> e)
		{
			base.EventHandler(e);

			if (e.Row != null && e.Operation.Command().IsIn(PXDBOperation.Insert, PXDBOperation.Update))
				if (e.Row.BaseQty != 0m && e.Row.LocationID == null)
					ThrowFieldIsEmpty<INTranSplit.locationID>(e.Cache, e.Row);
		}

		protected virtual void EventHandler(AbstractEvents.IFieldDefaulting<INTranSplit, INTranSplit.invtMult, short?> e)
		{
			if (LineCurrent != null && (e.Row == null || LineCurrent.LineNbr == e.Row.LineNbr))
			{
				using (InvtMultModeScope(LineCurrent))
				{
					e.NewValue = LineCurrent.InvtMult;
					e.Cancel = true;
				}
			}
		}

		protected virtual void EventHandler(AbstractEvents.IFieldDefaulting<INTranSplit, INTranSplit.subItemID, int?> e)
		{
			if (LineCurrent != null && (e.Row == null || LineCurrent.LineNbr == e.Row.LineNbr))
			{
				e.NewValue = LineCurrent.SubItemID;
				e.Cancel = true;
			}
		}

		protected virtual void EventHandler(AbstractEvents.IFieldDefaulting<INTranSplit, INTranSplit.locationID, int?> e)
		{
			if (LineCurrent != null && (e.Row == null || LineCurrent.LineNbr == e.Row.LineNbr))
			{
				e.NewValue = LineCurrent.LocationID;
				e.Cancel = true;
			}
		}

		protected virtual void EventHandler(AbstractEvents.IFieldDefaulting<INTranSplit, INTranSplit.lotSerialNbr, string> e)
		{
			PXResult<InventoryItem, INLotSerClass> item = ReadInventoryItem(e.Row.InventoryID);

			if (item != null)
			{
				if (e.Row.InvtMult == null)
					e.Cache.RaiseFieldDefaulting<INTranSplit.invtMult>(e.Row, out _);

				if (e.Row.TranType == null)
					e.Cache.RaiseFieldDefaulting<INTranSplit.tranType>(e.Row, out _);

				INLotSerTrack.Mode mode = GetTranTrackMode(e.Row, item);
				if (mode == INLotSerTrack.Mode.None || (mode & INLotSerTrack.Mode.Create) > 0)
				{
					ILotSerNumVal lotSerNum = ReadLotSerNumVal(item);
					foreach (INTranSplit lssplit in INLotSerialNbrAttribute.CreateNumbers<INTranSplit>(e.Cache, item, lotSerNum, mode, 1m))
					{
						e.NewValue = lssplit.LotSerialNbr;
						e.Cancel = true;
					}
				}
				//otherwise default via attribute
			}
		}
		#endregion
		#endregion

		public override void DefaultLotSerialNbr(INTranSplit split)
		{
			if (split.DocType == INDocType.Receipt && split.TranType == INTranType.Transfer
				|| !string.IsNullOrEmpty(split.OrigModule) && split.OrigModule != GL.BatchModule.IN)
				split.AssignedNbr = null;
			else
				base.DefaultLotSerialNbr(split);
		}

		protected override void SetLineQtyFromBase(INTran line)
		{
			if (line.UOM == line.OrigUOM && line.BaseQty == line.BaseOrigFullQty)
			{
				line.Qty = line.OrigFullQty;
				return;
			}

			base.SetLineQtyFromBase(line);
		}

		protected override void AppendSerialStatusCmdWhere(PXSelectBase<INLotSerialStatusByCostCenter> cmd, INTran Row, INLotSerClass lotSerClass)
		{
			if (Row.SubItemID != null)
				cmd.WhereAnd<Where<INLotSerialStatusByCostCenter.subItemID.IsEqual<INLotSerialStatusByCostCenter.subItemID.FromCurrent>>>();

			if (Row.LocationID != null)
			{
				cmd.WhereAnd<Where<INLotSerialStatusByCostCenter.locationID.IsEqual<INLotSerialStatusByCostCenter.locationID.FromCurrent>>>();
			}
			else
			{
				switch (Row.TranType)
				{
					case INTranType.Issue:
						cmd.WhereAnd<Where<INLocation.receiptsValid.IsEqual<True>>>();
						break;
					case INTranType.Transfer:
						cmd.WhereAnd<Where<INLocation.transfersValid.IsEqual<True>>>();
						break;
					default:
						cmd.WhereAnd<Where<INLocation.salesValid.IsEqual<True>>>();
						break;
				}
			}

			if (lotSerClass.IsManualAssignRequired == true)
			{
				if (string.IsNullOrEmpty(Row.LotSerialNbr))
					cmd.WhereAnd<Where<True.IsEqual<False>>>();
				else
					cmd.WhereAnd<Where<INLotSerialStatusByCostCenter.lotSerialNbr.IsEqual<INLotSerialStatusByCostCenter.lotSerialNbr.FromCurrent>>>();
			}
		}

		public override bool IsTrackSerial(INTranSplit split)
		{
			INLotSerClass readLotSerialClass() => ReadInventoryItem(split.InventoryID)?.GetItem<INLotSerClass>();

			if (split.TranType == INTranType.Issue && split.OrigModule == GL.BatchModule.PO
				&& readLotSerialClass()?.LotSerAssign == INLotSerAssign.WhenUsed)
			{
				return false;
			}
			else
			{
				return base.IsTrackSerial(split);
			}
		}

		protected override INLotSerTrack.Mode GetTranTrackMode(ILSMaster row, INLotSerClass lotSerClass)
		{
			if(row is INTranSplit line && line.TranType == INTranType.Issue && lotSerClass.LotSerAssign == INLotSerAssign.WhenUsed && line.OrigModule == GL.BatchModule.PO)
			{
				return INLotSerTrack.Mode.None;
			}

			return base.GetTranTrackMode(row, lotSerClass);
		}
	}
}

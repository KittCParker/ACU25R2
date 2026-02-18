using PX.Common;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System.Collections;

namespace PX.Objects.AM
{
	public class MaterialEntryExt : PXGraphExtension<MaterialEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public PXAction<AMBatch> split;
		[PXButton(CommitChanges = true, DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Split", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		public virtual IEnumerable Split(PXAdapter adapter)
		{
			if (Base.transactions.Current == null) return adapter.Get();

			var tran = Base.transactions.Current;
			ValidateSplit(tran);

			var newTran = SplitTransaction(tran);
			newTran = InsertNewSplit(newTran);

			var projectQty = GetProjectQtyOnHand(tran);
			var overflow = tran.Qty - projectQty;

			newTran.InventorySource = InventorySourceType.FreeStock;
			newTran.Qty = overflow;
			Base.transactions.Cache.Update(newTran);

			tran.Qty = projectQty;
			Base.transactions.Cache.Update(tran);

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<AMBatch> e)
		{
			if (e.Row == null) return;

			split.SetEnabled(e.Row.Status.IsIn(DocStatus.Balanced, DocStatus.Hold));
		}

		protected virtual void _(Events.RowSelected<AMMTran> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<AMMTran.inventorySource>(e.Cache, e.Row, IsInventorySourceEnabled(e.Row));
		}

		protected virtual void _(Events.FieldUpdated<AMMTran, AMMTran.inventoryID> e)
		{
			if (e.Row == null || e.NewValue == null || !e.ExternalCall) return;
			if (!IsInventorySourceEnabled(e.Row)) return;

			var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);
			if (inventoryItem == null) return;

			e.Cache.SetValueExt<AMMTran.inventorySource>(e.Row, inventoryItem.DefaultInventorySourceForProjects);
		}

		protected virtual void _(Events.RowInserted<AMMTran> e)
		{
			if (e.Row == null || e.Row.InventoryID == null || e.Row.InventorySource != null) return;
			if (!IsInventorySourceEnabled(e.Row)) return;

			var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);
			if (inventoryItem == null) return;

			e.Cache.SetValueExt<AMMTran.inventorySource>(e.Row, inventoryItem.DefaultInventorySourceForProjects);
		}

		protected virtual bool IsInventorySourceEnabled(AMMTran tran)
		{
			var project = PMProject.PK.Find(Base, tran.ProjectID);
			var prodItem = AMProdItem.PK.Find(Base, tran.OrderType, tran.ProdOrdID);
			if (project == null || prodItem == null) return false;

			return prodItem.UpdateProject == true
				&& project.AccountingMode.IsIn(ProjectAccountingModes.Valuated, ProjectAccountingModes.ProjectSpecific);
		}

		protected virtual void ValidateSplit(AMMTran tran)
		{
			var project = PMProject.PK.Find(Base, tran.ProjectID);
			var prodItem = AMProdItem.PK.Find(Base, tran.OrderType, tran.ProdOrdID);
			if (project == null)
				throw new PXException(PM.Messages.LineCannotBeSplit);

			if (tran.InventorySource != InventorySourceType.ProjectStock
				|| prodItem.UpdateProject != true
				|| project.AllowIssueFromFreeStock != true)
				throw new PXException(PM.Messages.LineCannotBeSplit);

			var projectQty = GetProjectQtyOnHand(tran);
			if (projectQty <= 0 || tran.Qty <= projectQty)
				throw new PXException(PM.Messages.LineCannotBeSplitQuantity);
		}

		protected virtual AMMTran SplitTransaction(AMMTran source)
		{
			AMMTran copy = (AMMTran)Base.transactions.Cache.CreateCopy(source);
			copy.LineNbr = null;
			copy.NoteID = null;
			copy.TranAmt = null;
			copy.Qty = null;
			copy.INDocType = null;
			copy.INBatNbr = null;
			copy.INLineNbr = null;

			return copy;
		}

		protected virtual AMMTran InsertNewSplit(AMMTran newLine)
		{
			if (string.IsNullOrEmpty(newLine.LotSerialNbr))
			{
				return Base.transactions.Insert(newLine);
			}
			else
			{
				using (Base.LineSplittingExt.SuppressedModeScope(true))
					return Base.transactions.Insert(newLine);
			}
		}

		protected virtual decimal? GetProjectQtyOnHand(AMMTran tran)
		{
			var availability = Base.ItemAvailabilityExt.FetchWithLineUOM(tran, tran.Released != true, tran.CostCenterID);
			return availability?.QtyOnHand;
		}

		public delegate void SetItemFieldsBaseMethod(PXCache cache, AMMTran ammTran, AMProdItem amProdItem, AMProdMatl amprodmatl);

		/// <summary>
		/// Extends <see cref="MaterialEntry.SetItemFields(PXCache, AMMTran, AMProdItem, AMProdMatl)"/>
		/// </summary>
		[PXOverride]
		public void SetItemFields(PXCache cache, AMMTran ammTran, AMProdItem amProdItem, AMProdMatl amprodmatl, SetItemFieldsBaseMethod baseMethod)
		{
			baseMethod?.Invoke(cache, ammTran, amProdItem, amprodmatl);

			if (amprodmatl == null) return;

            cache.SetValueExt<AMMTran.inventorySource>(ammTran, amprodmatl.InventorySource);
		}
	}
}

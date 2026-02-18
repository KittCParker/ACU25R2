using PX.Common;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections;
using System.Collections.Generic;

namespace PX.Objects.AM
{
	public abstract class VendorShipmentLineCostCenterExt : ProjectCostCenterBase<VendorShipmentEntry>,
														   IN.ICostCenterSupport<AMVendorShipLine>
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public PXAction<AMVendorShipment> split;
		[PXButton(CommitChanges = true, DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Split", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		public virtual IEnumerable Split(PXAdapter adapter)
		{
			if (Base.Transactions.Current == null) return adapter.Get();

			var tran = Base.Transactions.Current;
			ValidateSplit(tran);

			var newTran = SplitTransaction(tran);
			newTran = InsertNewSplit(newTran);

			var projectQty = GetProjectQtyOnHand(tran);
			var overflow = tran.Qty - projectQty;

			newTran.InventorySource = InventorySourceType.FreeStock;
			newTran.Qty = overflow;
			Base.Transactions.Cache.Update(newTran);

			tran.Qty = projectQty;
			Base.Transactions.Cache.Update(tran);

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<AMVendorShipment> e)
		{
			if (e.Row == null) return;

			split.SetEnabled(e.Row.Status.IsIn(DocStatus.Balanced, DocStatus.Hold));
		}

		protected virtual void _(Events.RowSelected<AMVendorShipLine> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<AMVendorShipLine.inventorySource>(e.Cache, e.Row, IsInventorySourceEnabled(e.Row));
		}

		public virtual void _(Events.FieldUpdated<AMVendorShipLine, AMVendorShipLine.prodOrdID> e)
		{
			if (e.Row == null) return;
			e.Cache.SetDefaultExt<AMVendorShipLine.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldUpdated<AMVendorShipLine, AMVendorShipLine.locationID> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project?.AccountingMode != ProjectAccountingModes.Linked)
				return;

			e.Cache.SetDefaultExt<AMVendorShipLine.inventorySource>(e.Row);
		}

		protected virtual void _(Events.FieldUpdated<AMVendorShipLine, AMVendorShipLine.inventoryID> e)
		{
			if (e.Row == null || e.NewValue == null || !e.ExternalCall) return;
			if (!IsInventorySourceEnabled(e.Row)) return;

			e.Cache.SetDefaultExt<AMVendorShipLine.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldDefaulting<AMVendorShipLine, AMVendorShipLine.inventorySource> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project == null || project.NonProject == true) return;

			if (project.AccountingMode == ProjectAccountingModes.Linked)
			{
				e.NewValue = IsProjectLocation(e.Row.LocationID)
					? InventorySourceType.ProjectStock
					: InventorySourceType.FreeStock;
				return;
			}
			else
			{
				var prodItem = AMProdItem.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID);
				if (prodItem?.UpdateProject != true)
				{
					e.NewValue = InventorySourceType.FreeStock;
					return;
				}
			}

			var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);

			var inventorySource = InventorySourceType.ProjectStock;
			if (inventoryItem != null)
				inventorySource = inventoryItem.DefaultInventorySourceForProjects;

			e.NewValue = inventorySource;
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(AMVendorShipLine.siteID);
			yield return typeof(AMVendorShipLine.projectID);
			yield return typeof(AMVendorShipLine.taskID);
			yield return typeof(AMVendorShipLine.inventorySource);
		}

		public bool IsSpecificCostCenter(AMVendorShipLine line) =>
			line.InventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="line"></param>
		/// <returns></returns>
		public virtual int GetCostCenterID(AMVendorShipLine line)
		{
			return (int)FindOrCreateCostCenter(line.SiteID, line.ProjectID, line.TaskID).CostCenterID;
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="line"></param>
		/// <returns></returns>
		public virtual INCostCenter GetCostCenter(AMVendorShipLine line)
		{
			return FindOrCreateCostCenter(line.SiteID, line.ProjectID, line.TaskID);
		}

		protected virtual bool IsInventorySourceEnabled(AMVendorShipLine tran)
		{
			var project = PMProject.PK.Find(Base, tran.ProjectID);
			if (project == null) return false;

			return tran.UpdateProject == true
				&& project.AccountingMode.IsIn(ProjectAccountingModes.Valuated, ProjectAccountingModes.ProjectSpecific);
		}

		protected virtual void ValidateSplit(AMVendorShipLine tran)
		{
			var project = PMProject.PK.Find(Base, tran.ProjectID);
			if (project == null) throw new PXException(PM.Messages.LineCannotBeSplit);

			if (tran.InventorySource != InventorySourceType.ProjectStock
				|| tran.UpdateProject != true
				|| project.AllowIssueFromFreeStock != true)
				throw new PXException(PM.Messages.LineCannotBeSplit);

			var projectQty = GetProjectQtyOnHand(tran);
			if (projectQty <= 0 || tran.Qty <= projectQty)
				throw new PXException(PM.Messages.LineCannotBeSplitQuantity);
		}


		protected virtual AMVendorShipLine SplitTransaction(AMVendorShipLine source)
		{
			AMVendorShipLine copy = (AMVendorShipLine)Base.Transactions.Cache.CreateCopy(source);
			copy.LineNbr = null;
			copy.NoteID = null;
			copy.Qty = null;

			return copy;
		}

		protected virtual AMVendorShipLine InsertNewSplit(AMVendorShipLine newLine)
		{
			if (string.IsNullOrEmpty(newLine.LotSerialNbr))
			{
				return Base.Transactions.Insert(newLine);
			}
			else
			{
				using (Base.LineSplittingExt.SuppressedModeScope(true))
					return Base.Transactions.Insert(newLine);
			}
		}

		protected virtual decimal? GetProjectQtyOnHand(AMVendorShipLine tran)
		{
			var availabilityExt = Base.FindImplementation<AMVendorShipmentItemAvailabilityExtension>();
			var availability = availabilityExt?.FetchWithLineUOM(tran, tran.Released != true, tran.CostCenterID);
			return availability?.QtyOnHand;
		}
	}
}

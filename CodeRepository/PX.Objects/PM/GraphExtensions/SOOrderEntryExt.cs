using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.Objects.CR;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
    public class SOOrderEntryExt : ProjectCostCenterBase<SOOrderEntry>, IN.ICostCenterSupport<SOLine>
	{
		public int SortOrder => 200;


		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public PXAction<SOOrder> reopenOrder;
		[PXButton(CommitChanges = true), PXUIField(
			DisplayName = SOOrderEntryActionsAttribute.DisplayNames.ReopenOrder,
			MapEnableRights = PXCacheRights.Select,
			MapViewRights = PXCacheRights.Select)]
		public virtual IEnumerable ReopenOrder(PXAdapter adapter)
		{
			var project = PMProject.PK.Find(Base, Base.Document.Current?.ProjectID);
			if (project?.Status == ProjectStatus.Closed)
				throw new PXException(PXMessages.LocalizeFormat(Messages.ClosedProject, project.ContractCD.Trim()));

			return Base.reopenOrder.Press(adapter);
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(SOLine.isSpecialOrder);
			yield return typeof(SOLine.siteID);
			yield return typeof(SOLine.projectID);
			yield return typeof(SOLine.taskID);
			yield return typeof(SOLine.inventorySource);
		}

		public bool IsSpecificCostCenter(SOLine line)
			=> line.IsSpecialOrder != true
			&& line.InventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		public virtual int GetCostCenterID(SOLine tran)
		{
			var projectId = tran.ProjectID ?? Base.Document.Current?.ProjectID;
			return (int)FindOrCreateCostCenter(tran.SiteID, projectId, tran.TaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(SOLine tran)
		{
			var projectId = tran.ProjectID ?? Base.Document.Current?.ProjectID;
			return FindOrCreateCostCenter(tran.SiteID, projectId, tran.TaskID);
		}

		protected virtual void _(Events.RowSelected<SOLine> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			var isInventorySourceEnabled = e.Row.InventoryID != null
				&& e.Row.IsSpecialOrder != true
				&& project?.AllowIssueFromFreeStock == true;

			PXUIFieldAttribute.SetEnabled<SOLine.inventorySource>(e.Cache, null, isInventorySourceEnabled);

			e.Cache.Adjust<InventorySourceType.ListAttribute>(e.Row)
				.For<SOLine.inventorySource>(a => a.AllowSpecialOrders = e.Row.IsSpecialOrder == true);
			e.Cache.GetAttributes<SOLine.inventorySource>(e.Row).OfType<InventorySourceType.ListAttribute>()
				.FirstOrDefault()?.SetValues(e.Cache, e.Row);
		}

		protected virtual void _(Events.RowUpdated<SOOrder> e)
		{
			if (e.Row == null) return;

			if (!e.Cache.ObjectsEqual<SOOrder.projectID>(e.Row, e.OldRow))
			{
				foreach (SOLine tran in Base.Transactions.Select())
				{
					tran.ProjectID = e.Row.ProjectID;
					Base.Transactions.Update(tran);
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<SOLine, SOLine.salesAcctID> e)
		{
			if (e.Row == null || e.Row.ProjectID == null || e.Row.TaskID == null) return;
			if (ProjectDefaultAttribute.IsNonProject(e.Row.ProjectID)) return;

			var account = Account.PK.Find(Base, e.NewValue as int?);
			if (account != null && account.AccountGroupID == null)
			{
				var exception = new PXSetPropertyException(Messages.NoAccountGroup, PXErrorLevel.Warning, account.AccountCD);
				e.Cache.RaiseExceptionHandling<SOLine.salesAcctID>(e.Row, e.NewValue, exception);
			}
		}

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.salesAcctID> e)
		{
			if (e.Row == null || e.Row.TaskID != null) return;
			if (Base.IsCopyPasteContext) return;

			e.Cache.SetDefaultExt<SOLine.taskID>(e.Row);
		}

		protected virtual void _(Events.RowInserted<SOLine> e)
		{
			if (e.Row?.ProjectID == null)
				return;

			e.Cache.SetDefaultExt<SOLine.inventorySource>(e.Row);
		}

		// preventing inconsistent row during import
		protected virtual void _(Events.RowUpdated<SOLine> e)
		{
			if (e.OldRow == null || e.Row?.ProjectID == null)
				return;

			if (e.OldRow.ProjectID != e.Row.ProjectID
				|| e.OldRow.InventoryID != e.Row.InventoryID
				|| e.OldRow.POCreate != e.Row.POCreate
				|| e.OldRow.IsSpecialOrder != e.Row.IsSpecialOrder)
			{
				e.Cache.SetDefaultExt<SOLine.inventorySource>(e.Row);
			}
		}

		protected virtual void _(Events.FieldVerifying<SOLine, SOLine.inventorySource> e)
		{
			if (e.Row == null || e.NewValue == null) return;

			if ((string)e.NewValue == InventorySourceType.ProjectStock)
			{
				var isAllocated = Base.splits.Select().Any(x => ((SOLineSplit)x).IsAllocated == true);
				if (isAllocated)
					throw new PXSetPropertyException<SOLine.inventorySource>(PM.Messages.FreeStockCannotBeSelectedAllocation);

				return;
			}

			if ((string)e.NewValue == InventorySourceType.FreeStock && !ProjectDefaultAttribute.IsNonProject(e.Row.ProjectID))
			{
				if (e.Row.POCreate == true)
					throw new PXSetPropertyException<SOLine.inventorySource>(Messages.FreeStockCannotBeSelectedProduction);

				var project = PMProject.PK.Find(Base, e.Row.ProjectID);
				if (project != null && project.AccountingMode != ProjectAccountingModes.Linked && project.AllowIssueFromFreeStock != true)
					throw new PXSetPropertyException<SOLine.inventorySource>(Messages.FreeStockCannotBeUsedAllowIssueCleared);
			}
		}

        protected virtual void _(Events.FieldDefaulting<SOLine, SOLine.inventorySource> e)
        {
            if (e.Row == null) return;

            if (e.Row.IsSpecialOrder == true)
            {
                e.NewValue = InventorySourceType.SpecialStock;
                return;
            }

            var project = PMProject.PK.Find(Base, e.Row.ProjectID);
            if (project == null || project.NonProject == true)
            {
                e.NewValue = InventorySourceType.FreeStock;
                return;
            }

            var allowIssueFromFreeStock = project.AllowIssueFromFreeStock;
            if (e.Row.POCreate == true || allowIssueFromFreeStock != true)
            {
                e.NewValue = InventorySourceType.ProjectStock;
                return;
            }

            var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);
            e.NewValue = inventoryItem?.DefaultInventorySourceForProjects ?? InventorySourceType.FreeStock;
        }

        protected virtual void RecalculateInventorySource(SOLine line)
		{
			var cache = Base.Transactions.Cache;
			var project = PMProject.PK.Find(Base, line.ProjectID);

			if (line.IsSpecialOrder == true)
			{
				cache.SetValueExt<SOLine.inventorySource>(line, InventorySourceType.SpecialStock);
				return;
			}

			if (project?.NonProject == true)
			{
				cache.SetValueExt<SOLine.inventorySource>(line, InventorySourceType.FreeStock);
				return;
			}

			var allowIssueFromFreeStock = project?.AllowIssueFromFreeStock;
			if (line.POCreate == true || allowIssueFromFreeStock != true)
			{
				cache.SetValueExt<SOLine.inventorySource>(line, InventorySourceType.ProjectStock);
				return;
			}

			var inventoryItem = InventoryItem.PK.Find(Base, line.InventoryID);
			if (inventoryItem == null) return;

			cache.SetValueExt<SOLine.inventorySource>(line, inventoryItem.DefaultInventorySourceForProjects);
		}

		protected virtual void _(Events.FieldDefaulting<SOOrder, SOOrder.projectID> e)
		{
			if (e.Cancel)
				return;

			if (e.Row.CustomerID != null && e.Row.CustomerLocationID != null)
			{
				Location location = Location.PK.Find(this.Base, e.Row.CustomerID, e.Row.CustomerLocationID);

				if (location?.CDefProjectID != null)
					e.NewValue = location.CDefProjectID;
			}

			if (e.NewValue == null)
				e.NewValue = e.Row.ProjectID;

		}

		public virtual void _(Events.FieldVerifying<SOOrder, SOOrder.projectID> e)
		{
			PMProject project = PXSelect<PMProject>.Search<PMProject.contractID>(Base, e.NewValue);
			if (project != null && project.NonProject != true)
			{
				if (e.Row.CustomerID != project.CustomerID)
				{
					e.Cache.RaiseExceptionHandling<SOOrder.projectID>(e.Row, e.NewValue,
						new PXSetPropertyException<SOOrder.projectID>(PM.Warnings.ProjectCustomerDontMatchTheDocument, PXErrorLevel.Warning));
				}
			}
		}

	}
}

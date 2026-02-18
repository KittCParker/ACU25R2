using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	public class INIssueEntryExt : ProjectCostCenterSupport<INIssueEntry>
	{
		public PXSetupOptional<PMSetup> Setup;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected virtual bool IsPMVisible => Setup.Current?.VisibleInIN == true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<
			Brackets<
				INTran.tranType.FromCurrent.IsNotIn<INTranType.issue, INTranType.invoice, INTranType.debitMemo>
				.Or<INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.freeStock>>>
			.Or<PMProject.accountingMode.IsNotEqual<ProjectAccountingModes.linked>>
			.Or<PMProject.nonProject.IsEqual<True>>>),
			Messages.FreeStockCannotBeUsedForProjectInventoryTracking,
			typeof(PMProject.contractCD),
			SuppressVerify = true)]
		[PXRestrictor(typeof(Where<
			Brackets<
				INTran.tranType.FromCurrent.IsNotIn<INTranType.issue, INTranType.invoice, INTranType.debitMemo>
				.Or<INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.freeStock>>>
			.Or<PMProject.accountingMode.IsEqual<ProjectAccountingModes.linked>>
			.Or<PMProject.allowIssueFromFreeStock.IsEqual<True>>
			.Or<PMProject.nonProject.IsEqual<True>>>),
			Messages.FreeStockCannotBeUsedAllowIssueCleared, typeof(PMProject.contractCD))]
		[PXRestrictor(typeof(Where<
			Brackets<
				INTran.tranType.FromCurrent.IsNotIn<INTranType.return_, INTranType.creditMemo>
				.Or<INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.freeStock>>>
			.Or<PMProject.nonProject.IsEqual<True>>>),
			Messages.FreeStockCannotBeUsedTransactionType,
			SuppressVerify = true)]
		[PXRestrictor(typeof(Where<
			INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.projectStock>
			.Or<PMProject.nonProject.IsNotEqual<True>>>),
			Messages.ProjectStockCannotBeUsed)]
		protected override void _(Events.CacheAttached<INTran.projectID> e)
		{
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.tranType> e)
		{
			if (e.Row == null || e.Row.InventorySource != InventorySourceType.FreeStock) return;
			if (e.NewValue == null || e.NewValue.IsNotIn(INTranType.Return, INTranType.CreditMemo)) return;

			e.Cache.SetDefaultExt<INTran.projectID>(e.Row);
			e.Cache.SetDefaultExt<INTran.taskID>(e.Row);
			e.Cache.SetDefaultExt<INTran.costCodeID>(e.Row);

			foreach (INTranSplit split in Base.splits.Select())
			{
				Base.splits.Cache.SetDefaultExt<INTranSplit.projectID>(split);
				Base.splits.Cache.SetDefaultExt<INTranSplit.taskID>(split);
			}
		}

		protected override void _(Events.FieldDefaulting<INTran, INTran.projectID> e)
		{
			base._(e);
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (PM.ProjectAttribute.IsPMVisible(BatchModule.IN))
			{
				if (row.LocationID != null)
				{
					PXResultset<INLocation> result = PXSelectReadonly2<INLocation,
						LeftJoin<PMProject, On<PMProject.contractID, Equal<INLocation.projectID>>>,
						Where<INLocation.siteID, Equal<Required<INLocation.siteID>>,
						And<INLocation.locationID, Equal<Required<INLocation.locationID>>>>>.Select(Base, row.SiteID, row.LocationID);

					foreach (PXResult<INLocation, PMProject> res in result)
					{
						PMProject project = (PMProject)res;
						if (project != null && project.ContractCD != null && project.VisibleInIN == true)
						{
							e.NewValue = project.ContractCD;
							return;
						}
					}
				}
			}
		}

		protected override void _(Events.FieldVerifying<INTran, INTran.projectID> e)
		{
			if (e.ExternalCall && e.NewValue != null && e.NewValue is int?)
			{
				PMProject project = PMProject.PK.Find(Base, (int?)e.NewValue);
				if (project != null && project.NonProject != true && project.AccountingMode == ProjectAccountingModes.Linked)
				{
					if (e.Row.LocationID != null)
					{
						INLocation location = INLocation.PK.Find(Base, e.Row.LocationID);
						if (location != null)
						{
							if (location.ProjectID != project.ContractID &&
								(location.ProjectID != null || PXAccess.FeatureInstalled<FeaturesSet.materialManagement>()))
							{
								var ex = new PXSetPropertyException<INTran.projectID>(Messages.LinkedProjectNotValid, PXErrorLevel.Error, project.ContractCD, location.LocationCD);
								ex.ErrorValue = project.ContractCD;

								throw ex;
							}
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.taskID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (PM.ProjectAttribute.IsPMVisible(BatchModule.IN))
			{
				if (row.LocationID != null)
				{
					PXResultset<INLocation> result = PXSelectReadonly2<INLocation,
						LeftJoin<PMTask, On<PMTask.projectID, Equal<INLocation.projectID>, And<PMTask.taskID, Equal<INLocation.taskID>>>>,
						Where<INLocation.siteID, Equal<Required<INLocation.siteID>>,
						And<INLocation.locationID, Equal<Required<INLocation.locationID>>>>>.Select(Base, row.SiteID, row.LocationID);

					foreach (PXResult<INLocation, PMTask> res in result)
					{
						PMTask task = (PMTask)res;
						INLocation location = (INLocation)res;
						if (task != null && task.TaskCD != null && task.VisibleInIN == true && task.ProjectID == row.ProjectID && location.ProjectID != null && row.ProjectID == location.ProjectID)
						{
							e.NewValue = task.TaskCD;
							return;
						}
					}

				}
			}
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.locationID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (e.ExternalCall == true)
			{
				if (IsProjectLocation((int?)e.NewValue))
					e.Cache.SetValue<INTran.inventorySource>(e.Row, InventorySourceType.ProjectStock);
				e.Cache.SetDefaultExt<INTran.projectID>(e.Row); //will set pending value for TaskID to null if project is changed. This is the desired behavior for all other screens.
				if (e.Cache.GetValuePending<INTran.taskID>(e.Row) == null) //To redefault the TaskID in currecnt screen - set the Pending value from NULL to NOTSET
					e.Cache.SetValuePending<INTran.taskID>(e.Row, PXCache.NotSetValue);
				e.Cache.SetDefaultExt<INTran.taskID>(e.Row);
			}
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.reasonCode> e)
		{
			INTran row = e.Row as INTran;
			if (row != null)
			{
				ReasonCode reasoncd = ReasonCode.PK.Find(Base, (string)e.NewValue);

				if (reasoncd != null && row.ProjectID != null && !ProjectDefaultAttribute.IsNonProject(row.ProjectID))
				{
					PX.Objects.GL.Account account = PXSelect<PX.Objects.GL.Account, Where<PX.Objects.GL.Account.accountID, Equal<Required<PX.Objects.GL.Account.accountID>>>>.Select(Base, reasoncd.AccountID);
					if (account != null && account.AccountGroupID == null)
					{
						e.Cache.RaiseExceptionHandling<INTran.reasonCode>(e.Row, account.AccountCD, new PXSetPropertyException(PM.Messages.NoAccountGroup, PXErrorLevel.Warning, account.AccountCD));
					}
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTranSplit, INTranSplit.projectID> e)
		{
			INTran parent = PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(INTran)) as INTran;
			if (parent != null)
			{
				e.NewValue = parent.ProjectID;
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTranSplit, INTranSplit.taskID> e)
		{
			INTran parent = PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(INTran)) as INTran;
			if (parent != null)
			{
				e.NewValue = parent.TaskID;
			}
		}

		protected virtual void _(Events.RowSelected<INRegister> e)
		{
			if (e.Row == null)
				return;

			PXUIFieldAttribute.SetVisible<INTran.projectID>(Base.transactions.Cache, null, IsPMVisible);
			PXUIFieldAttribute.SetVisible<INTran.taskID>(Base.transactions.Cache, null, IsPMVisible);
		}

		/// Overrides <seealso cref="INRegisterEntryBase.IsProjectTaskEnabled(INTran)"/>
		[PXOverride]
		public (bool? Project, bool? Task) IsProjectTaskEnabled(INTran row,
			Func<INTran, (bool? Project, bool? Task)> base_IsProjectTaskEnabled)
		{
			var result = base_IsProjectTaskEnabled(row);

			LinkedInfo info = GetLinkedInfo(row.LocationID);
			return ((result.Project ?? true) && !info.IsLinked, (result.Task ?? true) && !info.IsTaskRestricted);
		}

		protected virtual void _(Events.RowSelected<INTran> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<INTran.inventorySource>(Base.transactions.Cache, e.Row, !IsProjectLocation(e.Row.LocationID));
		}

		public override void ValidateForPersisting(INTran tran)
		{
			ValidateProjectLayerFields(tran);

			PMProject project = PMProject.PK.Find(Base, tran.ProjectID);
			if (project.AccountingMode == ProjectAccountingModes.Linked)
			{
				if (project.NonProject == true && tran.InventorySource == InventorySourceType.ProjectStock)
				{
					Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project.ContractCD,
						new PXSetPropertyException(tran, Messages.ProjectStockCannotBeUsed, PXErrorLevel.Error));
					throw new PXRowPersistingException(nameof(INTran.projectID), tran.ProjectID,
						Messages.ProjectStockCannotBeUsed, project.ContractCD);
				}

				CheckForSingleLocation(Base.Caches<INTran>(), tran);
				CheckLocationTaskRule(Base.Caches<INTran>(), tran);

				return;
			}

			if (tran.InventorySource == InventorySourceType.FreeStock)
			{
				if (project.AllowIssueFromFreeStock != true)
				{
					Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project.ContractCD,
						new PXSetPropertyException(tran, Messages.FreeStockCannotBeUsedAllowIssueCleared, PXErrorLevel.Error));
					throw new PXRowPersistingException(nameof(INTran.projectID), tran.ProjectID,
						Messages.FreeStockCannotBeUsedAllowIssueCleared, project.ContractCD);
				}

				if (tran.TranType.IsIn(INTranType.Return, INTranType.CreditMemo) && project.NonProject != true)
				{
					Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project.ContractCD,
						new PXSetPropertyException(tran, Messages.FreeStockCannotBeUsedTransactionType, PXErrorLevel.Error));
					throw new PXRowPersistingException(nameof(INTran.projectID), tran.ProjectID,
						Messages.FreeStockCannotBeUsedTransactionType, project.ContractCD);
				}
			}
		}

		protected virtual void CheckLocationTaskRule(PXCache sender, INTran row)
		{
			if (row.TaskID != null)
			{
				INLocation selectedLocation = INLocation.PK.Find(sender.Graph, row.LocationID);

				if (selectedLocation != null && selectedLocation.TaskID != row.TaskID && (selectedLocation.TaskID != null || selectedLocation.ProjectID != null))
				{
					sender.RaiseExceptionHandling<INTran.locationID>(row, selectedLocation.LocationCD,
						new PXSetPropertyException(IN.Messages.LocationIsMappedToAnotherTask, PXErrorLevel.Warning));

				}
			}

		}

		protected virtual void CheckForSingleLocation(PXCache sender, INTran row)
		{
			if (row.TaskID != null && row.LocationID == null && row.Qty != 0)
			{
				InventoryItem item = InventoryItem.PK.Find(sender.Graph, row.InventoryID);
				if (item != null && item.StkItem == true && !PO.POLineType.IsProjectDropShip(row.POLineType) && row.LocationID == null)
				{
					sender.RaiseExceptionHandling<INTran.locationID>(row, null, new PXSetPropertyException(IN.Messages.RequireSingleLocation));
				}
			}
		}

		private LinkedInfo GetLinkedInfo(int? locationID)
		{
			LinkedInfo result = new LinkedInfo();
			if (locationID != null)
			{
				INLocation location = INLocation.PK.Find(Base, locationID);
				if (location != null && location.ProjectID != null)
				{
					PMProject project = PMProject.PK.Find(Base, location.ProjectID);
					if (project != null)
					{
						result.IsLinked = project.AccountingMode == ProjectAccountingModes.Linked;
						result.IsTaskRestricted = location.TaskID != null;
					}
				}
			}

			return result;
		}

		private struct LinkedInfo
		{
			public bool IsLinked;
			public bool IsTaskRestricted;
		}

	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SiteStatusLookup : INSiteStatusLookupExt<INIssueEntry>
	{
		protected override bool IsAddItemEnabled(INRegister doc) => LSSelect.AllowDelete;

		protected override INTran InitTran(INTran newTran, INSiteStatusSelected siteStatus)
		{
			INTran tran = base.InitTran(newTran, siteStatus);

			Base.Caches<INTran>().SetDefaultExt<INTran.projectID>(tran);
			Base.Caches<INTran>().SetDefaultExt<INTran.taskID>(tran);

			return tran;
		}
	}
}

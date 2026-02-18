using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Objects.PM.MaterialManagement
{
    public class INAdjustmentEntrySplitMaterialExt : PXGraphExtension<INAdjustmentEntrySplit, INAdjustmentEntry>
    {
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
		}

		/// Overrides <seealso cref="INAdjustmentEntrySplit.SplitTransaction(INTran)"/>
		[PXOverride]
		public INTran SplitTransaction(INTran source,
			Func<INTran, INTran> base_SplitTransaction)
		{
			if (source.ProjectID == ProjectDefaultAttribute.NonProject() ||
				source.TaskID != null)
			{
				INTran newTran = base_SplitTransaction(source);
								
				if (source.Qty < 0)
				{
					IStatus availability = Base.FindImplementation<GraphExtensions.ItemAvailability.INAdjustmentItemAvailabilityProjectExtension>()
						.FetchWithBaseUOMProject(source, false, source.CostCenterID);
					decimal overflow = source.Qty.GetValueOrDefault() + availability.QtyOnHand.GetValueOrDefault();
					if (overflow < 0)
					{
						source.Qty = -availability.QtyOnHand;
						Base.transactions.Update(source);

						newTran.Qty = overflow;
					}
				}

				return newTran;
			}

			return null;
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.projectID> e)
        {
			if (!string.IsNullOrEmpty(e.Row.PIID) && 
				GetAccountingMode((int?)e.NewValue) == ProjectAccountingModes.ProjectSpecific &&
				e.ExternalCall == true)
            {
				var ex = new PXSetPropertyException(Messages.SpecificProjectNotSupported);
				PMProject project = PMProject.PK.Find(Base, (int?)e.NewValue);
				ex.ErrorValue = project.ContractCD;

				throw ex;
            }
        }

		/// Overrides <seealso cref="INRegisterEntryBase.IsProjectTaskEnabled(INTran)"/>
		[PXOverride]
		public (bool? Project, bool? Task) IsProjectTaskEnabled(INTran row,
			Func<INTran, (bool? Project, bool? Task)> base_IsProjectTaskEnabled)
		{
			var result = base_IsProjectTaskEnabled(row);

			if (!string.IsNullOrEmpty(row.PIID))
			{
				string mode = GetAccountingMode(row.ProjectID);

				return ((result.Project ?? true) && mode != ProjectAccountingModes.ProjectSpecific,
					(result.Task ?? true) && mode != ProjectAccountingModes.ProjectSpecific);
			}

			return result;
		}

		protected string GetAccountingMode(int? projectID)
		{
			if (projectID != null)
			{
				PMProject project = PMProject.PK.Find(Base, projectID);
				if (project != null && project.NonProject != true)
				{
					return project.AccountingMode;
				}
			}

			return ProjectAccountingModes.Valuated;
		}

		/// Overrides <seealso cref="INAdjustmentEntrySplit.InsertNewSplit(INTran)"/>
		[PXOverride]
		public INTran InsertNewSplit(INTran newLine,
			Func<INTran, INTran> base_InsertNewSplit)
        {
			INTran tran = base_InsertNewSplit(newLine);
			if (GetAccountingMode(tran.ProjectID) != ProjectAccountingModes.ProjectSpecific)
			{
				tran.ProjectID = null;
				tran.TaskID = null;
			}

			return tran;
        }
	} 
}

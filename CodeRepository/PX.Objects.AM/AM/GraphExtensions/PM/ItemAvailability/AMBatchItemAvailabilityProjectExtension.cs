using PX.Data;
using PX.Objects.AM;
using PX.Objects.IN;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability
{
	public abstract class AMBatchItemAvailabilityProjectExtension<TBatchGraph, TBatchItemAvailExt> : ItemAvailabilityProjectExtension<TBatchGraph, TBatchItemAvailExt, AMMTran, AMMTranSplit>
		where TBatchGraph : AMBatchEntryBase
		where TBatchItemAvailExt : AMBatchItemAvailabilityExtension<TBatchGraph>
	{
		/// <summary>
		/// Get the Project specific availability status.
		/// </summary>
		/// <param name="line">Transaction line</param>
		/// <returns>Project status string</returns>
		protected override string GetStatusProject(AMMTran line)
		{
			string status = null;

			if (line.InventorySource == InventorySourceType.FreeStock)
				return status;

			bool excludeCurrent = line?.Released != true;

			PMProject project;
			if (ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out project)
				&& project.AccountingMode != ProjectAccountingModes.Linked)
			{
				if (FetchWithLineUOM(line, excludeCurrent, CostCenter.FreeStock) is IStatus availability &&
						FetchWithLineUOMProject(line, excludeCurrent, line.CostCenterID) is IStatus availabilityProject)
				{
					status = FormatStatusProject(availability, availabilityProject, line.UOM?.Trim());
					Check(line, line.CostCenterID);
				}
			}

			return status;
		}

		/// <summary>
		/// Format the status message
		/// </summary>
		/// <param name="availability">Availability record</param>
		/// <param name="availabilityProject">Availability for project record</param>
		/// <param name="uom">Unit of measure</param>
		/// <returns>Formatted availability string</returns>
		private string FormatStatusProject(IStatus availability, IStatus availabilityProject, string uom)
		{
			return PXMessages.LocalizeFormatNoPrefixNLA(
				IN.Messages.Availability_ActualInfo_Project,
				uom,
				FormatQty(availabilityProject.QtyOnHand),
				FormatQty(availabilityProject.QtyAvail),
				FormatQty(availabilityProject.QtyHardAvail),
				FormatQty(availabilityProject.QtyActual),
				FormatQty(availabilityProject.QtyOnHand + availability.QtyOnHand),
				FormatQty(availabilityProject.QtyAvail + availability.QtyAvail),
				FormatQty(availabilityProject.QtyHardAvail + availability.QtyHardAvail),
				FormatQty(availabilityProject.QtyActual + availability.QtyActual));
		}
	}

	[PXProtectedAccess(typeof(MaterialEntry.ItemAvailabilityExtension))]
	public abstract class MaterialEntry_ItemAvailabilityProjectExtension
		: AMBatchItemAvailabilityProjectExtension<MaterialEntry, MaterialEntry.ItemAvailabilityExtension>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
	}

	[PXProtectedAccess(typeof(MoveEntry.ItemAvailabilityExtension))]
	public abstract class MoveEntry_ItemAvailabilityProjectExtension
		: AMBatchItemAvailabilityProjectExtension<MoveEntry, MoveEntry.ItemAvailabilityExtension>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
	}

	[PXProtectedAccess(typeof(LaborEntry.ItemAvailabilityExtension))]
	public abstract class LaborEntry_ItemAvailabilityProjectExtension
		: AMBatchItemAvailabilityProjectExtension<LaborEntry, LaborEntry.ItemAvailabilityExtension>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
	}
}

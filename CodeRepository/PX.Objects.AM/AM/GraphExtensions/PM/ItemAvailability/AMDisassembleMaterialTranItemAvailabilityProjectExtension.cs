using PX.Data;
using PX.Objects.AM;
using PX.Objects.IN;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability
{
	// TODO: ensure this class is even needed - could project availability be used in DisassemblyEntry?
	// if yes, then the GetStatusProject's meaningful implementation is missing, otherwise this class should be removed
	[PXProtectedAccess(typeof(AMDisassembleMaterialTranItemAvailabilityExtension))]
	public abstract class AMDisassembleMaterialTranItemAvailabilityProjectExtension
		: ItemAvailabilityProjectExtension<DisassemblyEntry, AMDisassembleMaterialTranItemAvailabilityExtension, AMDisassembleTran, AMDisassembleTranSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
		/// <summary>
		/// Get the Project specific availability status.
		/// </summary>
		/// <param name="line">Transaction line</param>
		/// <returns>Project status string</returns>
		protected override string GetStatusProject(AMDisassembleTran line)
		{
			string status = null;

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
}

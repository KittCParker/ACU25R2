using PX.Data;
using PX.Objects.FS;
using PX.Objects.IN;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability
{
	// TODO: ensure this class is even needed - could project availability be used in ServiceOrderEntry?
	// if yes, then the GetStatusProject's meaningful implementation is missing, otherwise this class should be removed
	[PXProtectedAccess(typeof(FSServiceOrderItemAvailabilityExtension))]
	public abstract class FSServiceOrderItemAvailabilityProjectExtension
		: ItemAvailabilityProjectExtension<ServiceOrderEntry, FSServiceOrderItemAvailabilityExtension, FSSODet, FSSODetSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();

		protected override string GetStatusProject(FSSODet line)
		{
			string status = null;

			bool excludeCurrent = line?.Completed != true;

			PMProject project;
			if (ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out project)
				&& project.AccountingMode != ProjectAccountingModes.Linked)
			{
				if (FetchWithLineUOM(line, excludeCurrent, line.CostCenterID) is IStatus availability &&
				FetchWithLineUOMProject(line, excludeCurrent, line.CostCenterID) is IStatus availabilityProject)
				{
					status = FormatStatusProject(availability, availabilityProject, line.UOM);
					Check(line, line.CostCenterID);
				}
			}
			return status;
		}

		private string FormatStatusProject(IStatus availability, IStatus availabilityProject, string uom)
		{
			return PXMessages.LocalizeFormatNoPrefixNLA(
				IN.Messages.Availability_Info_Project,
				uom,
				FormatQty(availabilityProject.QtyOnHand),
				FormatQty(availabilityProject.QtyAvail),
				FormatQty(availabilityProject.QtyHardAvail),
				FormatQty(availability.QtyOnHand),
				FormatQty(availability.QtyAvail),
				FormatQty(availability.QtyHardAvail));
		}
	}
}

using PX.Data;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOShipmentEntryExt;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability
{
	[PXProtectedAccess(typeof(SOShipmentItemAvailabilityExtension))]
	public abstract class SOShipmentItemAvailabilityProjectExtension
		: ItemAvailabilityProjectExtension<SOShipmentEntry, SOShipmentItemAvailabilityExtension, SOShipLine, SOShipLineSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();

		protected override string GetStatusProject(SOShipLine line)
		{
			string status = null;

			var soLine = SOLine.PK.Find(Base, line.OrigOrderType, line.OrigOrderNbr, line.OrigLineNbr);
			if (soLine?.InventorySource == InventorySourceType.FreeStock)
				return status;

			PMProject project;
			if (ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out project)
				&& project.AccountingMode != ProjectAccountingModes.Linked)
			{
				if (FetchWithLineUOM(line, false, CostCenter.FreeStock) is IStatus availability &&
					FetchWithLineUOMProject(line, false, line.CostCenterID) is IStatus availabilityProject)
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
				FormatQty(availabilityProject.QtyOnHand + availability.QtyOnHand),
				FormatQty(availabilityProject.QtyAvail + availability.QtyAvail),
				FormatQty(availabilityProject.QtyHardAvail + availability.QtyHardAvail));
		}
	}
}

using PX.Data;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability
{
	[PXProtectedAccess(typeof(POReceiptItemAvailabilityExtension))]
	public abstract class POReceiptItemAvailabilityProjectExtension
		: ItemAvailabilityProjectExtension<POReceiptEntry, POReceiptItemAvailabilityExtension, POReceiptLine, POReceiptLineSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();

		protected override string GetStatusProject(POReceiptLine line)
		{
			string status = null;

			bool excludeCurrent = PXParentAttribute.SelectParent<POReceipt>(LineCache, line)?.Released != true;

			PMProject project;
			if (ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out project)
				&& project.AccountingMode != ProjectAccountingModes.Linked)
			{
				if (FetchWithLineUOM(line, excludeCurrent, CostCenter.FreeStock) is IStatus availability &&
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

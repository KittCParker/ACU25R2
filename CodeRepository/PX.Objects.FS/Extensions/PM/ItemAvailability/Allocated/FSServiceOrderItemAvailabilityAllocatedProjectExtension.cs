using PX.Data;
using PX.Objects.FS;
using PX.Objects.IN;

namespace PX.Objects.PM.MaterialManagement.GraphExtensions.ItemAvailability.Allocated
{
	[PXProtectedAccess]
	public abstract class FSServiceOrderItemAvailabilityAllocatedProjectExtension : ItemAvailabilityAllocatedProjectExtension<
		ServiceOrderEntry,
		FSServiceOrderItemAvailabilityExtension,
		FSServiceOrderItemAvailabilityAllocatedExtension,
		FSServiceOrderItemAvailabilityProjectExtension,
		FSSODet, FSSODetSplit>
	{
		public static bool IsActive() => UseProjectAvailability;

		protected override string GetStatusWithAllocatedProject(FSSODet line)
		{
			string status = null;

			bool excludeCurrent = line?.Completed != true;

			if (ProjectDefaultAttribute.IsProject(Base, line.ProjectID, out var project)
				&& project.AccountingMode != ProjectAccountingModes.Linked
				&& ItemAvailBase.FetchWithLineUOM(line, excludeCurrent, CostCenter.FreeStock) is IStatus availability &&
				ItemAvailProjExt.FetchWithLineUOMProject(line, excludeCurrent, line.CostCenterID) is IStatus availabilityProject)
			{
				decimal? allocated = GetAllocatedQty(line);

				status = FormatStatusAllocatedProject(availability, availabilityProject, allocated, line.UOM);
				Check(line, availabilityProject);
			}

			return status;
		}

		private string FormatStatusAllocatedProject(IStatus availability, IStatus availabilityProject, decimal? allocated, string uom)
		{
			return PXMessages.LocalizeFormatNoPrefixNLA(
							 SO.Messages.Availability_AllocatedInfo_Project,
							 uom,
							 FormatQty(availabilityProject.QtyOnHand),
							 FormatQty(availabilityProject.QtyAvail),
							 FormatQty(availabilityProject.QtyHardAvail),
							 FormatQty(allocated),
							 FormatQty(availabilityProject.QtyOnHand + availability.QtyOnHand),
							 FormatQty(availabilityProject.QtyAvail + availability.QtyAvail),
							 FormatQty(availabilityProject.QtyHardAvail + availability.QtyHardAvail));
		}

		#region PXProtectedAccess
		/// Uses <seealso cref="FSServiceOrderItemAvailabilityAllocatedExtension.GetAllocatedQty(FSSODet)"/>
		[PXProtectedAccess(typeof(FSServiceOrderItemAvailabilityAllocatedExtension))] protected abstract decimal GetAllocatedQty(FSSODet line);

		/// Uses <seealso cref="IN.GraphExtensions.ItemAvailabilityExtension{TGraph, TLine, TSplit}.Check(ILSMaster, IStatus)"/>
		[PXProtectedAccess(typeof(FSServiceOrderItemAvailabilityExtension))] protected abstract void Check(ILSMaster row, IStatus availability);

		/// Uses <seealso cref="IN.GraphExtensions.ItemAvailabilityExtension{TGraph, TLine, TSplit}.FormatQty(decimal?)"/>
		[PXProtectedAccess(typeof(FSServiceOrderItemAvailabilityExtension))] protected abstract string FormatQty(decimal? value);
		#endregion
	}
}

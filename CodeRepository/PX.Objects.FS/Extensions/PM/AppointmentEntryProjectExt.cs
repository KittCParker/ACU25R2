using PX.Data;
using PX.Objects.CS;
using PX.Objects.FS;

namespace PX.Objects.PM
{
	public class AppointmentEntryProjectExt : PXGraphExtension<AppointmentEntry>
	{
		public static bool IsActive() =>
			PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public delegate void ValidateReopenAppointmentDelegate(FSAppointment fsAppointmentRow);

		/// Overrides <seealso cref="AppointmentEntry.SetServiceOrderStatusFromAppointment(FSServiceOrder, FSAppointment, ActionButton)"/>
		[PXOverride]
		public void ValidateReopenAppointment(FSAppointment fsAppointmentRow, ValidateReopenAppointmentDelegate baseMethod)
		{
			ValidateClosedProject(fsAppointmentRow);
			baseMethod(fsAppointmentRow);
		}

		public delegate void ValidateUncloseAppointmentDelegate(FSAppointment fsAppointmentRow);

		[PXOverride]
		public void ValidateUncloseAppointment(FSAppointment fsAppointmentRow, ValidateUncloseAppointmentDelegate baseMethod)
		{
			ValidateClosedProject(fsAppointmentRow);
			baseMethod(fsAppointmentRow);
		}

		public virtual void ValidateClosedProject(FSAppointment fsAppointmentRow)
		{
			var project = PMProject.PK.Find(Base, fsAppointmentRow.ProjectID);
			if (project?.Status == ProjectStatus.Closed)
				throw new PXException(PXMessages.LocalizeFormat(Messages.ClosedProject, project.ContractCD.Trim()));
		}
	}
}

using PX.Data;
using PX.Objects.CS;
using PX.Objects.FS;

namespace PX.Objects.PM
{
	public class ServiceOrderEntryProjectExt : PXGraphExtension<ServiceOrderEntry>
	{
		public static bool IsActive() =>
			PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public delegate void ValidateReopenOrderDelegate(FSServiceOrder fsServiceOrderRow);

		/// Overrides <seealso cref="ServiceOrderEntry.Persist"/>
		[PXOverride]
		public void ValidateReopenOrder(FSServiceOrder fsServiceOrderRow, ValidateReopenOrderDelegate baseMethod)
		{
			ValidateClosedProject(fsServiceOrderRow);
			baseMethod(fsServiceOrderRow);
		}

		public delegate void ValidateUncloseOrderDelegate(FSServiceOrder fsServiceOrderRow);

		[PXOverride]
		public void ValidateUncloseOrder(FSServiceOrder fsServiceOrderRow, ValidateUncloseOrderDelegate baseMethod)
		{
			ValidateClosedProject(fsServiceOrderRow);
			baseMethod(fsServiceOrderRow);
		}

		public virtual void ValidateClosedProject(FSServiceOrder fsServiceOrderRow)
		{
			var project = PMProject.PK.Find(Base, fsServiceOrderRow.ProjectID);
			if (project?.Status == ProjectStatus.Closed)
				throw new PXException(PXMessages.LocalizeFormat(Messages.ClosedProject, project.ContractCD.Trim()));
		}
	}
}

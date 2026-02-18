using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.PR
{
	/// <summary>
	/// Extends the TemplateMaint graph to adapt business logic / UI to work with PR fields
	/// </summary>
	public class PRxTemplateMaint : PXGraphExtension<TemplateMaint>
	{
		public class PRxProjectGraph : PRxProjectGraph<TemplateMaint, PMProject>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
			}
		}

		public class PRxTaskGraph : PRxTaskGraph<TemplateMaint, PMTask>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
			}
		}

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		/// Overrides <seealso cref="TemplateMaint.OnCopyPasteTaskInserted(PMProject, PMTask, PMTask)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnCopyPasteTaskInserted(PMProject target, PMTask dstTask, PMTask srcTask)
		{
			PRxPMTask srcTaskExtension = srcTask.GetExtension<PRxPMTask>();
			PRxPMTask dstTaskExtension = dstTask.GetExtension<PRxPMTask>();
			Base.GetExtension<PRxTaskGraph>().Copy(dstTaskExtension, srcTaskExtension);
		}

		/// Overrides <seealso cref="TemplateMaint.OnCopyPasteCompleted(PMProject, PMProject)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnCopyPasteCompleted(PMProject dstProject, PMProject srcProject)
		{
			PMProjectExtension srcProjectExtension = srcProject.GetExtension<PMProjectExtension>();
			PMProjectExtension dstProjectExtension = dstProject.GetExtension<PMProjectExtension>();
			Base.GetExtension<PRxProjectGraph>().Copy(dstProjectExtension, srcProjectExtension);
		}
	}
}

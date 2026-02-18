using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.PR
{
	/// <summary>
	/// Extends the TemplateGlobalTaskMaint graph to adapt business logic / UI to work with PR fields
	/// </summary>
	public class PRxTemplateGlobalTaskMaint : PXGraphExtension<TemplateGlobalTaskMaint>
	{
		public class PRxTaskGraph : PRxTaskGraph<TemplateGlobalTaskMaint, PMTask>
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
	}
}

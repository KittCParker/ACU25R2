using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.PR
{
	/// <summary>
	/// Extends the TemplateTaskMaint graph to adapt business logic / UI to work with PR fields
	/// </summary>
	public class PRxTemplateTaskMaint : PXGraphExtension<TemplateTaskMaint>
	{
		public class PRxTaskGraph : PRxTaskGraph<TemplateTaskMaint, PMTask>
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

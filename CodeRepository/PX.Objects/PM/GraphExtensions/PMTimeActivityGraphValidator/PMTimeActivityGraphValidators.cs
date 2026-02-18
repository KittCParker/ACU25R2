using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;

namespace PX.Objects.PM.GraphExtensions.PMActivityValidator
{
	public class CRTaskMaintPMActivityValidator : PMTimeActivityValidator<CRTaskMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}

	public class CRActivityMaintPMActivityValidator : PMTimeActivityValidator<CRActivityMaint>
	{
		public static bool IsActive() => ProjectAttribute.IsPMVisible(GL.BatchModule.TA);
	}

	public class CREmailActivityMaintPMActivityValidator : PMTimeActivityValidator<CREmailActivityMaint>
	{
		public static bool IsActive() => ProjectAttribute.IsPMVisible(GL.BatchModule.TA);
	}
}

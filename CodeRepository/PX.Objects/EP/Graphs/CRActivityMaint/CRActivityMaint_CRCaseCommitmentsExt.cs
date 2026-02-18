using PX.Objects.CR;
using PX.Objects.CR.Extensions.CRCaseCommitments;

namespace PX.Objects.EP.CRActivityMaint_Extensions
{
	public class CRActivityMaint_CRCaseCommitmentsExt : CRCaseCommitmentsExt<CRActivityMaint, CRActivity>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

using PX.Objects.CR.Extensions.CRCaseCommitments;

namespace PX.Objects.CR.CRCaseMaint_Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CRCaseMaint_CRCaseCommitmentsExt : CRCaseCommitmentsExt_OfCase<CRCaseMaint>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

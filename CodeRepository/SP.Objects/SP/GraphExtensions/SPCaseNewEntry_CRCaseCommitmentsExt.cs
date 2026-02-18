using PX.Objects.CR.Extensions.CRCaseCommitments;

namespace SP.Objects.SP.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SPCaseNewEntry_CRCaseCommitmentsExt : CRCaseCommitmentsExt_OfCase<SPCaseNewEntry>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

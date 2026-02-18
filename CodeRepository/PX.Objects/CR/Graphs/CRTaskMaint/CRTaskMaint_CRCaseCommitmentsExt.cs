using System;
using PX.Data;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Extensions.CRCaseCommitments;

namespace PX.Objects.CR.CRTaskMaint_Extensions
{
	public class CRTaskMaint_CRCaseCommitmentsExt : CRCaseCommitmentsExt<CRTaskMaint, CRActivity>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

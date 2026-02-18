using System;
using PX.Data;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Extensions.CRCaseCommitments;

namespace PX.Objects.CR.CREmailActivityMaint_Extensions
{
	public class CREmailActivityMaint_CRCaseCommitmentsExt : CRCaseCommitmentsExt<CREmailActivityMaint, CRSMEmail>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

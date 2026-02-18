using System;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Extensions.CRCaseCommitments;
using PX.Objects.EP;

namespace PX.Objects.EP.Graphs.EPEventMaint.Extensions
{
	public class EPEventMaint_CRCaseCommitmentsExt : CRCaseCommitmentsExt<EP.EPEventMaint, CRActivity>
	{
		public static bool IsActive() => IsExtensionActive();
	}
}

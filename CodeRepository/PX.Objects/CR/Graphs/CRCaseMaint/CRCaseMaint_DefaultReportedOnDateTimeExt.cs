using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CR.Extensions.CRCaseCommitments;
using System;
using System.Collections;
using PX.Common;
using PX.Data.BQL;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Workflows;
using PX.Objects.EP;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CS;

namespace PX.Objects.CR.CRCaseMaint_Extensions
{
	public class CRCaseMaint_DefaultReportedOnDateTimeExt : CRCaseDefaultReportedOnDateTimeExt<CRCaseMaint>
	{
		public static bool IsActive() => true;
	}
}

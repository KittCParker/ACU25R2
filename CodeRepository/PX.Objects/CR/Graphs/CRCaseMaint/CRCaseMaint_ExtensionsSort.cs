using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.CR.CRCaseMaint_Extensions
{
	public class CRCaseMaint_ExtensionsSort
		: SortExtensionsBy<
			ExtensionOrderFor<CRCaseMaint>
			.FilledWith<
				CRCaseMaint_DefaultReportedOnDateTimeExt,
				CRCaseMaint_InitialActivityExt,
				CRCaseMaint_CRCaseCommitmentsExt
			>
		>
	{
	}
}

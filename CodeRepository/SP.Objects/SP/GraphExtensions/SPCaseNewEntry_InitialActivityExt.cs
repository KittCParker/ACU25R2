using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace SP.Objects.SP.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SPCaseNewEntry_InitialActivityExt : InitialActivityExt<SPCaseNewEntry, CRCase>
	{
		public override string GetInitialActivitySubject() => PXMessages.LocalizeNoPrefix(FieldValues.CaseCreatedInPortal);
	}
}

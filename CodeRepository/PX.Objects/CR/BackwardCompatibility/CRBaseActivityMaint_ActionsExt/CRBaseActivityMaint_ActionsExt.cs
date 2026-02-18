using PX.Data;
using PX.Objects.EP;
using System.Collections;
using PX.Common;

namespace PX.Objects.CR.BackwardCompatibility
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CREmailActivityMaint_CbAPI_LinkActionExt : CRBaseActivityMaint_CbAPI_LinkActionExt<CREmailActivityMaint, CRSMEmail> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active 
	public class CRActivityMaint_CbAPI_LinkActionExt : CRBaseActivityMaint_CbAPI_LinkActionExt<CRActivityMaint, CRActivity> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EPEventMaint_CbAPI_LinkActionExt : CRBaseActivityMaint_CbAPI_LinkActionExt<EPEventMaint, CRActivity> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CRTaskMaint_CbAPI_LinkActionExt : CRBaseActivityMaint_CbAPI_LinkActionExt<CRTaskMaint, CRActivity> { }

	[PXInternalUseOnly]
	public abstract class CRBaseActivityMaint_CbAPI_LinkActionExt<TGraph, TMain> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
		where TMain : class, IBqlTable, new()
	{
		public PXAction<TMain> attachRefNote;
		[PXUIField(Visible = false)]
		[PXButton]
		public virtual IEnumerable AttachRefNote(PXAdapter adapter) => adapter.Get();
	}
}

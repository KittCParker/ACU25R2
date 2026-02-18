using PX.Data;
using PX.Objects.CR.LeadMaint_Extensions;

namespace PX.Objects.CR.BackwardCompatibility
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class LeadMaint_ModernUI_RefreshMainSelector : PXGraphExtension<LeadMaint_LinkContactExt, LeadMaint>
	{
		protected virtual void _(Events.RowPersisting<CRLead> e, PXRowPersisting del)
		{
			e.Row.MemberName = !string.IsNullOrEmpty(e.Row.DisplayName)
				? e.Row.DisplayName
				: e.Row.FullName;

			del?.Invoke(e.Cache, e.Args);
		}
	}
}

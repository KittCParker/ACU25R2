using PX.Data;
using PX.Data.BQL.Fluent;
using PX.SM;

namespace PX.Objects.EP.EmployeeMaint_Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EmployeeMaint_EMailSyncAccountExt : PXGraphExtension<EmployeeMaint>
	{
		#region Views

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<EMailSyncAccount>.View EMailSyncAccount;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<EMailSyncAccountPreferences>.View EMailSyncAccountPreferences;

		#endregion

		#region Cache Attached

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<EPEmployee, Where<EPEmployee.bAccountID, Equal<Current<EMailSyncAccount.employeeID>>>>))]
		public virtual void _(Events.CacheAttached<EMailSyncAccount.employeeID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<EPEmployee, Where<EPEmployee.bAccountID, Equal<Current<EMailSyncAccountPreferences.employeeID>>>>))]
		public virtual void _(Events.CacheAttached<EMailSyncAccountPreferences.employeeID> e) { }

		#endregion
	}
}
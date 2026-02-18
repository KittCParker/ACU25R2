using System;
using System.Collections;
using PX.Data;
using PX.SM;

namespace PX.Objects.CR.Extensions
{
	#region DACs

	[Serializable]
	[PXHidden]
	public class UpdatePasswordFilter : PXBqlTable, IBqlTable
	{

		#region EmailAccountPassword

		public abstract class emailAccountPassword : PX.Data.BQL.BqlBool.Field<emailAccountPassword> { }

		[PXUIField(DisplayName = "Email Account Password")]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string EmailAccountPassword { get; set; }

		#endregion
	}

	#endregion

	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CREmailAccountUpdatePasswordExt : PXGraphExtension<SMAccessPersonalMaint>
	{
		#region Views

		[PXViewName(ActionsMessages.UpdatePassword)]
		public CRValidationFilter<UpdatePasswordFilter> UpdatePasswordFilterView;

		#endregion

		#region Actions
		public PXAction<Users> UpdatePassword;
		[PXUIField(DisplayName = ActionsMessages.UpdatePassword, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton(Tooltip = ActionsMessages.UpdatePassword)]
		protected virtual IEnumerable updatePassword(PXAdapter adapter)
		{
			if (UpdatePasswordFilterView.AskExtFullyValid(DialogAnswerType.Positive))
			{
				EMailAccount eMailAccount = Base.EMailAccounts.Current;

				eMailAccount.Password = UpdatePasswordFilterView.Current.EmailAccountPassword;

				Base.EMailAccounts.Update(eMailAccount);
			}

			Base.Actions.PressSave();

			return adapter.Get();
		}

		#endregion
	}
}

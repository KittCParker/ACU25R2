using System.Collections;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;

namespace PX.Objects.Portals;

#nullable disable
public class SPProfileMaint : MyProfileMaint, ICaptionable
{
	protected virtual IEnumerable contact()
	{
		UserProfile.Cache.Current = UserProfile.SelectSingle();

		var view = new PXView(this, false, Contact.View.BqlSelect);
		var contact = view.SelectWithViewContext();
		return contact;
	}

	string ICaptionable.Caption()
	{
		Users currentItem = this.UserProfile.Current;
		if (currentItem == null) return "";

		return $"{currentItem.DisplayName}";
	}
}

public class SPProfileMaintExt : SPBaseExt<SPProfileMaint, Users>
{
	[PXCopyPasteHiddenView()]
	public PXSelectUsers<Contact, Where<Users.pKID, Equal<Current<Contact.userID>>>> User;

	[PXViewName(CR.Messages.Address)]
	public SelectFrom<Address>
		.Where<
			Address.addressID.IsEqual<Contact.defAddressID.FromCurrent>>
		.View
		AddressCurrent;

	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	public override void Initialize()
	{
		base.Initialize();

		Base.Contact.WhereAnd<Where<Contact.contactID, Equal<Current<AccessInfo.contactID>>>>();

		Base.SaveUsers.SetCaption(SPMessages.Save);
		Base.SaveUsers.SetImageKey(null);
		Base.SaveUsers.SetConnotation(ActionConnotation.Primary);

		Base.CancelUsers.SetCaption(SPMessages.Cancel);
		Base.CancelUsers.SetImageKey(null);
		Base.CancelUsers.SetConnotation(ActionConnotation.None);
		Base.CancelUsers.SetMapViewRights(PXCacheRights.Update);
		Base.CancelUsers.SetMapEnableRights(PXCacheRights.Select);

		PXUIFieldAttribute.SetVisible<UserPreferences.userID>(Base.UserPrefs.Cache, null, false);

		SetActionVisibility();
	}

	private void SetActionVisibility()
	{
		foreach (string action in Base.Actions.Keys)
		{
			Base.Actions[action].SetVisible(false);
		}

		openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
		Base.SaveUsers.SetVisible(true);
		Base.CancelUsers.SetVisible(true);

		ChangePasswordExt.SetVisible(true);
		ChangeSecretAnswerExt.SetVisible(true);
		ChangeSecretAnswerExt.SetDisplayOnMainToolbar(false);
	}

	#region Event Handlers

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), true)]
	[PXDefault()]
	protected virtual void _(Events.CacheAttached<Contact.firstName> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Phone")]
	protected virtual void _(Events.CacheAttached<Contact.phone1> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
	protected virtual void _(Events.CacheAttached<Contact.eMail> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Override")]
	protected virtual void _(Events.CacheAttached<Contact.overrideAddress> e) { }

	protected virtual void _(Events.RowSelected<Contact> e)
	{
		SetActionVisibility();
	}

	protected virtual void _(Events.RowSelected<UserPreferences> e)
	{
		Base.ResetTimeZone?.SetVisible(false);
	}

	protected virtual void _(Events.RowInserting<NewAnswerInfo> e)
	{
		var row = e.Row as NewAnswerInfo;
		if (row == null) return;

		row.PasswordQuestion = Base.UserProfile.Current?.PasswordQuestion;
	}

	protected virtual void _(Events.RowInserting<UserPreferences> e)
	{
		var row = e.Row as UserPreferences;
		if (row == null) return;

		if (Base.UserProfile.Current?.PKID != null)
		{
			row.UserID = Base.UserProfile.Current.PKID;
		}
		else
		{
			e.Cancel = true;
		}
	}

	protected virtual void _(Events.RowSelected<Users> e)
	{
		var row = e.Row as Users;
		if (row == null) return;

		User.ResetPassword.SetVisible(false);
		User.DisableLogin.SetVisible(false);

		PXUIFieldAttribute.SetEnabled<Users.passwordQuestion>(e.Cache, row, false);
		PXUIFieldAttribute.SetEnabled<Users.passwordAnswer>(e.Cache, row, false);
	}

	protected virtual void _(Events.RowPersisted<UserPreferences> e)
	{
		if (e.Row == null)
		{
			return;
		}

		PXTimeZoneInfo newTimeZone = PXTimeZoneInfo.FindSystemTimeZoneById(((UserPreferences)e.Row).TimeZone) ??
									 PXTimeZoneInfo.FindSystemTimeZoneById(GetUserTimeZoneId());
		LocaleInfo.SetTimeZone(newTimeZone);

		if (!string.Equals(e.Row.TimeZone, e.Cache.GetValueOriginal<UserPreferences.timeZone>(e.Row)) && e.TranStatus == PXTranStatus.Open)
		{
			if (Base.UserPrefs.Current?.UserID == Base.Accessinfo.UserID)
			{
				Base.OnAfterPersist += ReloadPage;
			}
		}
	}

	void ReloadPage(PXGraph graph)
	{
		Base.OnAfterPersist -= ReloadPage;

		throw new PXReloadPageException();
	}

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PortalWikiPageSelector]
	protected virtual void _(Events.CacheAttached<UserPreferences.homePage> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Current Password")]
	protected virtual void _(Events.CacheAttached<PasswordsInfo.oldPassword> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), false)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Enabled), false)]
	protected virtual void _(Events.CacheAttached<Users.passwordQuestion> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), false)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Enabled), false)]
	protected virtual void _(Events.CacheAttached<Users.passwordAnswer> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Password")]
	protected virtual void _(Events.CacheAttached<NewAnswerInfo.password> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "New Answer")]
	protected virtual void _(Events.CacheAttached<NewAnswerInfo.passwordAnswer> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "New Question")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), true)]
	[PXDefault]
	protected virtual void _(Events.CacheAttached<NewAnswerInfo.passwordQuestion> e) { }

	public PXAction<Users> ChangePasswordExt;

	[PXUIField(DisplayName = "Change Password", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
	[PXButton]
	public void changePasswordExt()
	{
		if (Base.Passwords.AskExt((graph, viewname) =>
		{
			Base.Passwords.Current.OldPassword = null;
			Base.Passwords.Current.NewPassword = null;
			Base.Passwords.Current.ConfirmPassword = null;
		}) != WebDialogResult.OK)
		{
			return;
		}

		if (!Base.Passwords.VerifyRequired() || !Base.ValidatePasswords())
		{
			return;
		}
		else
		{
			bool isSuccess = false;

			Base.changePasswordOK(false);
			isSuccess = true;

			if (isSuccess)
			{
				throw new PXOperationCompletedException(SPMessages.PasswordChangedSuccessfully);
			}
		}
	}


	public PXAction<Users> ChangeSecretAnswerExt;

	[PXUIField(DisplayName = "Change Password Recovery Info", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
	[PXButton]
	public void changeSecretAnswerExt()
	{
		if (Base.NewAnswer.AskExt(delegate
		{
			Base.NewAnswer.Current.PasswordQuestion = Base.UserProfile.Current.PasswordQuestion;
			Base.NewAnswer.Current.PasswordAnswer = null;
			Base.NewAnswer.Current.Password = null;
		}) != WebDialogResult.OK)
		{
			return;
		}

		if (!Base.NewAnswer.VerifyRequired() || !Base.IsValidCurrentPassword<NewAnswerInfo.password>())
		{
			throw new PXException(SPMessages.ResovleErrorsAndTryAgain);
		}
		else
		{
			Base.ChangeSecretAnswerOK(true);
			Base.UserProfile.Cache.Clear();
			throw new PXOperationCompletedException(SPMessages.RecoveryInformationUpdated);
		}
	}

	#endregion

	#region Methods
	protected string GetUserTimeZoneId()
	{
		if (Base.UserPrefs.Current != null)
		{
			var search = PXSelect<Users>.Search<Users.pKID>(Base, Base.UserPrefs.Current.UserID);
			if (search != null && search.Count > 0)
			{
				var username = ((Users)search[0][typeof(Users)]).Username;
				return Base.GetUserTimeZoneId(username);
			}
		}
		return null;
	}

	#endregion

}
#nullable restore


using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;

namespace PX.Objects.Portals;

#nullable disable
public class SPSettingsMaint : MyProfileMaint, ICaptionable
{
	public SPSettingsMaint()
	{
	}

	string ICaptionable.Caption()
	{
		Users currentItem = this.UserProfile.Current;
		if (currentItem == null) return "";

		return $"{currentItem.DisplayName}";
	}

	protected override void UserPreferences_RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
	{
		// do nothing as extension will take care of it.
	}
}

public class SPSettingsMaintExt : SPBaseExt<SPSettingsMaint, Users>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	public override void Initialize()
	{
		base.Initialize();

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
	}

	#region Event Handlers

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

		var userPrefCache = Base.Caches<UserPreferences>();
		if (userPrefCache.Current == null)
		{
			var userPref = Base.UserPrefs.Select();
			if (userPref.RowCount == 0 || userPrefCache.Current == null)
			{
				// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [Justification]
				Base.UserPrefs.Current = (UserPreferences)userPrefCache.Insert();
			}
		}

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


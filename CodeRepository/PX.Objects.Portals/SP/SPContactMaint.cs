using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CommonServiceLocator;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Data.Access.ActiveDirectory;
using PX.Data.WorkflowAPI;
using PX.EP;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.CR.MassProcess;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;
using PX.SP;
using PX.TM;

namespace PX.Objects.Portals;

public class PXPortalSelectAllowedRoles : PXSelectAllowedRoles
{
	public PXPortalSelectAllowedRoles(PXGraph graph) : base(graph)
	{
		_Graph = graph;

		if (PortalHelper.IsPortalContext(PortalContexts.Modern))
		{
			View = new PXView(_Graph, false, new Select<EPLoginTypeAllowsRole, Where<EPLoginTypeAllowsRole.loginTypeID, Equal<Current<SPPortal.loginTypeID>>>>(), new PXSelectDelegate(ViewDelegate));
		}
		else
		{
			View = new PXView(_Graph, false, new Select<EPLoginTypeAllowsRole, Where<EPLoginTypeAllowsRole.loginTypeID, Equal<Current<Users.loginTypeID>>>>(), new PXSelectDelegate(ViewDelegate));
		}
	}


	protected new virtual IEnumerable ViewDelegate()
	{

		PXCache epAllowsRoleCache = _Graph.Caches[typeof(EPLoginTypeAllowsRole)];
		PXCache userRolesCache = _Graph.Caches[typeof(UsersInRoles)];
		PXCache userCache = _Graph.Caches[typeof(Users)];
		Users user = (Users)userCache.Current;
		if (user == null || user.Username == null) yield break;

		bool userNameHasError = !string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Users.username>(userCache, user));

		if (user.Source != PXUsersSourceListAttribute.ActiveDirectory || user.OverrideADRoles == true) // editable roles for native users
		{
			bool IsUserInserted = userCache.GetStatus(user) == PXEntryStatus.Inserted;
			int? loginTypeIDToUse = user.LoginTypeID;

			Dictionary<string, UsersInRoles> assigned = new Dictionary<string, UsersInRoles>();

			if (!userNameHasError)
			{
				var userRoles = PXSelect<UsersInRoles, Where<UsersInRoles.username, Equal<Current<Users.username>>>>.Select(_Graph).RowCast<UsersInRoles>();
				foreach (UsersInRoles ur in userRoles)
				{
					if (string.IsNullOrEmpty(ur.Rolename) || assigned.ContainsKey(ur.Rolename))
					{
						continue;
					}
					assigned.Add(ur.Rolename, ur);

					if (userRolesCache.GetStatus(ur) == PXEntryStatus.Notchanged)
					{
						userRolesCache.SetStatus(ur, PXEntryStatus.Updated);
					}
				}
			}
			else
			{
				assigned.Clear();
				var userRolesToRemoveFromCache = userRolesCache.Cached.ToArray<UsersInRoles>().Where(ur => ur.Username == user.Username);
				foreach (UsersInRoles ur in userRolesToRemoveFromCache)
				{
					userRolesCache.Remove(ur);
				}
			}

			Dictionary<string, EPLoginTypeAllowsRole> allowed = new Dictionary<string, EPLoginTypeAllowsRole>();

			if (PortalHelper.IsPortalContext(PortalContexts.Modern)) {
				SPPortal portal = PXSelect<SPPortal, Where<SPPortal.portalID, Equal<Required<AccessInfo.portalID>>>>.SelectSingleBound(_Graph, null, _Graph.Accessinfo.PortalID);
				if (portal.LoginTypeID.HasValue) {
					loginTypeIDToUse = portal.LoginTypeID;
				}
			}

			if (!loginTypeIDToUse.HasValue)
			{
				foreach (EPLoginTypeAllowsRole arole in
					PXSelect<Roles, Where<Roles.guest, Equal<Current<Users.guest>>, Or<Current<Users.guest>, Equal<False>>>>.Select(_Graph).RowCast<Roles>()
					.Select(r => new EPLoginTypeAllowsRole { Rolename = r.Rolename, IsDefault = false }))
				{
					if (allowed.ContainsKey(arole.Rolename))
					{
						continue;
					}
					allowed.Add(arole.Rolename, arole);
					Insert(arole);
					Cache.IsDirty = false;
				}
			}
			else {
				allowed = PXSelectJoin<EPLoginTypeAllowsRole, InnerJoin<Roles, On<EPLoginTypeAllowsRole.rolename, Equal<Roles.rolename>>>,
							Where<EPLoginTypeAllowsRole.loginTypeID, Equal<Required<SPPortal.loginTypeID>>>>.Select(_Graph, loginTypeIDToUse).RowCast<EPLoginTypeAllowsRole>().ToDictionary(ar => ar.Rolename);
			}

			HashSet<string> all = new HashSet<string>(assigned.Keys);
			all.UnionWith(allowed.Keys);

			IEnumerable<string> allowedRoles = userService.FilterRoles(all);

			foreach (string rolename in allowedRoles.Where(PXAccess.IsRoleEnabled))
			{
				EPLoginTypeAllowsRole role;
				allowed.TryGetValue(rolename, out role);

				UsersInRoles urole;
				assigned.TryGetValue(rolename, out urole);

				if (urole != null && role != null)
				{
					role.Selected = true;
					yield return role;
				}
				else if (urole == null && role != null && role.IsDefault == true && IsUserInserted) // add user role
				{
					userRolesCache.Insert(new UsersInRoles { Rolename = role.Rolename, Username = user.Username });
					role.Selected = true;
					yield return role;
				}
				else if (urole != null) // delete user role
				{
					//remove roles not in the list of allowed roles
					//userRolesCache.Delete(urole);
					role = epAllowsRoleCache.Cached.ToArray<EPLoginTypeAllowsRole>().Where(ar => ar.Rolename == urole.Rolename).FirstOrDefault();
					if (role == null) {
						role = (EPLoginTypeAllowsRole)epAllowsRoleCache.NonDirtyInsert();
						epAllowsRoleCache.SetValue(role, nameof(EPLoginTypeAllowsRole.rolename), urole.Rolename);
						epAllowsRoleCache.SetValue(role, nameof(EPLoginTypeAllowsRole.LoginTypeID), user.LoginTypeID);
						epAllowsRoleCache.SetValue(role, nameof(EPLoginTypeAllowsRole.selected), true);
						epAllowsRoleCache.Normalize();
					}
					yield return role;
				}
				else if (role != null)
				{
					role.Selected = false;
					yield return role;
				}
			}
		}
		else // readonly mapped roles for AD users
		{
			var mappedRoles = (ServiceLocator.Current.GetInstance<IActiveDirectoryProvider>().GetADMappedRolesBySID(user.ExtRef) ?? new string[0]);
			foreach (string role in mappedRoles)
				yield return new EPLoginTypeAllowsRole { Rolename = role, Selected = true };
		}
	}
}


#nullable disable
public class SPContactMaint : ContactMaint, ICaptionable
{
}

public class SPContactMaintExt : SPBaseExt<SPContactMaint, Contact>
{
	public class UserStateListAttribute : PXStringListAttribute
	{
		public UserStateListAttribute()
			: base(new string[6] { "N", "O", "P", "D", "A", "L" }, new string[6] { NoAccess, AccessGranted, AccessGranted, AccessRevoked, AccessGranted, AccessRevoked })
		{
		}
		public const string AccessGranted = "Access Granted";
		public const string NoAccess = "No Access";
		public const string AccessRevoked = "Access Revoked";
	}

	[InjectDependency]
	private ILoginUiService LoginUiService { get; set; }

	[PXHidden]
	public class BAFilter : PXBqlTable, IBqlTable
	{
		#region WorkgroupID
		public abstract class workgroupID : PX.Data.BQL.BqlInt.Field<workgroupID> { }

		[PXInt]
		[PXUIField(DisplayName = "Workgroup")]
		[PXCompanyTreeSelector]
		[PXMassUpdatableField]
		[PXMassMergableField]
		public virtual int? WorkgroupID { get; set; }
		#endregion
	}

	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	#region Ctor
	public override void Initialize()
	{
		base.Initialize();

		Base.Save.SetCaption(SPMessages.Save);
		Base.Save.SetConnotation(ActionConnotation.Primary);
		Base.Save.SetImageKey(null);

		Base.Cancel.SetCaption(SPMessages.Cancel);
		Base.Cancel.SetImageKey(null);
		Base.Cancel.SetConnotation(ActionConnotation.None);

		Base.Contact.WhereAnd<Where<Contact.bAccountID.IsInSequence<Restriction.PortalCustomers>>>();
		
		SetActionVisibility();
	}
	#endregion

	private void SetActionVisibility()
	{
		foreach (string action in Base.Actions.Keys)
		{
			Base.Actions[action].SetVisible(false);
		}

		openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));

		Base.Save.SetVisible(true);
		Base.Cancel.SetVisible(true);
		Base.Insert.SetVisible(true);

		Base.Actions.Move(nameof(Base.Insert), nameof(ResetUserPassword), true);

		if (Base.User.Current != null && Base.Contact.Current != null)
		{
			bool isInserted = Base.User.Cache.GetStatus(Base.User.Current) == PXEntryStatus.Inserted;
			bool isNotFromAD = Base.User.Current.Source == PXUsersSourceListAttribute.Application;
			bool contactIsActive = (Base.Contact.Cache.GetValueOriginal<Contact.isActive>(Base.Contact.Current).Cast<bool?>() == true);
			var userState = Base.User.Cache.GetValueOriginal<Users.state>(Base.User.Current);
			bool userIsActive = (new string[] { Users.state.Online, Users.state.PendingActivation, Users.state.Active, Users.state.TempLocked }).ToList().Contains(userState?.ToString());

			bool doNotShow = Base.User.Current.ForbidLoginWithPassword == true || !contactIsActive || !userIsActive;
			ResetUserPassword.SetVisible(!isInserted);
			ResetUserPassword.SetEnabled(!isInserted && isNotFromAD && !doNotShow);
		}
	}

	public PXFilter<FieldStateFilter> StateFilter;

	#region Selects

	public PXSelectJoin<Contact,
		LeftJoin<Address, On<Address.addressID, Equal<Contact.defAddressID>>,
		LeftJoin<Users, On<Users.pKID, Equal<Contact.userID>>,
		LeftJoin<EPLoginType, On<EPLoginType.loginTypeID, Equal<Users.loginTypeID>>,
		LeftJoin<CRContactClass, On<CRContactClass.classID, Equal<Contact.classID>>>>>>,
		Where2<Where<Contact.contactType, Equal<ContactTypesAttribute.person>, Or<Contact.contactType, Equal<ContactTypesAttribute.employee>>>,
			And<Contact.bAccountID, Equal<Current<AccessInfo.bAccountID>>,
			And2<Where<Contact.workgroupID, Equal<Current<BAFilter.workgroupID>>,
			Or<Current<BAFilter.workgroupID>, IsNull>>,
			And<Where<CRContactClass.isInternal, Equal<False>, Or<CRContactClass.isInternal, IsNull>>>>>>> Contact;

	[PXCopyPasteHiddenFields(typeof(UserPreferences))]
	[PXViewName(ViewNamesMessage.UserPrefs)]
	public PXSelect<UserPreferences, Where<UserPreferences.userID, Equal<Current<Contact.userID>>>> UserPrefs;


	[PXCopyPasteHiddenView()]
	public PXPortalSelectAllowedRoles Roles;

	#endregion

	#region Event Handlers

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
	[PXSelector(typeof(Search<EPLoginType.loginTypeID>),
		SubstituteKey = typeof(EPLoginType.loginTypeName))]
	protected virtual void _(Events.CacheAttached<Users.loginTypeID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), true)]
	[PXDefault]
	protected virtual void _(Events.CacheAttached<Contact.firstName> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXRestrictor(typeof(Where<Contact.bAccountID, Equal<Current<AccessInfo.bAccountID>>>), "Unable to locate this contact in your account.")]
	protected virtual void _(Events.CacheAttached<Contact.contactID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Phone")]
	protected virtual void _(Events.CacheAttached<Contact.phone1> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	protected virtual void _(Events.CacheAttached<Contact.eMail> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Access Email")]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), false)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Enabled), false)]
	[PXUIRequired(typeof(Where<Current<Users.pKID>, IsNotNull>))]
	[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
	protected virtual void _(Events.CacheAttached<Users.username> e) { }

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Access Status")]
	[PXRemoveBaseAttribute(typeof(Users.state.List))]
	[UserStateList]
	protected virtual void _(Events.CacheAttached<Users.state> e) { }

	protected virtual void _(Events.RowSelected<FieldStateFilter> e)
	{
		var userCache = Base.Caches<Users>();
		var user = (Users)userCache.Current;
		
		if (user?.Username == PXAccess.GetUserName())
		{
			StateFilter.Current.UsernameEditButton = false;
		}
		else
		{
			StateFilter.Current.UsernameEditButton = true;
		}
	}

	protected virtual void _(Events.RowSelected<Contact> e)
	{
		if (e.Row is not Contact row) return;

		SetActionVisibility();

		PXUIFieldAttribute.SetEnabled<Contact.contactID>(e.Cache, null, false);

		PXUIFieldAttribute.SetEnabled<Contact.isActive>(e.Cache, row, (PXAccess.GetUserID() != row.UserID));
		PXUIFieldAttribute.SetRequired<Contact.eMail>(e.Cache, true);
	}

	protected virtual void _(Events.RowInserting<Users> e)
	{
		var row = e.Row as Users;
		if (row == null) return;

		var contact = Base.Contact.Current;
		if (contact == null || contact.ContactID <= 0)
		{
			e.Cancel = true;
		}
		else
		{
			row.Guest = true;
			row.LoginTypeID = Portal.Current.LoginTypeID;
			row.PasswordChangeOnNextLogin = true;
			row.Email = contact.EMail;
			row.Username = contact.EMail;
		}
	}

	protected virtual void _(Events.RowInserted<Users> e)
	{
		var row = e.Row as Users;
		if (row == null) return;

		if (UserPrefs.Current == null)
		{
			UserPrefs.Current = UserPrefs.Insert();
		}
	}

	protected bool IsEmailValid(string email)
	{
		try
		{
			PXDBEmailAttribute.ToRFC(email);
			return true;
		}
		catch (FormatException)
		{
			return false;
		}
	}

	protected virtual void _(Events.FieldUpdated<Users.username> e)
	{
		var row = e.Row as Users;
		if (row == null) return;

		bool oldUsernameHadError = !string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Users.username>(e.Cache, row));

		if (!IsEmailValid(e.NewValue.ToString()))
		{
			var ex = new PXSetPropertyException<Users.username>(SPMessages.UsernameFormatIncorrect, e.NewValue);
			e.Cache.RaiseExceptionHandling<Users.username>(e.Row, e.NewValue, ex);
			throw ex;
		}
		else
		{
			if (!IsUsernameAvailable(e.NewValue.ToString(), out string errMsg))
			{
				StateFilter.Current.UsernameEditMode = true;
				var ex = new PXSetPropertyException<Users.username>(errMsg, e.NewValue);
				e.Cache.RaiseExceptionHandling<Users.username>(e.Row, e.NewValue, ex);
				throw ex;
			}
			else
			{
				e.Cache.RaiseExceptionHandling<Users.username>(e.Row, e.NewValue, null);
			}
		}


		bool newUsernameHasError = !string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Users.username>(e.Cache, row));

		if (!string.Equals(e.NewValue, e.OldValue) && !newUsernameHasError)
		{
			Base.Roles.View.AllowUpdate = true;

			// username has changed
			UsersInRoles[] userRoleEntries = Base.UserRoles.Cache.Cached.ToArray<UsersInRoles>();

			foreach (UsersInRoles r in userRoleEntries)
			{
				r.Username = e.NewValue.ToString();
				Base.UserRoles.Cache.Update(r);
			}

			if (!oldUsernameHadError)
			{
				var entries = PXSelect<UsersInRoles, Where<UsersInRoles.applicationName, Equal<Current<Users.applicationName>>, And<UsersInRoles.username, Equal<Required<Users.username>>>>>.Select(Base, e.OldValue);
				foreach (UsersInRoles r in entries)
				{
					r.Username = e.NewValue.ToString();
					Base.UserRoles.Cache.Update(r);
				}
			}

			Roles.Cache.Clear();
			Roles.Cache.ClearQueryCache();
		}
	}


	protected virtual void _(Events.RowPersisting<Users> e)
	{

		var row = e.Row as Users;
		if (row == null) return;

		var originalUsername = e.Cache.GetValueOriginal<Users.username>(row);
		bool usernameChanged = !string.Equals(originalUsername, row.Username);

		if (usernameChanged && !IsEmailValid(row.Username.ToString()))
		{
			e.Cancel = true;
			var ex = new PXSetPropertyException<Users.username>(SPMessages.UsernameFormatIncorrect, row.Username);
			e.Cache.RaiseExceptionHandling<Users.username>(e.Row, row.Username, ex);
			throw ex;
		}
		else
		{
			if (usernameChanged && !IsUsernameAvailable(row.Username, out string errMsg))
			{
				e.Cancel = true;
				StateFilter.Current.UsernameEditMode = true;
				var ex = new PXSetPropertyException<Users.username>(errMsg, row.Username);
				e.Cache.RaiseExceptionHandling<Users.username>(e.Row, row.Username, ex);
				throw ex;
			}
			else
			{
				e.Cache.RaiseExceptionHandling<Users.username>(e.Row, row.Username, null);
			}
		}

		Contact.Current.UserID = row.PKID;
		row.ContactID = Contact.Current.ContactID;

	}

	protected virtual void _(Events.RowPersisting<Contact> e)
	{
		var usersInRolesCache = Base.Caches<UsersInRoles>();
		var userCache = Base.Caches<Users>();

		Users user = Base.User.Current;
		if (user != null && user.IsApproved == true && userCache.GetStatus(user) != PXEntryStatus.Inserted)
		{
			// check if user has roles (if not, ask user if he wants to continue without roles)
			var userRoles = PXSelect<UsersInRoles, Where<UsersInRoles.applicationName, Equal<Current<Users.applicationName>>, And<UsersInRoles.username, Equal<Current<Users.username>>>>>.Select(Base);
			if (!userRoles.Any())
			{
				if (Roles.Ask(SPMessages.EmptyRolesWarningTitle, SPMessages.EmptyRolesWarningMessage, MessageButtons.YesNo) != WebDialogResult.Yes)
				{
					var ex = new PXSetPropertyException<FieldStateFilter.userRolesFieldState>(SPMessages.EmptyRolesError, PXErrorLevel.Warning);
					throw ex;
				};
			}
		}
	}

	protected virtual void _(Events.RowPersisted<Users> e)
	{
		if (e.TranStatus == PXTranStatus.Completed)
		{
			StateFilter.Current.UsernameEditMode = false;
		}
	}

	protected virtual bool IsUsernameAvailable(string username, out string errMsg)
	{
		if (string.IsNullOrEmpty(username))
		{
			errMsg = SPMessages.UsernameCannotBeEmpty;
			return false;
		}

		errMsg = string.Empty;

		var existsLogin = (Users)PXSelectReadonly<Users>.Search<Users.username>(Base, username);
		if (existsLogin != null && existsLogin.PKID != null && existsLogin.PKID != Base.User.Current?.PKID)
		{
			errMsg = SPMessages.UsernameAlreadyExists;
			return false;
		}

		Guid? restoredGuid = Access.GetGuidFromDeletedUser(username);
		if (restoredGuid != null)
		{
			errMsg = SPMessages.UsernameNotAvailable;
			return false;
		}

		return true;
	}



	protected virtual void _(Events.RowSelected<Users> e)
	{
		SetActionVisibility();

		var row = e.Row as Users;

		var userPrefCache = Base.Caches<UserPreferences>();
		PXUIFieldAttribute.SetVisible<UserPreferences.timeZone>(userPrefCache, null, (row != null));

		if (row == null)
		{
			Roles.AllowUpdate = false;
			return;
		}

		if (userPrefCache.Current == null)
		{
			// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [Justification]
			userPrefCache.Current = UserPrefs.Select() ?? (UserPreferences)userPrefCache.Insert();
		}

		bool hasUsernameError = !string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Users.username>(e.Cache, row));

		if (!hasUsernameError && (StateFilter.Current.UsernameEditMode.HasValue && StateFilter.Current.UsernameEditMode.Value)
			&& !IsUsernameAvailable(row.Username, out string errMsg))
		{
			var ex = new PXSetPropertyException<Users.username>(errMsg, row.Username);
			e.Cache.RaiseExceptionHandling<Users.username>(e.Row, row.Username, ex);
		}

		hasUsernameError = !string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Users.username>(e.Cache, row));
		Roles.View.AllowUpdate = !hasUsernameError;

		if (hasUsernameError || (StateFilter.Current.UsernameEditMode.HasValue && StateFilter.Current.UsernameEditMode.Value))
		{
			PXUIFieldAttribute.SetEnabled<Users.username>(e.Cache, row, true);
		}
		else
		{
			PXUIFieldAttribute.SetEnabled<Users.username>(e.Cache, row, false);
		}
	}


	protected virtual void _(Events.RowInserted<Contact> e)
	{
		var row = e.Row as Contact;
		if (row == null) return;

		row.BAccountID = Base.Accessinfo.BAccountID;
	}

	protected virtual void _(Events.RowSelected<UserPreferences> e)
	{
		PXUIFieldAttribute.SetVisible<UserPreferences.timeZone>(e.Cache, null, (e.Row != null));
	}

	protected virtual void _(Events.RowInserting<UserPreferences> e)
	{
		var row = e.Row as UserPreferences;
		if (row == null) return;

		if (Base.User.Current == null || Base.User.Current?.PKID == null)
		{
			e.Cancel = true;
		}
	}

	protected virtual void _(Events.RowPersisting<UserPreferences> e)
	{
		var row = e.Row as UserPreferences;
		if (row == null) return;

		if (Base.User.Current != null && Base.User.Current?.PKID != null)
		{
			e.Row.UserID = Base.User.Current.PKID;
		}
	}

	protected virtual void _(Events.RowPersisted<UserPreferences> e)
	{
		if (this.UserPrefs.Current?.UserID == Base.Accessinfo.UserID)
		{
			PXTimeZoneInfo newTimeZone = PXTimeZoneInfo.FindSystemTimeZoneById(((UserPreferences)e.Row).TimeZone) ??
										 PXTimeZoneInfo.FindSystemTimeZoneById(GetUserTimeZoneId());
			LocaleInfo.SetTimeZone(newTimeZone);

			if (e.TranStatus == PXTranStatus.Completed)
			{
				e.Cache.IsDirty = false;

				// Acuminator disable once PX1073 ExceptionsInRowPersisted That's an exceptional scenario where we need to reload the page for the user
				throw new PXReloadPageException();
			}
		}
	}

	#endregion

	#region Action

	public PXAction<Contact> ResetUserPassword;
	[PXUIField(DisplayName = "Reset Password", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
	[PXButton()]
	public virtual void resetUserPassword()
	{
		var row = Base.User.Current;
		if (row == null || string.IsNullOrEmpty(row.Email) || row.Source != PXUsersSourceListAttribute.Application)
			return;

		if (Contact.Ask(SPMessages.ResetPasswordConfirmationTitle, SPMessages.ResetPasswordConfirmationMessage, MessageButtons.YesNo) == WebDialogResult.Yes)
		{
			var linkToSend = PXUrl.SiteUrlWithPath().TrimEnd('/') + "/Frames/Login.aspx";
			LoginUiService.SendUserPassword(row.Username, linkToSend, "gk");

			throw new PXOperationCompletedException(SPMessages.ResetPasswordCompletedMessage);
		}
	}

	public PXAction<Contact> GrantAccess;
	[PXUIField(DisplayName = "Grant Access", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton()]
	public virtual void grantAccess()
	{
		var contact = Base.Contact.Current;

		if (contact == null || contact.IsActive != true)
		{
			throw new PXException(SPMessages.ContactMustBeActive);
		}

		if (Base.User.Current == null)
		{
			Base.User.Current = Base.User.Insert();

			var row = Base.User.Current;

			if (row !=null &&  !IsUsernameAvailable(row.Username, out string errMsg))
			{
				StateFilter.Current.UsernameEditMode = true;
				var ex = new PXSetPropertyException<Users.username>(errMsg, row.Username);
				Base.Caches<Users>().RaiseExceptionHandling<Users.username>(row, row.Username, ex);
				return;
			}

		}

		Base.User.EnableLogin.Press();
	}

	public PXAction<Contact> RevokeAccess;
	[PXUIField(DisplayName = "Revoke Access", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton()]
	public virtual void revokeAccess()
	{
		Base.User.DisableLogin.Press();
		StateFilter.Current.UsernameEditMode = false;
	}

	public PXAction<Contact> EditUsername;
	[PXUIField(MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
	[PXButton()]
	public virtual void editUsername()
	{
		if (Base.User.Current?.PKID != PXAccess.GetUserID())
		{
			StateFilter.Current.UsernameEditMode = true;
		}
		else
		{
			throw new PXException(ErrorMessages.InvalidOperationException);
		}
	}

	#endregion

	protected string GetUserTimeZoneId()
	{
		if (UserPrefs.Current != null)
		{
			var search = PXSelect<Users>.Search<Users.pKID>(Base, UserPrefs.Current.UserID);
			if (search != null && search.Count > 0)
			{
				var username = ((Users)search[0][typeof(Users)]).Username;
				return GetUserTimeZoneId(username);
			}
		}
		return null;
	}

	public virtual string GetUserTimeZoneId(string username)
	{
		var set = PXSelectJoin<UserPreferences,
			InnerJoin<Users, On<Users.pKID, Equal<UserPreferences.userID>>>,
			Where<Users.username, Equal<Required<Users.username>>>>.
			Select(Base, username);
		return set != null && set.Count > 0
			? ((UserPreferences)set[0][typeof(UserPreferences)]).TimeZone
			: null;
	}

	[PXHidden]
	public class FieldStateFilter : PXBqlTable, IBqlTable
	{

		#region UserRolesFieldState
		[PXBool]
		[PXUIField(DisplayName = "User Roles")]
		[PXDefault(false)]
		public virtual bool? UserRolesFieldState { get; set; }
		public abstract class userRolesFieldState : PX.Data.BQL.BqlBool.Field<userRolesFieldState> { }
		#endregion

		#region UsernameEnabled
		/// <summary>
		/// Determines whether to enable to username box.
		/// </summary>
		[PXBool]
		[PXDefault(false)]
		public virtual bool? UsernameEditMode { get; set; }
		public abstract class usernameEditMode : PX.Data.BQL.BqlBool.Field<usernameEditMode> { }
		#endregion

		#region UsernameHideEditButton
		/// <summary>
		/// Determines whether to enable to username box.
		/// </summary>
		[PXBool]
		[PXDefault(true)]
		public virtual bool? UsernameEditButton { get; set; }
		public abstract class usernameEditButton : PX.Data.BQL.BqlBool.Field<usernameEditButton> { }
		#endregion
	}
}
#nullable restore


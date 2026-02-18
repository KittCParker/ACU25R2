using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.EP;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;

namespace PX.Objects.Portals;

#nullable disable
public class SPCompanyMaint : PXGraph<SPCompanyMaint>
{
	public PXSelect<BAccount, Where2<Match<Current<AccessInfo.userName>>, And<BAccount.bAccountID, Equal<Restriction.currentAccountID>>>> BAccount;

	public PXSave<BAccount> Save;

	public PXCancel<BAccount> Cancel;

	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active

	public class DefContactAddress : DefContactAddressExt<SPCompanyMaint, BAccount, BAccount.acctName> { }

	#region Address Lookup Extension

	/// <exclude/>
	public class SPCompanyMaint1AddressLookupExtension : PX.Objects.CR.Extensions.AddressLookupExtension<SPCompanyMaint, BAccount, Address>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
		protected override string AddressView => nameof(DefContactAddress.DefAddress);
	}

	#endregion
}

public class SPCompanyMaintPMExt : SPPayMethodsExt<SPCompanyMaint>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}
}

public class SPCompanyMaintExt : SPBaseExt<SPCompanyMaint, BAccount>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}

	public override void Initialize()
	{
		base.Initialize();

		Base.Save.SetCaption(SPMessages.Save);
		Base.Save.SetImageKey(null);
		Base.Save.SetConnotation(ActionConnotation.Primary);

		Base.Cancel.SetCaption(SPMessages.Cancel);
		Base.Cancel.SetImageKey(null);
		Base.Cancel.SetConnotation(ActionConnotation.None);

		Base.BAccount.Cache.AllowInsert = false;

		SetActionVisibility();
	}

	private void SetActionVisibility()
	{
		foreach (string action in Base.Actions.Keys)
		{
			Base.Actions[action].SetVisible(false);
		}

		openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
		Base.Save.SetVisible(true);
		Base.Cancel.SetMapViewRights(PXCacheRights.Update);
		Base.Cancel.SetMapEnableRights(PXCacheRights.Update);
		Base.Cancel.SetVisible(Base.Cancel.GetEnabled());
	}

	#region Selects

	[PXCopyPasteHiddenView]
	public SelectFrom<CR.Contact>
		.LeftJoin<Users>.On<Users.pKID.IsEqual<CR.Contact.userID>>
		.LeftJoin<Address>.On<Address.addressID.IsEqual<CR.Contact.defAddressID>>
		.LeftJoin<CRContactClass>.On<CRContactClass.classID.IsEqual<CR.Contact.classID>>
		.LeftJoin<UsersInRoles>.On<UsersInRoles.username.IsEqual<Users.username>>
		.LeftJoin<EPLoginType>.On<EPLoginType.loginTypeID.IsEqual<Users.loginTypeID>>
		.Where<CR.Contact.bAccountID.IsEqual<AccessInfo.bAccountID.FromCurrent>
			.And<CR.Contact.contactType.IsEqual<CR.ContactTypesAttribute.person>>
			.And<CRContactClass.isInternal.IsNotEqual<True>>>
		.AggregateTo<GroupBy<CR.Contact.contactID, GroupBy<Users.username>>>
		.OrderBy<CR.Contact.displayName.Asc>
		.View Contacts;
	#endregion

	#region Actions
	public PXAction<CR.Contact> NewContact;
	[PXUIField(DisplayName = "New Contact", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton(Tooltip = "Create a New Contact")]
	public virtual void newContact()
	{
		var graph = PXGraph.CreateInstance<SPContactMaint>();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
	}

	public PXAction<CR.Contact> ViewContact;
	[PXUIField(DisplayName = "View Contact", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable viewContact(PXAdapter adapter)
	{
		var graph = PXGraph.CreateInstance<SPContactMaint>();
		graph.Clear();
		graph.Contact.Current = Contacts.Current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		return adapter.Get();
	}
	#endregion

	[PXMergeAttributesAttribute(Method = MergeMethod.Append)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Required), true)]
	[PXDefault]
	protected virtual void _(Events.CacheAttached<Contact.eMail> e) { }

	protected virtual void _(Events.RowSelected<BAccount> e)
	{
		// need to optimize this as this gets called many times. issue is that some extensions are getting loaded after this graph initialization and those extensions contain actions which show up
		SetActionVisibility();

		PXUIFieldAttribute.SetEnabled<BAccount.acctName>(e.Cache, null, false);
	}

}
#nullable restore


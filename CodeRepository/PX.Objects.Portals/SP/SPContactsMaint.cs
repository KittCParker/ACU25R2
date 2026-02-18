using PX.Data;
using PX.Data.BQL.Fluent;
using PX.EP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;

namespace PX.Objects.Portals
{
	#nullable disable
	public class SPContactsMaint : PXGraph<SPContactsMaint>
	{
		#region Select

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

		#region Action
		public PXAction<CR.Contact> NewContact;
		[PXUIField(DisplayName = "New Contact", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Tooltip = "Create a New Contact")]
		public virtual void newContact()
		{
			var graph = PXGraph.CreateInstance<SPContactMaint>();
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		}
		#endregion

		#region CacheAttached
		#endregion
	}

	public class SPContactsMaintExt : SPBaseExt<SPContactsMaint, CR.Contact>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
	}
#nullable restore
}

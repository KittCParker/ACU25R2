using PX.Data;
using System;
using System.Collections;
using PX.Common;
using PX.EP;
using PX.Objects.CR;
using PX.SM;

namespace PX.Objects.Portals
{
	#region SPContactSelectorAttribute

	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
	public class SPContactProductSelectorAttribute : PXCustomSelectorAttribute
	{
		public SPContactProductSelectorAttribute(params Type[] contactTypes)
			: base(typeof(Contact.contactID))
		{
			base.DescriptionField = typeof(Contact.displayName);
			base.Filterable = true;
		}

		public override Type DescriptionField
		{
			get { return base.DescriptionField; }
			set { }
		}

		public override bool Filterable
		{
			get { return base.Filterable; }
			set { }
		}

		public IEnumerable GetRecords()
		{
			foreach (BAccount _bAccount in PXSelect<BAccount,
				Where<BAccount.bAccountID, Equal<Required<BAccount.bAccountID>>>>.Select(this._Graph,
																									 BAccountHelper.ReadCurrentAccount()
																										 .With(_ => _.BAccountID)))
			{
				foreach (var contact in PXSelectJoin<Contact,
					LeftJoin<BAccount, On<BAccount.bAccountID, Equal<Contact.bAccountID>>,
						LeftJoin<Address, On<Address.addressID, Equal<Contact.defAddressID>>,
							LeftJoin<Users, On<Users.pKID, Equal<Contact.userID>>,
								LeftJoin<EPLoginType, On<EPLoginType.loginTypeID, Equal<Users.loginTypeID>>,
								LeftJoin<CRContactClass, On<CRContactClass.classID, Equal<Contact.classID>>>>>>>,
					Where2<Where<CRContactClass.isInternal, Equal<False>, Or<CRContactClass.isInternal, IsNull>>,
						And<Contact.contactType, Equal<ContactTypesAttribute.person>,
						And<Contact.bAccountID, Equal<Required<Contact.bAccountID>>>>>>.Select(this._Graph, _bAccount.BAccountID))

					yield return contact;

			}
		}
	}
	#endregion

}

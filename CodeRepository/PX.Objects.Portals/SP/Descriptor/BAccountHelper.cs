using System;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.SM;

namespace PX.Objects.Portals
{
#nullable disable
	public static class BAccountHelper
	{
		private static BAccountUserDefinition BaccountDefinition
		{
			get
			{
				BAccountUserDefinition definition = PXDatabase.GetSlot<BAccountUserDefinition>("BAccountByUser" + PXAccess.GetUserName(), typeof(BAccount), typeof(Contact), typeof(Users));

				if (definition.Account == null)
				{
					Guid userId = PXAccess.GetUserID();
					if (userId == Guid.Empty) return definition;
					lock (definition)
					{
						definition.Find(userId);
					}
				}
				return definition;

			}
		}
		private static ContactUserDefinition ContactDefinition
		{
			get
			{
				ContactUserDefinition definition = PXDatabase.GetSlot<ContactUserDefinition>("ContactByUser" + PXAccess.GetUserName(), typeof(Contact), typeof(Users));

				if (definition.Contact == null)
				{
					Guid userId = PXAccess.GetUserID();
					if (userId == Guid.Empty) return definition;
					lock (definition)
					{
						definition.Find(userId);
					}
				}
				return definition;
			}
		}

		public static BAccount ReadCurrentAccount()
		{
			BAccount acc = BaccountDefinition.Account;
			if (acc == null)
			{
				if (PXGraph.ProxyIsActive || Translation.ResourceCollectingManager.IsStringCollecting)
				{
					return new BAccount { AcctCD = "C1", Status = CustomerStatus.Active };
				}

				throw new Exception(ErrorMessages.InvalidExternalAccount);
			}
			return acc;
		}

		public static Contact ReadCurrentContact()
		{
			Contact cont = ContactDefinition.Contact;

			if (cont == null)
			{
				if (PXGraph.ProxyIsActive || PX.Translation.ResourceCollectingManager.IsStringCollecting)
				{
					return new Contact { FullName = "A B" };
				}

				throw new Exception(ErrorMessages.InvalidOperationException);
			}
			return cont;
		}
	}

	public class Restriction
	{
		public sealed class currentAccountID : BqlInt.Constant<currentAccountID>
		{
			public currentAccountID() : base(BAccountHelper.ReadCurrentAccount().BAccountID.GetValueOrDefault(0)) { }
		}

		public sealed class currentContactID : BqlInt.Constant<currentContactID>
		{
			public currentContactID() : base(BAccountHelper.ReadCurrentContact().ContactID.GetValueOrDefault(0)) { }
		}

		public sealed class currentUserID : BqlGuid.Constant<currentUserID>
		{
			public currentUserID() : base(PXAccess.GetUserID()) { }
		}

		public class PortalCustomers : IBqlConstants,
			IBqlConstantsOf<IImplement<IBqlEquitable>>,
			IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlInt>>>
		{
			/// <summary>
			/// 
			/// </summary>
			/// <param name="graph"></param>
			/// <returns></returns>
			public IEnumerable<object> GetValues(PXGraph graph)
			{
				return PXAccess.GetBAccountIDTree().Cast<object>();
			}
		}
		public class PortalConsolidatedCustomers : IBqlConstants,
			IBqlConstantsOf<IImplement<IBqlEquitable>>,
			IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlInt>>>
		{
			/// <summary>
			/// 
			/// </summary>
			/// <param name="graph"></param>
			/// <returns></returns>
			public IEnumerable<object> GetValues(PXGraph graph)
			{
				if (graph == null)
					return new List<object>();
				return CustomerFamilyHelper
					.GetCustomerFamily<AR.Override.BAccount.consolidatingBAccountID>(graph,
						BAccountHelper.ReadCurrentAccount().BAccountID.GetValueOrDefault(0))
					.Where(customerInfo => customerInfo.BusinessAccount.BAccountID != null)
					.Select(customerInfo => customerInfo.BusinessAccount.BAccountID)
					.Cast<object>();

			}
		}
	}

	#region Definition Classes

	public class BAccountUserDefinition
	{
		public BAccount Account; 

		public void Find(Guid userID)
		{
			if (userID == Guid.Empty) return;

			// Acuminator disable once PX1003 NonSpecificPXGraphCreateInstance [Justification]
			var res = PXSelectJoin<BAccount,
				InnerJoin<Contact, On<Contact.bAccountID, Equal<BAccount.bAccountID>>>,
				Where<Contact.userID, Equal<Required<Contact.userID>>>>.
				Select(new PXGraph(), userID);

			if (res != null && res.Count > 0)
			{
				Account = (BAccount)res[0][typeof(BAccount)]; 
			}
		}
	}

	public class ContactUserDefinition
	{
		public Contact Contact;
		public void Find(Guid userID)
		{
			if (userID == Guid.Empty) return;

			// Acuminator disable once PX1003 NonSpecificPXGraphCreateInstance [Justification]
			var res = PXSelect<Contact, Where<Contact.userID, Equal<Required<Contact.userID>>>>.Select(new PXGraph(), userID);

			if (res != null && res.Count > 0)
			{
				Contact = (Contact)(res[0][typeof(Contact)]);
			}
		}
	}

	#endregion
#nullable restore
}


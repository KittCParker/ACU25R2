using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CA.BankFeed
{
	internal class BankFeedUserDataProvider
	{
		public virtual string GetUserForOrganization(int organizationId)
		{
			var collection = Definition.GetOrganizationToUserMapFromSlot();
			collection.TryGetValue(organizationId, out string userId);
			return userId;
		}

		private class Definition : IPrefetchable
		{
			const string key = "BankFeedUserCollection";
			public IReadOnlyDictionary<int, string> OrganizationToUserMap { get; private set; }

			public void Prefetch()
			{
				OrganizationToUserMap = PXDatabase.Select<CABankFeedUser>().RowCast<CABankFeedUser>()
					.ToDictionary(i => i.OrganizationID.Value, i => i.ExternalUserID);
			}

			public static IReadOnlyDictionary<int, string> GetOrganizationToUserMapFromSlot()
			{
				var def = PXDatabase.GetSlot<Definition>(key, typeof(CABankFeedUser));
				return def.OrganizationToUserMap;
			}
		}
	}
}

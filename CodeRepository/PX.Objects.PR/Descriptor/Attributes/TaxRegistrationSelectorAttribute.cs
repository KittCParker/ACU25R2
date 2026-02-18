using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PR
{
	public class TaxRegistrationSelectorAttribute : PXCustomSelectorAttribute
	{
		public TaxRegistrationSelectorAttribute()
			: base(typeof(PRTaxRegistration.taxRegistrationID))
		{
			DescriptionField = typeof(PRTaxRegistration.entities);
		}

		protected virtual IEnumerable GetRecords()
		{
			if (PXLongOperation.GetStatus(_Graph.UID) == PXLongRunStatus.NotExists)
			{
				var userRoles = SelectFrom<PX.SM.UsersInRoles>
					.Where<PX.SM.UsersInRoles.username.IsEqual<AccessInfo.userName.FromCurrent>>.View.Select(_Graph)
						.RowCast<PX.SM.UsersInRoles>().Select(x => x.Rolename).ToHashSet();

				var taxRegistrationList = SelectFrom<PRTaxRegistration>.View.Select(_Graph).ToList();

				foreach (PRTaxRegistration taxRegistration in taxRegistrationList)
				{
					var organizations = SelectFrom<Organization>
						.InnerJoin<BAccount>.On<BAccount.bAccountID.IsEqual<Organization.bAccountID>>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>>
						.View.Select(_Graph, taxRegistration.TaxRegistrationID).FirstTableItems.ToList();

					var branches = SelectFrom<Branch>
						.InnerJoin<BAccount>.On<BAccount.bAccountID.IsEqual<Branch.bAccountID>>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>>
						.View.Select(_Graph, taxRegistration.TaxRegistrationID).FirstTableItems.ToList();

					var hasAccessToAllOrg = organizations.All(org => org.RoleName != null && userRoles.Contains(org.RoleName));
					var hasAccessToAllBranches = branches.All(branch => branch.RoleName != null && userRoles.Contains(branch.RoleName));

					if (!hasAccessToAllOrg || !hasAccessToAllBranches)
					{
						continue;
					}

					List<string> companiesAndBranches = new List<string>();

					companiesAndBranches.AddRange(organizations.Select(x => x.OrganizationName));
					companiesAndBranches.AddRange(branches.Select(x => x.AcctName));

					taxRegistration.Entities = string.Join(", ", companiesAndBranches);

					yield return taxRegistration;
				}
			}
		}
	}
}

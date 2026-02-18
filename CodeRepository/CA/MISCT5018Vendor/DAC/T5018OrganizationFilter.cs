using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using static PX.Data.PXAccess;

namespace PX.Objects.Localizations.CA
{
	/// <exclude/>
	[PXHidden]
	[Serializable]
	[PXCacheName("T5018 Organization Report Details Filter")]
	public class T5018OrganizationFilter : Organization, IBqlTable
	{
		#region Report Fields

		#region OrganizationID
		public new abstract class organizationID : BqlInt.Field<organizationID> { }
		[PXSelector(typeof(SearchFor<Organization.organizationID>.In<
				SelectFrom<Organization>.
				InnerJoin<T5018MasterTable>.On<Organization.organizationID.IsEqual<T5018MasterTable.organizationID>>.
				AggregateTo<GroupBy<Organization.organizationID>>>),
			SubstituteKey = typeof(Organization.organizationCD))]
		[PXDBInt]
		public override int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#endregion
	}
}

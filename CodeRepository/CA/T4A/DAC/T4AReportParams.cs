using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.Localizations.CA.Messages;
using static PX.Objects.Localizations.CA.CanadianVendor;

namespace PX.Objects.Localizations.CA
{
	[PXHidden]
	public class T4ADetailsFilter : PXBqlTable, IBqlTable
	{
		#region OrgBAccountIDfilter
		public abstract class orgBAccountIDfilter : BqlInt.Field<orgBAccountIDfilter> { }
		[PXSelector(typeof(
			SearchFor<BAccountR.bAccountID>
			.In<SelectFrom<BAccountR>
				.InnerJoin<T4AMasterTable>.On<T4AMasterTable.orgBAccountID.IsEqual<BAccountR.bAccountID>>
			.AggregateTo<GroupBy<T4AMasterTable.orgBAccountID>>>),
			new Type[] {typeof(BAccountR.acctCD), typeof(BAccountR.acctName)},
			SubstituteKey = typeof(BAccountR.acctCD))]
		[PXUIField(DisplayName = "Payer")]
		[PXInt()]
		public int? OrgBAccountIDfilter { get; set; }
		#endregion

		#region YearFilter
		public abstract class yearFilter : BqlString.Field<yearFilter> { }
		[PXSelector(typeof(
			SearchFor<T4AMasterTable.year>
			.In<SelectFrom<T4AMasterTable>.Where<T4AMasterTable.orgBAccountID.IsEqual<T4ADetailsFilter.orgBAccountIDfilter.FromCurrent>>
				.AggregateTo<GroupBy<T4AMasterTable.year>>>),
			new Type[] {typeof(T4AMasterTable.year)})]
		[PXString(4)]
		[PXUIField(DisplayName = "Calendar Year")]
		public virtual string YearFilter { get; set; }
		#endregion

		#region RevisionFilter
		public abstract class revisionFilter : BqlInt.Field<revisionFilter> { }
		[PXSelector(typeof(
			SearchFor<T4AHistoryDetails.revision>
			.In<SelectFrom<T4AHistoryDetails>
				.Where<T4AHistoryDetails.year.IsEqual<T4ADetailsFilter.yearFilter.FromCurrent>
					.And<T4AHistoryDetails.revision.IsGreater<decimal0>>
					.And<Where<T4AHistoryDetails.branchID, Inside<T4ADetailsFilter.orgBAccountIDfilter.FromCurrent>>>>
			.AggregateTo<GroupBy<T4AHistoryDetails.revision>>>),
			new Type[] { typeof(T4AHistoryDetails.revision) })]
		[PXInt()]
		[PXUIField(DisplayName = "Revision")]
		public virtual int? RevisionFilter { get; set; }
		#endregion

		#region T4ABoxFilter
		public abstract class t4ABoxFilter : BqlType<IBqlString, string>.Field<t4ABoxFilter> { }
		[PXDBString]
		[PXDefault(T4ABoxListAttribute.Box48)]
		[T4ABoxList]
		[PXUIField(DisplayName = "T4A Box")]

		public string T4ABoxFilter
		{
			get;
			set;
		}
		#endregion

		#region VendorIdFilter
		public abstract class vendorIdFilter : BqlInt.Field<vendorIdFilter> { }
		[PXInt]
		[PXSelector(typeof(
			SearchFor<Vendor.bAccountID>
			.In<SelectFrom<Vendor>
				.InnerJoin<T4AHistoryDetails>.On<T4AHistoryDetails.vendorID.IsEqual<Vendor.bAccountID>>
			.Where<T4AHistoryDetails.year.IsEqual<T4ADetailsFilter.yearFilter.FromCurrent>
				.And<T4AHistoryDetails.revision.IsEqual<T4ADetailsFilter.revisionFilter.FromCurrent>>
				.And<Where<T4AHistoryDetails.branchID, Inside<T4ADetailsFilter.orgBAccountIDfilter.FromCurrent>>>>
			.AggregateTo<GroupBy<Vendor.bAccountID>>>),
			new Type[] {typeof(Vendor.acctCD), typeof(Vendor.acctName)},
			SubstituteKey = typeof(Vendor.acctCD))]
		[PXUIField(DisplayName = "Vendor")]
		public int? VendorIdFilter { get; set; }
		#endregion
	}
}

using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.Localizations.CA.Messages;
using PX.Objects.AP;
using PX.Data.BQL;
using PX.Objects.GL.Attributes;
using static PX.Data.AccessInfo;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	///<summary>
	///The current amounts that are reported in the CRA T4A tax report.
	///If <see cref="T4AHistory.Revision"/> is equal to 0, the record contains the latest amount to be reported.
	///If <see cref="T4AHistory.Revision"/> is greater than 0, the record contains historical data that was used to prepare that particular revision of the report.
	///Report revisions are stored in <see cref="T4AMasterTable"/>.
	///</summary>
	[Serializable()]
	[PXCacheName(T4AMessages.T4AHistory)]
	[T4AReportingAmtAccumulator]
	public class T4AHistory : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<T4AHistory>.By<branchID, vendorID, boxNbr, year, revision>
		{
			public static T4AHistory Find(PXGraph graph, int? branchID, int? vendorID, string boxNbr, string year, int? revision) =>
				FindBy(graph, branchID, vendorID, boxNbr, year, revision);
		}

		#endregion

		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		/// <summary>
		/// The branch ID of associated payments.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public virtual int? BranchID { get; set; }
		#endregion

		#region VendorID
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		/// <summary>
		/// The identifier of the T4A <see cref="Vendor"/> record.
		/// </summary>
		/// <value>
		/// The value corresponds to the <see cref="Vendor.BAccountID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXDefault()]
		public virtual int? VendorID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		/// <summary>
		/// The financial year to which T4A information belongs.
		/// </summary>
		[PXDBString(4, IsKey = true, IsFixed = true)]
		[PXDefault()]
		public virtual string Year { get; set; }
		#endregion

		#region BoxNbr
		public abstract class boxNbr : BqlString.Field<boxNbr> { }
		/// <summary>
		/// The number (ordinal) of the box on T4A form.
		/// </summary>
		/// <value>
		/// The value corresponds to the <see cref="CanadianVendor.T4ADefaultBox"/> field.
		/// </value>
		[PXDBString(IsKey = true)]
		[PXDefault()]
		public virtual string BoxNbr { get; set; }
		#endregion

		#region Revision
		public abstract class revision : BqlInt.Field<revision> { }
		/// <summary>
		/// The revision number.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public virtual int? Revision { get; set; }
		#endregion

		#region HistAmt
		public abstract class histAmt : BqlDecimal.Field<histAmt> { }
		/// <summary>
		/// The amount (YTD) of the corresponding type of payments paid to the vendor specified in the <see cref="VendorID"/> field.
		/// </summary>
		[CM.PXDBBaseCury()]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? HistAmt { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp()]
		public virtual byte[] tstamp { get; set; }
		#endregion
	}

	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<T4AHistory>.Where<T4AHistory.revision.IsGreater<decimal0>>
			.AggregateTo<
				GroupBy<T4AHistory.branchID>,
				GroupBy<T4AHistory.vendorID>,
				GroupBy<T4AHistory.year>,
				GroupBy<T4AHistory.boxNbr>,
				Max<T4AHistory.revision>>))]
	public class T4AHistoryLatest : PXBqlTable, IBqlTable
	{
		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.branchID))]
		public virtual int? BranchID { get; set; }
		#endregion

		#region VendorID
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.vendorID))]
		[PXDefault()]
		public virtual int? VendorID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		[PXDBString(4, IsKey = true, IsFixed = true, BqlField = typeof(T4AHistory.year))]
		[PXDefault()]
		public virtual string Year { get; set; }
		#endregion

		#region BoxNbr
		public abstract class boxNbr : BqlString.Field<boxNbr> { }
		[PXDBString(IsKey = true, BqlField = typeof(T4AHistory.boxNbr))]
		[PXDefault()]
		public virtual string BoxNbr { get; set; }
		#endregion

		#region Revision
		public abstract class revision : BqlInt.Field<revision> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.revision))]
		public virtual int? Revision { get; set; }
		#endregion

		#region HistAmt
		public abstract class histAmt : BqlDecimal.Field<histAmt> { }
		[CM.PXDBBaseCury(BqlField = typeof(T4AHistory.histAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? HistAmt { get; set; }
		#endregion
	}

	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<T4AHistoryLatest>
		.InnerJoin<T4AHistory>
			.On<T4AHistoryLatest.branchID.IsEqual<T4AHistory.branchID>
				.And<T4AHistoryLatest.vendorID.IsEqual<T4AHistory.vendorID>
				.And<T4AHistoryLatest.year.IsEqual<T4AHistory.year>
				.And<T4AHistoryLatest.boxNbr.IsEqual<T4AHistory.boxNbr>
				.And<T4AHistoryLatest.revision.IsEqual<T4AHistory.revision>>>>>>))]
	public class T4AHistoryLatestAmount : PXBqlTable, IBqlTable
	{
		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.branchID))]
		public virtual int? BranchID { get; set; }
		#endregion

		#region VendorID
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.vendorID))]
		[PXDefault()]
		public virtual int? VendorID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		[PXDBString(4, IsKey = true, IsFixed = true, BqlField = typeof(T4AHistory.year))]
		[PXDefault()]
		public virtual string Year { get; set; }
		#endregion

		#region BoxNbr
		public abstract class boxNbr : BqlString.Field<boxNbr> { }
		[PXDBString(IsKey = true, BqlField = typeof(T4AHistory.boxNbr))]
		[PXDefault()]
		public virtual string BoxNbr { get; set; }
		#endregion

		#region Revision
		public abstract class revision : BqlInt.Field<revision> { }
		[PXDBInt(IsKey = true, BqlField = typeof(T4AHistory.revision))]
		public virtual int? Revision { get; set; }
		#endregion

		#region HistAmt
		public abstract class histAmt : BqlDecimal.Field<histAmt> { }
		[CM.PXDBBaseCury(BqlField = typeof(T4AHistory.histAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? HistAmt { get; set; }
		#endregion
	}
}

using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Data;
using PX.Objects.Localizations.CA.Messages;
using System;
using PX.Objects.AP;

namespace PX.Objects.Localizations.CA
{
	///<summary>
	///The details of amounts that are reported in the CRA T4A tax report.
	///The DAC contains amounts that were used to calculate report totals for every document that was included in the report.
	///If <see cref="T4AHistoryDetails.Revision"/> is equal to 0, the record contains the latest amount to be reported.
	///If <see cref="T4AHistoryDetails.Revision"/> is greater than 0, the record contains historical data that was used to prepare that particular revision of the report.
	///Report revisions are stored in <see cref="T4AMasterTable"/>.
	///</summary>
	[Serializable()]
	[PXCacheName(T4AMessages.T4AHistoryDetails)]
	[T4ADetailsAmtAccumulator]
	public class T4AHistoryDetails : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<T4AHistoryDetails>.By<branchID, vendorID, boxNbr, year, revision, docType, refNbr>
		{
			public static T4AHistoryDetails Find(PXGraph graph, int branchID, int vendorID, int boxNbr, string year, int revision, string docType, string refNbr) =>
				FindBy(graph, branchID, vendorID, boxNbr, year, revision, docType, refNbr);
		}

		#endregion

		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		/// <summary>
		/// The branch ID of the associated document.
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
		public virtual int? VendorID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		/// <summary>
		/// The financial year to which T4A information belongs.
		/// </summary>
		[PXDBString(4, IsKey = true, IsFixed = true)]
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
		[PXUIField(DisplayName = "T4A Box")]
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

		#region DocType

		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <summary>
		/// The type of the payment document. 
		/// </summary>
		[PXDBString(3, IsKey = true)]
		public string DocType { get; set; }
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		/// <summary>
		/// The reference number of the payment document.
		/// </summary>
		[PXDBString(15, IsKey = true)]
		public String RefNbr { get; set; }
		#endregion

		#region AmtToReport
		public abstract class amtToReport : BqlDecimal.Field<amtToReport> { }
		/// <summary>
		/// The calculated amount that was included in the CRA T4A tax report.
		/// </summary>
		[CM.PXDBBaseCury()]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount To Report")]
		public virtual decimal? AmtToReport { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp()]
		public virtual byte[] tstamp { get; set; }
		#endregion
	}
}

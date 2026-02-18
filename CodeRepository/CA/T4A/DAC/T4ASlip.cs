using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Data.Update.ExchangeService;
using PX.Objects.AP;
using System;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// A T4A slip.
	/// </summary>
	[PXCacheName("T4A Slip")]
	public class T4ASlip : PXBqlTable, IBqlTable, INotable
	{
		#region Keys
		public class PK : PrimaryKeyOf<T4ASlip>.By<orgBAccountID, vendorID, boxNbr, year, revision>
		{
			public static T4ASlip Find(PXGraph graph, int? orgBAccountID, int? vendorID, string boxNbr, string year, int? revision) =>
				FindBy(graph, orgBAccountID, vendorID, boxNbr, year, revision);
		}
		#endregion

		#region Selected
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected
		{ get; set; }
		#endregion

		#region OrgBAccountID
		public abstract class orgBAccountID : BqlInt.Field<orgBAccountID> { }
		/// <summary>
		/// The <see cref="BAccount.BAccountID">business account ID</see> of the organization.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public int? OrgBAccountID { get; set; }
		#endregion

		#region VendorID
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		/// <summary>
		/// The identifier of the T4A <see cref="Vendor"/> record.
		/// </summary>
		/// <value>
		/// The value corresponds to the <see cref="Vendor.BAccountID"/> field.
		/// </value>
		[Vendor(DescriptionField = typeof(Vendor.acctName), IsKey = true)]
		[PXDefault()]
		public virtual int? VendorID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		/// <summary>
		/// The financial year to which the T4A slip belongs.
		/// </summary>
		[PXDBString(4, IsKey = true, IsFixed = true)]
		[PXUIField(DisplayName = "Year", IsReadOnly = true, Visibility = PXUIVisibility.Invisible)]
		[PXDefault()]
		public virtual string Year { get; set; }
		#endregion

		#region BoxNbr
		public abstract class boxNbr : BqlString.Field<boxNbr> { }
		/// <summary>
		/// The number of the box on the T4A form.
		/// </summary>
		/// <value>
		/// The value corresponds to the <see cref="CanadianVendor.T4ADefaultBox"/> field.
		/// </value>
		[PXDBString(IsKey = true)]
		[PXUIField(DisplayName = "T4A Box", IsReadOnly = true)]
		[PXDefault()]
		[T4ABoxList]
		public virtual string BoxNbr { get; set; }
		#endregion

		#region Revision
		public abstract class revision : BqlInt.Field<revision> { }
		/// <summary>
		/// The revision number of the T4A report.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public virtual int? Revision { get; set; }
		#endregion

		#region AmtToReport
		public abstract class amtToReport : BqlDecimal.Field<amtToReport> { }
		/// <summary>
		/// The amount from the T4A report that is submitted to the CRA.
		/// </summary>
		[CM.PXDBBaseCury()]
		[PXUIField(DisplayName = "T4A Amount", IsReadOnly = true)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AmtToReport { get; set; }
		#endregion

		#region Printed
		public abstract class printed : PX.Data.BQL.BqlBool.Field<printed> { }
		/// <summary>
		/// A Boolean value that indicates whether the T4A slip has been printed.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Printed", Enabled = false)]
		public virtual bool? Printed { get; set; }
		#endregion

		#region Emailed
		public abstract class emailed : PX.Data.BQL.BqlBool.Field<emailed> { }
		/// <summary>
		/// A Boolean value that indicates whether the T4A slip has been emailed.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Emailed", Enabled = false)]
		public virtual bool? Emailed { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		protected Guid? _CreatedByID;
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		protected string _CreatedByScreenID;
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID { get; set; }
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		protected DateTime? _CreatedDateTime;
		[PXDBCreatedDateTime()]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp()]
		public virtual byte[] tstamp { get; set; }
		#endregion

		#region NoteID
		public abstract class noteID : BqlGuid.Field<noteID> { }
		[PXNote()]
		public virtual Guid? NoteID { get; set; }
		#endregion
	}
}

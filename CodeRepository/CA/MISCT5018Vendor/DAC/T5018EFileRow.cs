using PX.Data;
using System;
using PX.Data.BQL;
using PX.Objects.Localizations.CA.Messages;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// Rows that are specific to vendor's summarized transactions for a T5018 revision. Each row belongs to <see cref="T5018MasterTable"/> and is comprised of one or multiple <see cref="APInvoiceEFileRevision"/> records.
	/// </summary>
	[Serializable]
	[PXCacheName("T5018 EFile Row")]
	public class T5018EFileRow : PXBqlTable, IBqlTable
	{
		public class PK : PrimaryKeyOf<T5018EFileRow>.By<organizationID, year, revision, bAccountID>
		{
			public static T5018EFileRow Find(PXGraph graph, int? organizationID, string year, string revision, int? bAccountID) =>
			   FindBy(graph, organizationID, year, revision, bAccountID);
		}

		#region Keys

		public static class FK
		{
			public class T5018MasterTableFK : T5018MasterTable.PK.ForeignKeyOf<T5018EFileRow>.By<organizationID, year, revision> { }
		}

		#endregion

		#region Organization ID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		/// <summary>
		/// The organization ID of associated <see cref="T5018MasterTable">revision</see>.
		/// The field is included in <see cref="FK.T5018MasterTableFK"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018MasterTable.OrganizationID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXParent(typeof(FK.T5018MasterTableFK))]
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		/// <summary>
		/// The year of the associated <see cref="T5018MasterTable">revision</see>.
		/// The field is included in <see cref="FK.T5018MasterTableFK"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018MasterTable.Year"/> field.
		/// </value>
		[PXDBString(4, IsKey = true)]
		public virtual string Year
		{
			get;
			set;
		}
		#endregion

		#region Revision
		public abstract class revision : BqlString.Field<revision> { }
		/// <summary>
		/// The revision number of the associated <see cref="T5018MasterTable">revision</see>.
		/// The field is included in <see cref="FK.T5018MasterTableFK"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018MasterTable.Revision"/> field.
		/// </value>
		[PXDBString(3, IsKey = true)]
		[PXUIField(DisplayName = T5018Messages.Revision)]
		public virtual string Revision
		{
			get;
			set;
		}
		#endregion

		#region Organization Name
		public abstract class organizationName : BqlString.Field<organizationName> { }
		/// <summary>
		/// The name of the organization associated with the revision.
		/// </summary>
		[PXDBString(60)]
		[PXUIField(DisplayName = "Payer")]
		public virtual string OrganizationName
		{
			get;
			set;
		}
		#endregion

		#region BAccountID
		public abstract class bAccountID : BqlInt.Field<bAccountID> { }
		/// <summary>
		/// The <see cref="BAccount.BAccountID">business account ID</see> of the associated <see cref="BAccount">vendor's account</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="BAccount.BAccountID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		public virtual int? BAccountID
		{
			get;
			set;
		}
		#endregion

		#region Amount
		public abstract class amount : BqlDecimal.Field<amount> { }
		/// <summary>
		/// The summed amount of <see cref="APAdjust"/> records applicable for the vendor in the revision.
		/// </summary>
		[PXDBDecimal]
		[PXUIField(DisplayName = "Amount to Report")]
		public virtual decimal? Amount
		{
			get;
			set;
		}
		#endregion

		#region Total Service Amount
		public abstract class totalServiceAmount : BqlDecimal.Field<totalServiceAmount> { }
		/// <summary>
		/// The summed amount of <see cref="APAdjust"/> records applicable for the vendor in the revision.
		/// </summary>
		[PXDBDecimal]
		[PXUIField(DisplayName = "Total Service Amount")]
		public virtual decimal? TotalServiceAmount
		{
			get;
			set;
		}
		#endregion

		#region Vendor Account CD
		public abstract class vAcctCD : BqlString.Field<vAcctCD> { }
		/// <summary>
		/// The vendor account CD.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="BAccount.AcctCD"/> field.
		/// </value>
		[PXDBString(30)]
		[PXUIField(DisplayName = "Vendor")]
		public virtual string VAcctCD
		{
			get;
			set;
		}
		#endregion

		#region Vendor Name
		public abstract class vendorName : BqlString.Field<vendorName> { }
		/// <summary>
		/// The name of the vendor.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="BAccount.AcctName"/> field.
		/// </value>
		[PXDBString(60)]
		[PXUIField(DisplayName = "Vendor Name")]
		public virtual string VendorName
		{
			get;
			set;
		}
		#endregion

		#region Tax Registration ID
		public abstract class taxRegistrationID : BqlString.Field<taxRegistrationID> { }
		/// <summary>
		/// The tax registration number of the vendor.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018VendorExt.BusinessNumber"/> field.
		/// </value>
		[PXDBString(50)]
		[PXUIField(DisplayName = "Tax Registration ID")]
		public virtual string TaxRegistrationID
		{
			get;
			set;
		}
		#endregion

		#region AmmendmentRow
		public abstract class amendmentRow : BqlBool.Field<amendmentRow> { }
		/// <summary>
		/// A Boolean value that indicates if the row should be included in an amendment.
		/// </summary>
		[PXDBBool]
		[PXUIField(Visibility = PXUIVisibility.Invisible)]
		[PXDefault(false)]
		public virtual bool? AmendmentRow { get; set; }
		#endregion

		#region Report Type
		public abstract class reportType: BqlString.Field<reportType>
		{
			#region Report Constants
			public const string Original = "O";
			public class original: BqlString.Constant<original>
			{
				public original() : base(Original) { }
			}

			public const string Amended = "A";
			public class amended : BqlString.Constant<amended>
			{
				public amended() : base(Amended) { }
			}

			public const string Canceled = "C";
			public class canceled : BqlString.Constant<canceled>
			{
				public canceled() : base(Canceled) { }
			}
			#endregion
		}
		/// <summary>
		/// String value indicating the report type the row belongs to; Original, Amendment or Cancellation.
		/// </summary>
		[PXDBString]
		[PXStringList(new string[] { reportType.Original, reportType.Amended, reportType.Canceled }, new string[] { T5018Messages.Original, T5018Messages.Amended, T5018Messages.Canceled })]
		[PXUIField(DisplayName = "Report Type", IsReadOnly = true)]
		public virtual string ReportType { get; set; }
		#endregion
	}
}

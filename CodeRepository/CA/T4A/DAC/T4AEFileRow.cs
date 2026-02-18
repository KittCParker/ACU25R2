using PX.Data;
using PX.Data.BQL;
using PX.Objects.Localizations.CA.Messages;
using System;
using static PX.Objects.Localizations.CA.CanadianVendor;

namespace PX.Objects.Localizations.CA
{
	[Serializable]
	[PXHidden]
	[PXVirtual]
	public class T4AEFileRow : PXBqlTable, IBqlTable
	{
		#region CRAReportType
		public abstract class cRAReportType : BqlInt.Field<cRAReportType> { }
		[PXInt(IsKey = true)]
		[PXUIField(DisplayName = "CRA Report Type", Required = true, Enabled = false)]
		public virtual int? CRAReportType
		{
			get;
			set;
		}

		#endregion

		#region Organization ID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		[PXInt(IsKey = true)]
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		[PXString(4, IsKey = true)]
		public virtual string Year
		{
			get;
			set;
		}
		#endregion

		#region Revision
		public abstract class revision : BqlString.Field<revision> { }
		[PXString(3, IsKey = true)]
		[PXUIField(DisplayName = T5018Messages.Revision, Enabled = false)]
		public virtual string Revision
		{
			get;
			set;
		}
		#endregion

		#region BAccountID
		public abstract class bAccountID : BqlInt.Field<bAccountID> { }
		[PXInt(IsKey = true)]
		public virtual int? BAccountID
		{
			get;
			set;
		}
		#endregion

		#region T4A Box		
		public abstract class t4ABox : BqlString.Field<t4ABox>
		{
			#region T4ABoxConstants

			public const string XML = "T4ABox";
			#endregion
		}
		[PXString]
		[T4ABoxList]
		[PXUIField(DisplayName = "T4A Box")]
		public virtual string T4ABox { get; set; }
		#endregion

		#region Amount

		public abstract class amount : BqlDecimal.Field<amount>
		{
			internal const string XML = "Amount";
		}

		[PXDecimal]
		[PXUIField(DisplayName = "Amount to Report")]
		public virtual decimal? Amount { get; set; }

		#endregion

		#region Vendor Account CD
		public abstract class vAcctCD : BqlString.Field<vAcctCD>
		{
			internal const string XML = "AcctCD";
		}
		[PXString(30)]
		public virtual string VAcctCD
		{
			get;
			set;
		}
		#endregion

		#region Vendor Name
		public abstract class vendorName : BqlString.Field<vendorName>
		{
			internal const string XML = "VendorName";
		}
		/// <summary>
		/// The name of the vendor.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="BAccount.AcctName"/> field.
		/// </value>
		[PXString(60)]
		[PXUIField(DisplayName = "Vendor Name")]
		public virtual string VendorName
		{
			get;
			set;
		}
		#endregion

		#region SIN
		public abstract class sIN : BqlString.Field<sIN> { }
		/// <summary>
		/// The tax registration number of the vendor.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018VendorExt.BusinessNumber"/> field.
		/// </value>
		[PXString(50)]
		[PXUIField(DisplayName = "SIN")]
		public virtual string SIN
		{
			get;
			set;
		}
		#endregion

		#region Program Account Number
		public abstract class programNumber : BqlString.Field<programNumber> { }
		[PXString(50)]
		[PXUIField(DisplayName = "Program Account Number")]
		public virtual string ProgramNumber
		{
			get;
			set;
		}
		#endregion

		#region Report Type
		public abstract class reportType : BqlString.Field<reportType>
		{
			#region Report Constants
			public const string Original = "O";
			public class original : BqlString.Constant<original>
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
		[PXString]
		[PXStringList(new string[] { reportType.Original, reportType.Amended, reportType.Canceled }, new string[] { T5018Messages.Original, T5018Messages.Amended, T5018Messages.Canceled })]
		public virtual string ReportType { get; set; }
		#endregion

		#region Fields for T4A Slip pdf
		public abstract class firstName : BqlString.Field<firstName> { }
		[PXString]
		public virtual string FirstName { get; set; }

		public abstract class lastName : BqlString.Field<lastName> { }
		[PXString]
		public virtual string LastName { get; set; }

		public abstract class initial : BqlString.Field<initial> { }
		[PXString]
		public virtual string Initial { get; set; }

		public abstract class addrLine1 : BqlString.Field<addrLine1> { }
		[PXString]
		public virtual string AddrLine1 { get; set; }

		public abstract class addrLine2 : BqlString.Field<addrLine2> { }
		[PXString]
		public virtual string AddrLine2 { get; set; }

		public abstract class cityName : BqlString.Field<cityName> { }
		[PXString]
		public virtual string CityName { get; set; }

		public abstract class provCD : BqlString.Field<provCD> { }
		[PXString]
		public virtual string ProvCD { get; set; }

		public abstract class postalCD : BqlString.Field<postalCD> { }
		[PXString]
		public virtual string PostalCD { get; set; }

		#endregion
	}
}

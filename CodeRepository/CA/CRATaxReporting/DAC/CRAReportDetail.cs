using PX.Data;
using System;
using PX.Data.BQL;
using PX.Objects.Localizations.CA.Messages;
using static PX.Objects.Localizations.CA.CanadianVendor;

namespace PX.Objects.Localizations.CA
{
	[PXHidden]
	public class CRAReportDetail : PXBqlTable, IBqlTable
	{
		#region CRAReportType
		public abstract class cRAReportType : BqlInt.Field<cRAReportType> { }
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "CRA Report Type", Required = true)]
		public virtual int? CRAReportType
		{
			get;
			set;
		}

		#endregion

		#region Organization ID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		[PXDBInt(IsKey = true)]
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		[PXDBString(4, IsKey = true)]
		public virtual string Year
		{
			get;
			set;
		}
		#endregion

		#region Revision
		public abstract class revision : BqlString.Field<revision> { }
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
		[PXDBInt(IsKey = true)]
		public virtual int? BAccountID
		{
			get;
			set;
		}
		#endregion

		#region Amount
		public abstract class amount : BqlDecimal.Field<amount> { }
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
		[PXDBBool]
		[PXUIField(Visibility = PXUIVisibility.Invisible)]
		[PXDefault(false)]
		public virtual bool? AmendmentRow { get; set; }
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
		[PXDBString]
		[PXStringList(new string[] { reportType.Original, reportType.Amended, reportType.Canceled }, new string[] { T5018Messages.Original, T5018Messages.Amended, T5018Messages.Canceled })]
		[PXUIField(DisplayName = "Report Type", IsReadOnly = true)]
		public virtual string ReportType { get; set; }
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

		#region T4A Box		
		public abstract class t4ABox : BqlString.Field<t4ABox>
		{
			#region T4ABoxConstants

			public const string Box20 = "20";
			public class box20 : BqlString.Constant<box20>
			{
				public box20() :
					base(Box20)
				{ }
			}

			public const string Box28 = "28";
			public class box28 : BqlString.Constant<box28>
			{
				public box28() :
					base(Box28)
				{ }
			}

			public const string Box48 = "48";
			public class box48 : BqlString.Constant<box48>
			{
				public box48() :
					base(Box48)
				{ }
			}
			#endregion
		}
		[PXString]
		[T4ABoxList]
		[PXUIField(DisplayName = "T4A Box")]
		public virtual string T4ABox { get; set; }
		#endregion
	}
}

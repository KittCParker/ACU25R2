using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.Localizations.CA.Messages;
using System;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// The settings for <see cref="Vendor"/> records. These settings are required for the Canadian Localization functionality.
	/// </summary>
	[Serializable]
	[PXCacheName("Canadian Vendor")]
	public class CanadianVendor : PXBqlTable, IBqlTable
	{

		#region Keys
		public class PK : PrimaryKeyOf<CanadianVendor>.By<vendorID>
		{
			public static CanadianVendor Find(PXGraph graph, int? vendorID) =>
			   FindBy(graph, vendorID);
		}

		public static class FK
		{
			public class BAccountFK : BAccount.PK.ForeignKeyOf<CanadianVendor>.By<vendorID> { }
		}

		#endregion

		#region VendorID
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		/// <summary>
		/// The <see cref="BAccount.BAccountID">business account ID</see> of the associated <see cref="BAccount">vendor's account</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="BAccount.BAccountID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(BAccount.bAccountID))]
		[PXParent(typeof(FK.BAccountFK))]
		public virtual int? VendorID
		{
			get;
			set;
		}
		#endregion

		#region CRAVendorReportingType
		public abstract class craVendorReportingType : BqlType<IBqlInt, int>.Field<craVendorReportingType>
		{
			#region CraVendorReportingTypeConstants

			public const int None = 0;
			public class none : BqlInt.Constant<none>
			{
				public none() :
					base(0)
				{ }
			}

			public const int T5018 = 1;
			public class t5018 : BqlInt.Constant<t5018>
			{
				public t5018() :
					base(T5018)
				{ }
			}

			public const int T4A = 2;
			public class t4A : BqlInt.Constant<t4A>
			{
				public t4A() :
					base(T4A)
				{ }
			}
			#endregion
		}
		/// <summary>
		/// A Boolean value that indicates whether the vendor should be included in T5018 reporting.
		/// </summary>
		[PXDBInt]
		[PXDefault(craVendorReportingType.None)]
		[PXIntList(new int[] { craVendorReportingType.None, craVendorReportingType.T5018, craVendorReportingType.T4A }, new string[] { T4AMessages.None, T4AMessages.T5018, T4AMessages.T4A })]
		[PXUIField(DisplayName = "CRA Reporting Type")]
		public int? CRAVendorReportingType
		{
			get;
			set;
		}
		#endregion

		#region CRAVendorType
		public abstract class craVendorType : BqlType<IBqlInt, int>.Field<craVendorType>
		{
			#region CRAVendorTypeConstants
			public const int Corporation = 1;
			public class corporation : BqlInt.Constant<corporation>
			{
				public corporation() :
					base(Corporation)
				{ }
			}

			public const int Partnership = 2;
			public class partnership : BqlInt.Constant<partnership>
			{
				public partnership() :
					base(Partnership)
				{ }
			}

			public const int Individual = 3;
			public class individual : BqlInt.Constant<individual>
			{
				public individual() :
					base(Individual)
				{ }
			}
			#endregion
		}
		/// <summary>
		/// The type of vendor for CRA reporting.
		/// </summary>
		/// <value>
		/// The field can have one of the following values:
		/// <list>
		/// <item><description><c>1</c>: Corporation</description></item>
		/// <item><description><c>2</c>: Partnership</description></item>
		/// <item><description><c>3</c>: Individual</description></item>
		/// </list>
		/// </value>
		[PXDBInt]
		[PXDefault(craVendorType.Corporation)]
		[PXIntList(new int[] { craVendorType.Corporation, craVendorType.Partnership, craVendorType.Individual }, new string[] { T5018Messages.Corporation, T5018Messages.Partnership, T5018Messages.Individual })]
		[PXUIField(DisplayName = "CRA Vendor Type", Required = true)]
		public int? CRAVendorType
		{
			get;
			set;
		}
		#endregion

		#region CRAInformationReturnsAccountNumber
		public abstract class t5018ProgramNumber : BqlString.Field<t5018ProgramNumber> { }
		/// <summary>
		/// The tax registration ID of the vendor.
		/// </summary>
		[PXDBString(15)]
		[PXUIField(DisplayName = "CRA Information Returns Account Number")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public string T5018ProgramNumber
		{
			get;
			set;
		}
		#endregion

		#region SocialInsuranceNumber
		public abstract class socialInsNum : BqlType<IBqlString, string>.Field<socialInsNum>
		{
			internal const string XML = "sin";
		}
		/// <summary>
		/// The social insurance number of the vendor if the vendor is an individual.
		/// </summary>
		[PXDBString(9, InputMask = "#########")]
		[PXUIField(DisplayName = "SIN")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public string SocialInsNum
		{
			get;
			set;
		}
		#endregion

		#region T4ADefaultBox
		public abstract class t4ADefaultBox : BqlType<IBqlString, string>.Field<t4ADefaultBox>
		{
			#region T4ADefaultBoxConstants
			public class box20 : BqlString.Constant<box20>
			{
				public box20() :
					base(T4ABoxListAttribute.Box20)
				{ }
			}
			public class box28 : BqlString.Constant<box28>
			{
				public box28() :
					base(T4ABoxListAttribute.Box28)
				{ }
			}
			public class box48 : BqlString.Constant<box48>
			{
				public box48() :
					base(T4ABoxListAttribute.Box48)
				{ }
			}
			#endregion
		}
		/// <summary>
		/// The box used by vendor for T4A reporting.
		/// </summary>
		/// <value>
		/// The field can have one of the following values:
		/// <list>
		/// <item><description><c>20</c>: Box 20</description></item>
		/// <item><description><c>28</c>: Box 28</description></item>
		/// <item><description><c>48</c>: Box 48</description></item>
		/// </list>
		/// </value>
		[PXDBString]
		[PXDefault(T4ABoxListAttribute.Box48, PersistingCheck = PXPersistingCheck.Nothing)]
		[T4ABoxList]
		[PXUIField(DisplayName = "T4A Box", Required = true)]

		public string T4ADefaultBox
		{
			get;
			set;
		}
		#endregion

		#region CRAPayrollAccountNumber
		public abstract class t4AProgramNumber : BqlString.Field<t4AProgramNumber>
		{
			internal const string XML = "rcpnt_bn";
		}
		/// <summary>
		/// The tax registration ID of the vendor.
		/// </summary>
		[PXDBString(15)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "CRA Payroll Account Number")]
		public string T4AProgramNumber
		{
			get;
			set;
		}
		#endregion

		#region EmailT4AConsent
		/// <summary>
		/// A Boolean value that indicates whether the vendor provided consent to recieve T4A Slips by e-mail.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Email T4A Slip Consent")]
		public virtual Boolean? EmailT4AConsent { get; set; }
		public abstract class emailT4AConsent : PX.Data.BQL.BqlBool.Field<emailT4AConsent> { }
		#endregion
	}
}

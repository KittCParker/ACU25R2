using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using PX.Objects.Localizations.CA.Messages;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Objects.GL;
using PX.Objects.CR;

namespace PX.Objects.Localizations.CA
{

	/// <summary>
	/// The master record of an organization's T4A revision for a given year.
	/// </summary>
	[Serializable]
	[PXCacheName(T4AMessages.T4AMasterTable)]
	public class T4AMasterTable : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<T4AMasterTable>.By<orgBAccountID, year, revision>
		{
			public static T4AMasterTable Find(PXGraph graph, int orgBAccountID, string year, string revision)
				=> FindBy(graph, orgBAccountID, year, revision);
		}
		public static class FK
		{
			public class Organization : GL.DAC.Organization.PK.ForeignKeyOf<T4AMasterTable>.By<organizationID> { }
			public class Branch : GL.Branch.PK.ForeignKeyOf<T4AMasterTable>.By<branchID> { }
		}
		#endregion

		#region OrgBAccountID
		public abstract class orgBAccountID : BqlInt.Field<orgBAccountID> { }
		/// <summary>
		/// The <see cref="BAccount.BAccountID">business account ID</see> of the organization referenced in <see cref="T4AMasterTable.OrganizationID"/>
		/// or of the branch referenced in <see cref="T4AMasterTable.BranchID"/>.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public int? OrgBAccountID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year>
		{
			internal const string XML = "tx_yr";
		}
		/// <summary>
		/// The year of the revision.
		/// </summary>
		[PXDBString(4, IsKey = true)]
		[PXUIField(DisplayName = T4AMessages.Year, Required = true)]
		public virtual string Year { get; set; }
		#endregion

		#region Revision
		public abstract class revision : BqlString.Field<revision> { }
		/// <summary>
		/// The revision number.
		/// </summary>
		[PXDBString(6, IsKey = true, InputMask = ">CCCCCC")]
		[PXSelector(typeof(SearchFor<revision>.In<
			SelectFrom<T4AMasterTable>.
			Where<orgBAccountID.IsEqual<orgBAccountID.FromCurrent>.
			And<year.IsEqual<year.FromCurrent>>>>),
			new Type[] { typeof(revision), typeof(createdDateTime) },
			ValidateValue = false)]
		[PXUIField(DisplayName = T4AMessages.Revision, Required = true)]
		public virtual string Revision { get; set; }
		#endregion

		#region FromDate
		public abstract class fromDate : BqlDateTime.Field<fromDate> { }
		/// <summary>
		/// The date of the year start.
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "From", IsReadOnly = true)]
		public virtual DateTime? FromDate
		{
			get;
			set;
		}
		#endregion

		#region ToDate
		public abstract class toDate : BqlDateTime.Field<toDate> { }
		/// <summary>
		/// The date of the year end.
		/// </summary>
		[PXDate]
		[PXUIField(DisplayName = "To", IsReadOnly = true)]
		public virtual DateTime? ToDate { get; set; }

		#endregion

		#region OrganizationID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		/// <summary>
		/// The organization ID of the associated organization.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="Organization.OrganizationID"/> field.
		/// </value>
		[Organization(IsDBField = true, DisplayName = T5018Messages.Transmitter)]

		[PXRestrictor(typeof(Where<Organization.organizationLocalizationCode, Equal<localizationCode.cA>>), "Company '{0}' does not have Canadian localization enabled.", typeof(Organization.organizationName))]
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		/// <summary>
		/// The branch ID of associated payments.
		/// </summary>
		[PXDBInt]
		public virtual int? BranchID { get; set; }
		#endregion

		#region Revision Submitted
		public abstract class revisionSubmitted : BqlBool.Field<revisionSubmitted> { }
		/// <summary>
		/// A Boolean value that indicates whether the revision has been submitted to the CRA.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Null)]
		[PXUIField(DisplayName = "E-File Submitted to CRA")]
		public virtual bool? RevisionSubmitted { get; set; }
		#endregion

		#region XmlData
		public abstract class xmlData : BqlString.Field<xmlData> { }
		/// <summary>
		/// The report data.
		/// </summary>
		[PXDBString(8000)]
		[PXUIField(IsReadOnly = true)]
		public virtual string XmlData { get; set; }
		#endregion

		#region XmlCanceled
		public abstract class xmlCanceled : BqlString.Field<xmlCanceled> { }
		/// <summary>
		/// The canceled report data.
		/// </summary>
		[PXDBString(8000)]
		[PXUIField(IsReadOnly = true)]
		public virtual string XmlCanceled { get; set; }
		#endregion

		#region XmlVersion
		public abstract class xmlVersion : BqlString.Field<xmlVersion> { }
		/// <summary>
		/// The XML version.
		/// </summary>
		[PXDBString(8)]
		[PXUIField(IsReadOnly = true)]
		public virtual string XmlVersion { get; set; }
		#endregion

		#region Submission Number
		public abstract class submissionNo : BqlString.Field<submissionNo>
		{
			internal const string XML = "sbmt_ref_id";
		}
		/// <summary>
		/// The submission number of the T5018 filing.
		/// </summary>
		[PXDBString(8, IsUnicode = true)]
		[PXUIField(DisplayName = "Submission Number", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string SubmissionNo { get; set; }
		#endregion

		#region Threshold Amount
		public abstract class thresholdAmount : BqlDecimal.Field<thresholdAmount> { }
		/// <summary>
		/// The threshold amount that defines when to include the summarized row's total amount in the revision.
		/// </summary>
		[PXDBDecimal(2)]
		[PXUIField(DisplayName = T4AMessages.ThresholdAmount, Visibility = PXUIVisibility.Visible)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Null)]
		public virtual decimal? ThresholdAmount { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		protected Guid? _CreatedByID;
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID
		{
			get
			{
				return _CreatedByID;
			}
			set
			{
				_CreatedByID = value;
			}
		}
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		protected string _CreatedByScreenID;
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID
		{
			get
			{
				return _CreatedByScreenID;
			}
			set
			{
				_CreatedByScreenID = value;
			}
		}
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		protected DateTime? _CreatedDateTime;
		[PXDBCreatedDateTime()]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? CreatedDateTime
		{
			get
			{
				return _CreatedDateTime;
			}
			set
			{
				_CreatedDateTime = value;
			}
		}
		#endregion

		#region NoteID

		public abstract class noteID : BqlGuid.Field<noteID> { }

		[PXNote()]
		public virtual Guid? NoteID
		{
			get;
			set;
		}

		#endregion

		#region Reporting Fields

		#region ProgramNumber
		public abstract class programNumber : BqlString.Field<programNumber>
		{
			internal const string XML = "bn";
		}
		/// <summary>
		/// The program number for the organization.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018OrganizationSettings.ProgramNumber"/> field.
		/// </value>
		[PXString(15)]
		[PXUIField(DisplayName = "Program Number", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string ProgramNumber
		{
			get;
			set;
		}
		#endregion

		#region TransmitterNumber
		public abstract class transmitterNumber : BqlString.Field<transmitterNumber>
		{
			internal const string XML = "TransmitterAccountNumber";
			internal const string bn15 = "bn15";
		}
		/// <summary>
		/// The transmitter number for the organization.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="T5018OrganizationSettings.TransmitterNumber"/> field.
		/// </value>
		[PXString(8)]
		[PXUIField(DisplayName = "Transmitter Number", Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string TransmitterNumber
		{
			get;
			set;
		}
		#endregion

		#region AcctName
		public abstract class acctName : PX.Data.BQL.BqlString.Field<acctName>
		{
			internal const string XML1 = "l1_nm";
			internal const string XML2 = "l2_nm";
			internal const string XML3 = "l3_nm";
		}
		/// <summary>
		/// The name of the organization account.
		/// </summary>
		[PXString(60)]
		[PXUIField(DisplayName = "Company Name", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string AcctName
		{
			get;
			set;
		}
		#endregion

		#region Address Line 1
		public abstract class addressLine1 : BqlString.Field<addressLine1>
		{
			internal const string XML = "addr_l1_txt";
		}
		/// <summary>
		/// Address line 1 of the organization.
		/// </summary>
		[PXString(30)]
		[PXUIField(DisplayName = "Address Line 1")]
		public virtual string AddressLine1
		{
			get;
			set;
		}
		#endregion

		#region Address Line 2
		public abstract class addressLine2 : BqlString.Field<addressLine2>
		{
			internal const string XML = "addr_l2_txt";
		}
		/// <summary>
		/// Address line 2 of the organization.
		/// </summary>
		[PXString(30)]
		[PXUIField(DisplayName = "Address Line 2")]
		public virtual string AddressLine2
		{
			get;
			set;
		}
		#endregion

		#region City
		public abstract class city : BqlString.Field<city>
		{
			internal const string XML = "cty_nm";
		}
		/// <summary>
		/// The city of the organization.
		/// </summary>
		[PXString(28)]
		[PXUIField(DisplayName = "City")]
		public virtual string City
		{
			get;
			set;
		}
		#endregion

		#region Province
		public abstract class province : BqlString.Field<province>
		{
			internal const string XML = "prov_cd";
		}
		/// <summary>
		/// The province or state of the organization.
		/// </summary>
		[PXString(2)]
		[PXUIField(DisplayName = "Province")]
		public virtual string Province
		{
			get;
			set;
		}
		#endregion

		#region Country
		public abstract class country : BqlString.Field<country>
		{
			internal const string XML = "cntry_cd";
			internal const string T619XML = "TransmitterCountryCode";
		}
		/// <summary>
		/// The country of the organization.
		/// </summary>
		[PXString(3)]
		[PXUIField(DisplayName = "Country", Required = true)]
		public virtual string Country
		{
			get;
			set;
		}
		#endregion

		#region PostalCode
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode>
		{
			internal const string XML = "pstl_cd";
		}
		/// <summary>
		/// The postal code of the organization.
		/// </summary>
		[PXString(10)]
		[PXUIField(DisplayName = "Postal Code")]
		public virtual string PostalCode
		{
			get;
			set;
		}
		#endregion

		#region Name
		public abstract class name : PX.Data.BQL.BqlString.Field<name>
		{
			internal const string XML = "cntc_nm";
		}
		/// <summary>
		/// The name of the organization's primary contact.
		/// </summary>
		[PXString(22)]
		[PXUIField(DisplayName = "Name", Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string Name
		{
			get;
			set;
		}
		#endregion

		#region Contact Area Code
		public abstract class areaCode : PX.Data.BQL.BqlString.Field<areaCode>
		{
			internal const string XML = "cntc_area_cd";
		}
		/// <summary>
		/// The area code of the phone number of the organization's primary contact.
		/// </summary>
		[PXString(3, InputMask = "###")]
		[PXUIField(DisplayName = "Contact Area Code", Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string AreaCode
		{
			get;
			set;
		}
		#endregion

		#region Phone
		public abstract class phone : PX.Data.BQL.BqlString.Field<phone>
		{
			internal const string XML = "cntc_phn_nbr";
		}
		/// <summary>
		/// The phone number of the organization's primary contact.
		/// </summary>
		[PXString(8)]
		[PXUIField(DisplayName = "Phone", Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string Phone
		{
			get;
			set;
		}
		#endregion

		#region Extension Number
		public abstract class extensionNbr : PX.Data.BQL.BqlString.Field<extensionNbr>
		{
			internal const string XML = "cntc_extn_nbr";
		}
		/// <summary>
		/// The extension number for the organization's primary contact.
		/// </summary>
		[PXString(5, InputMask = "#####")]
		[PXUIField(DisplayName = "Extension Number", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ExtensionNbr
		{
			get;
			set;
		}
		#endregion

		#region Email
		public abstract class email : PX.Data.BQL.BqlString.Field<email>
		{
			internal const string XML = "cntc_email_area";
		}
		/// <summary>
		/// The email of the organization's primary contact.
		/// </summary>
		[PXString(50)]
		[PXUIField(DisplayName = "Email", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string Email
		{
			get;
			set;
		}
		#endregion

		#region Second Email
		public abstract class secondEmail : PX.Data.BQL.BqlString.Field<secondEmail>
		{
			internal const string XML = "sec_cntc_email_area";
		}
		/// <summary>
		/// The second email of the organization's primary contact.
		/// </summary>
		[PXString(50)]
		[PXUIField(DisplayName = "Second Email", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string SecondEmail
		{
			get;
			set;
		}
		#endregion

		#region Language

		public abstract class language : PX.Data.BQL.BqlString.Field<language>
		{
			internal const string XML = "lang_cd";
			#region Language constants
			public const string English = "E";
			public const string French = "F";
			public class english : BqlString.Constant<english>
			{
				public english() : base(English) { }
			}
			public class french : BqlString.Constant<french>
			{
				public french() : base(French) { }
			}
			#endregion
		}
		/// <summary>
		/// The primary language of the organization.
		/// </summary>
		[PXString(50)]
		[PXStringList(new string[] { language.English, language.French }, new string[] { T5018Messages.English, T5018Messages.French })]
		[PXUIField(DisplayName = "Language", Required = true)]
		[PXUnboundDefault(language.English, PersistingCheck = PXPersistingCheck.NullOrBlank)]
		public virtual string Language
		{
			get;
			set;
		}
		#endregion

		#region FilingType
		public abstract class filingType : BqlString.Field<filingType>
		{
			internal const string XML = "rpt_tcd";
			#region Filing constants
			public const string Original = "O";
			public const string Amendment = "A";
			public const string Cancellation = "C";
			public class original : BqlString.Constant<original>
			{
				public original() : base(Original) { }
			}
			public class amendment : BqlString.Constant<amendment>
			{
				public amendment() : base(Amendment) { }
			}

			public class cancellation : BqlString.Constant<cancellation>
			{
				public cancellation() : base(Cancellation) { }
			}
			#endregion
		}
		/// <summary>
		/// The filing type of the revision.
		/// </summary>
		[PXString(50)]
		[PXUnboundDefault(filingType.Original)]
		[PXStringList(new string[] { filingType.Original, filingType.Amendment, filingType.Cancellation }, new string[] { T5018Messages.Original, T5018Messages.Amendment, T5018Messages.Canceled })]
		[PXUIField(DisplayName = "Filing Type", IsReadOnly = true)]
		public virtual string FilingType
		{
			get;
			set;
		}
		#endregion

		#endregion
	}
}

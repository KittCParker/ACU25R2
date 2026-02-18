using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CN.Common.DAC;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.CT;
using PX.Objects.PJ.Common.Descriptor;
using PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes;
using PX.Objects.PJ.DailyFieldReports.PJ.Graphs;
using PX.Objects.PJ.ProjectManagement.PJ.DAC;
using PX.Objects.PM;
using PX.TM;

namespace PX.Objects.PJ.DailyFieldReports.PJ.DAC
{
	/// <summary>
	/// Contains the main properties of a daily field report.
	/// Daily field reports are used by project managers and site supervisors to record observations,
	/// activities, and conditions that occur on a project site every day.
	/// The records of this type are created and edited through the Daily Field Report (PJ304000) form
	/// (which corresponds to the <see cref="DailyFieldReportEntry"/> graph).
	/// </summary>
	[Serializable]
	[PXEMailSource]
	[PXPrimaryGraph(typeof(DailyFieldReportEntry))]
	[PXCacheName(CacheNames.DailyFieldReport)]
	public class DailyFieldReport : BaseCache, IBqlTable, IAssign, PX.CS.Contracts.Interfaces.IAddressLocation
	{
		[PXBool]
		public bool? Selected
		{
			get;
			set;
		}

		[PXDBIdentity]
		public virtual int? DailyFieldReportId
		{
			get;
			set;
		}

		[PXDefault]
		[PXFieldDescription]
		[PXDBString(10, IsKey = true, IsUnicode = true, InputMask = ">CCCCCCCCCC")]
		[PXUIField(DisplayName = "DFR ID", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		[AutoNumber(typeof(ProjectManagementSetup.dailyFieldReportNumberingId), typeof(AccessInfo.businessDate))]
		[PXSelector(
			typeof(SelectFrom<DailyFieldReport>
				.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<projectId>>
				.Where<MatchUserFor<PMProject>>
				.SearchFor<dailyFieldReportCd>))]
		public virtual string DailyFieldReportCd
		{
			get;
			set;
		}

		[PXDBBool]
		[PXDefault(true)]
		[PXUIField]
		public virtual bool? Hold
		{
			get;
			set;
		}

		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? Approved
		{
			get;
			set;
		}

		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? Rejected
		{
			get;
			set;
		}

		[PXDefault]
		[Project(typeof(Where<PMProject.nonProject.IsEqual<False>
				.And<PMProject.baseType.IsEqual<CTPRType.project>>>),
			DisplayName = "Project", Visibility = PXUIVisibility.SelectorVisible)]
		[PXRestrictor(typeof(Where<PMProject.status, Equal<ProjectStatus.active>>), Objects.PM.Messages.InactiveProject, typeof(PMProject.contractCD))]
		[PXUIEnabled(typeof(hold.IsEqual<True>))]
		[PXForeignReference(typeof(Field<projectId>.IsRelatedTo<PMProject.contractID>))]
		public virtual int? ProjectId
		{
			get;
			set;
		}

		[PXDBDate(PreserveTime = false)]
		[PMFinPeriodDateValidation]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "DFR Date", Visibility = PXUIVisibility.SelectorVisible)]
		[PXUIEnabled(typeof(hold.IsEqual<True>))]
		public virtual DateTime? Date
		{
			get;
			set;
		}

		[PXDBString(50, IsUnicode = true)]
		[DailyFieldReportStatus.List]
		[PXDefault(DailyFieldReportStatus.Hold)]
		[PXUIField(DisplayName = "Status", Required = true,
			Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public virtual string Status
		{
			get;
			set;
		}

		[PXDefault(typeof(SearchFor<PMProject.ownerID>
			.Where<PMProject.contractID.IsEqual<projectId.FromCurrent>>))]
		[PXFormula(typeof(Default<projectId>))]
		[Owner(DisplayName = "Project Manager")]
		[PXUIEnabled(typeof(Where<projectId.IsNotNull.And<hold.IsEqual<True>>>))]
		public virtual int? ProjectManagerId
		{
			get;
			set;
		}

		/// <summary>
		/// i
		/// </summary>
		[PXDBCreatedByID]
		[PXUIField(DisplayName = "Created By", Visibility = PXUIVisibility.SelectorVisible)]
		public override Guid? CreatedById
		{
			get;
			set;
		}

		[PXNote]
		[DailyFieldReportSearchable]
		public override Guid? NoteID
		{
			get;
			set;
		}

		[PXInt]
		[PXSelector(
			typeof(Search<EPCompanyTree.workGroupID>),
			SubstituteKey = typeof(EPCompanyTree.description))]
		public virtual int? WorkgroupID
		{
			get;
			set;
		}

		[Owner(IsDBField = false)]
		public virtual int? OwnerID
		{
			get;
			set;
		}

		[PXDBLocalizableString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Site Address")]
		public string SiteAddress
		{
			get;
			set;
		}

		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "City")]
		public string City
		{
			get;
			set;
		}

		[PXDBString(2, IsUnicode = true)]
		[PXUIField(DisplayName = "Country")]
		[Country]
		public string CountryID
		{
			get;
			set;
		}

		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "State")]
		[State(typeof(countryId))]
		public string State
		{
			get;
			set;
		}

		[PXDBString(20, IsUnicode = true)]
		[PXUIField(DisplayName = "Postal Code")]
		[PXZipValidation(typeof(Country.zipCodeRegexp), typeof(Country.zipCodeMask), typeof(countryId))]
		public string PostalCode
		{
			get;
			set;
		}

		[PXDBDecimal(6, MaxValue = 90f, MinValue = -90f)]
		[PXUIField(DisplayName = "Latitude")]
		public decimal? Latitude
		{
			get;
			set;
		}

		[PXDBDecimal(6, MaxValue = 180f, MinValue = -180f)]
		[PXUIField(DisplayName = "Longitude")]
		public decimal? Longitude
		{
			get;
			set;
		}

		[PXDecimal]
		[PXUIField(DisplayName = "Temperature", Enabled = false)]
		[TemperatureLevelConversion]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.weatherServices>))]
		public decimal? TemperatureLevel
		{
			get;
			set;
		}

		[PXDecimal(MinValue = 0)]
		[PXUIField(DisplayName = "Humidity (%)", Enabled = false)]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.weatherServices>))]
		public decimal? Humidity
		{
			get;
			set;
		}

		[PXString]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.weatherServices>))]
		public string Icon
		{
			get;
			set;
		}

		[PXDateAndTime(UseTimeZone = false)]
		[PXUIField(DisplayName = "Time Observed", Enabled = false)]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.weatherServices>))]
		public DateTime? TimeObserved
		{
			get;
			set;
		}
		public string AddressLine1
		{
			get
			{
				return SiteAddress;
			}
			set
			{
				SiteAddress = value;
			}
		}
		public string AddressLine2 { get; set; }
		public string AddressLine3 { get; set; }

		#region Address ISO20022 fields

		#region Department
		public abstract class department : PX.Data.BQL.BqlString.Field<department> { }
		/// <inheritdoc cref="Address.Department" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Department")]
		public virtual string Department { get; set; }
		#endregion
		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		/// <inheritdoc cref="Address.SubDepartment" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Subdepartment")]
		public virtual string SubDepartment { get; set; }
		#endregion
		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		/// <inheritdoc cref="Address.StreetName" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Street Name")]
		public virtual string StreetName { get; set; }

		#endregion
		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		/// <inheritdoc cref="Address.BuildingNumber" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Building Number")]
		public virtual string BuildingNumber { get; set; }
		#endregion
		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		/// <inheritdoc cref="Address.BuildingName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "Building Name")]
		public virtual string BuildingName { get; set; }
		#endregion
		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		/// <inheritdoc cref="Address.Floor" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Floor")]
		public virtual string Floor { get; set; }
		#endregion
		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		/// <inheritdoc cref="Address.UnitNumber" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Unit Number")]
		public virtual string UnitNumber { get; set; }
		#endregion
		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		/// <inheritdoc cref="Address.PostBox" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Post Box")]
		public virtual string PostBox { get; set; }
		#endregion
		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		/// <inheritdoc cref="Address.Room" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Room")]
		public virtual string Room { get; set; }
		#endregion
		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		/// <inheritdoc cref="Address.TownLocationName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "Town Location Name")]
		public virtual string TownLocationName { get; set; }
		#endregion
		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		/// <inheritdoc cref="Address.DistrictName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "District Name")]
		public virtual string DistrictName { get; set; }
		#endregion

		#endregion

		public abstract class selected : BqlBool.Field<selected>
		{
		}

		public abstract class dailyFieldReportId : BqlInt.Field<dailyFieldReportId>
		{
		}

		public abstract class dailyFieldReportCd : BqlString.Field<dailyFieldReportCd>
		{
		}

		public abstract class status : BqlString.Field<status>
		{
		}

		public abstract class hold : BqlBool.Field<hold>
		{
		}

		public abstract class approved : BqlBool.Field<approved>
		{
		}

		public abstract class rejected : BqlBool.Field<rejected>
		{
		}

		public abstract class date : BqlDateTime.Field<date>
		{
		}

		public abstract class projectId : BqlInt.Field<projectId>
		{
		}

		public abstract class projectManagerId : BqlInt.Field<projectManagerId>
		{
		}

		public abstract class workgroupID : BqlInt.Field<workgroupID>
		{
		}

		public abstract class ownerID : BqlInt.Field<ownerID>
		{
		}

		public abstract class siteAddress : BqlString.Field<siteAddress>
		{
		}

		public abstract class city : BqlString.Field<city>
		{
		}

		public abstract class countryId : BqlString.Field<countryId>
		{
		}

		public abstract class state : BqlString.Field<state>
		{
		}

		public abstract class postalCode : BqlString.Field<postalCode>
		{
		}

		public abstract class latitude : BqlDecimal.Field<latitude>
		{
		}

		public abstract class longitude : BqlDecimal.Field<longitude>
		{
		}

		public abstract class temperatureLevel : BqlDecimal.Field<temperatureLevel>
		{
		}

		public abstract class humidity : BqlDecimal.Field<humidity>
		{
		}

		public abstract class icon : BqlString.Field<icon>
		{
		}

		public abstract class timeObserved : BqlDateTime.Field<timeObserved>
		{
		}

		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }

		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	}
}

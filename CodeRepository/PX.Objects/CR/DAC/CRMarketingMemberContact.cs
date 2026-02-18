using System;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CR
{
	/// <exclude/>
	[Serializable]
	[PXHidden]
	[PXProjection(typeof(Select2<Contact,
		InnerJoin<Address, On<True, Equal<False>>,
		InnerJoin<Standalone.CRLead, On<True, Equal<False>>>>>
		), Persistent = false)]
	[PXBreakInheritance]
	public class CRMarketingMemberForImport : Contact, IAddressLocation, IAddressISO20022
	{
		#region New Fields
	
		#region MarketingListID
		public abstract class linkMarketingListID : PX.Data.BQL.BqlInt.Field<linkMarketingListID> { }

		[PXDBInt]
		[PXUIField(DisplayName = "Marketing List ID")]
		[PXSelector(typeof(Search<CRMarketingList.marketingListID, Where<CRMarketingList.type, Equal<CRMarketingList.type.@static>>>), DescriptionField = typeof(CRMarketingList.mailListCode))]
		public virtual Int32? LinkMarketingListID { get; set; }
		#endregion

		#region CampaignID
		public abstract class linkCampaignID : PX.Data.BQL.BqlString.Field<linkCampaignID> { }

		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = "Campaign ID")]
		[PXSelector(typeof(CRCampaign.campaignID), DescriptionField = typeof(CRCampaign.campaignName))]
		public virtual String LinkCampaignID { get; set; }
		#endregion

		#endregion

		#region Contact Overrides

		#region ContactID
		public new abstract class contactID : PX.Data.BQL.BqlInt.Field<contactID> { }

		[PXDBIdentity(IsKey = true, BqlField = typeof(contactID))]
		[PXUIField(DisplayName = "Member Name", Visibility = PXUIVisibility.Invisible)]
		[ContactSelector(true, typeof(ContactTypesAttribute.person), typeof(ContactTypesAttribute.employee))]
		public override Int32? ContactID { get; set; }
		#endregion

		#region ExistingContactID
		public virtual Int32? ExistingContactID { get; set; }
		#endregion

		#region ContactType
		public new abstract class contactType : PX.Data.BQL.BqlString.Field<contactType> { }

		[PXDBString(2, IsFixed = true)]
		[PXDefault(ContactTypesAttribute.Person)]
		[ContactTypes]
		[PXUIField(DisplayName = "Type")]
		public override String ContactType { get; set; }
		#endregion

		#endregion

		#region Address

		#region AddressType
		public abstract class addressType : PX.Data.BQL.BqlString.Field<addressType> { }

		[PXDBString(2, IsFixed = true, BqlField = typeof(Address.addressType))]
		[PXDefault(CR.Address.AddressTypes.BusinessAddress)]
		[CR.Address.AddressTypes.List()]
		[PXUIField(DisplayName = "AddressType", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String AddressType { get; set; }
		#endregion

		#region AddressLine1
		public abstract class addressLine1 : PX.Data.BQL.BqlString.Field<addressLine1> { }

		[PXDBString(50, IsUnicode = true, BqlField = typeof(Address.addressLine1))]
		[PXUIField(DisplayName = "Address Line 1", Visibility = PXUIVisibility.SelectorVisible)]
		[PXPersonalDataField]
		public virtual String AddressLine1 { get; set; }
		#endregion

		#region AddressLine2
		public abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }

		[PXDBString(50, IsUnicode = true, BqlField = typeof(Address.addressLine2))]
		[PXUIField(DisplayName = "Address Line 2")]
		[PXPersonalDataField]
		public virtual String AddressLine2 { get; set; }
		#endregion

		#region AddressLine3
		public abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }

		[PXDBString(50, IsUnicode = true, BqlField = typeof(Address.addressLine3))]
		[PXUIField(DisplayName = "Address Line 3")]
		[PXPersonalDataField]
		public virtual String AddressLine3 { get; set; }
		#endregion

		#region City
		public abstract class city : PX.Data.BQL.BqlString.Field<city> { }

		[PXDBString(50, IsUnicode = true, BqlField = typeof(Address.city))]
		[PXUIField(DisplayName = "City", Visibility = PXUIVisibility.SelectorVisible)]
		[PXPersonalDataField]
		public virtual String City { get; set; }
		#endregion

		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }

		[PXDefault(typeof(Search<GL.Branch.countryID, Where<GL.Branch.branchID, Equal<Current<AccessInfo.branchID>>>>))]
		[PXDBString(100, BqlField = typeof(Address.countryID))]
		[PXUIField(DisplayName = "Country")]
		[Country]
		public virtual String CountryID { get; set; }
		#endregion

		#region State
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }

		[PXDBString(50, IsUnicode = true, BqlField = typeof(Address.state))]
		[PXUIField(DisplayName = "State")]
		[State(typeof(countryID))]
		public virtual String State { get; set; }
		#endregion

		#region PostalCode
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }

		[PXDBString(20, BqlField = typeof(Address.postalCode))]
		[PXUIField(DisplayName = "Postal Code")]
		[PXZipValidation(typeof(Country.zipCodeRegexp), typeof(Country.zipCodeMask), countryIdField: typeof(countryID))]
		[PXPersonalDataField]
		public virtual String PostalCode { get; set; }
		#endregion

		#region Department
		public abstract class department : PX.Data.BQL.BqlString.Field<department> { }
		/// <inheritdoc cref="Address.Department" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(Address.department))]
		[PXUIField(DisplayName = "Department")]
		[PXPersonalDataField]
		public virtual string Department { get; set; }
		#endregion

		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		/// <inheritdoc cref="Address.SubDepartment" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(Address.subDepartment))]
		[PXUIField(DisplayName = "Subdepartment")]
		[PXPersonalDataField]
		public virtual string SubDepartment { get; set; }
		#endregion

		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		/// <inheritdoc cref="Address.StreetName" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(Address.streetName))]
		[PXUIField(DisplayName = "Street Name")]
		[PXPersonalDataField]
		public virtual string StreetName { get; set; }
		#endregion

		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		/// <inheritdoc cref="Address.BuildingNumber" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(Address.buildingNumber))]
		[PXUIField(DisplayName = "Building Number")]
		[PXPersonalDataField]
		public virtual string BuildingNumber { get; set; }
		#endregion

		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		/// <inheritdoc cref="Address.BuildingName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(Address.buildingName))]
		[PXUIField(DisplayName = "Building Name")]
		[PXPersonalDataField]
		public virtual string BuildingName { get; set; }
		#endregion

		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		/// <inheritdoc cref="Address.Floor" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(Address.floor))]
		[PXUIField(DisplayName = "Floor")]
		[PXPersonalDataField]
		public virtual string Floor { get; set; }
		#endregion

		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		/// <inheritdoc cref="Address.UnitNumber" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(Address.unitNumber))]
		[PXUIField(DisplayName = "Unit Number")]
		[PXPersonalDataField]
		public virtual string UnitNumber { get; set; }
		#endregion

		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		/// <inheritdoc cref="Address.PostBox" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(Address.postBox))]
		[PXUIField(DisplayName = "Post Box")]
		[PXPersonalDataField]
		public virtual string PostBox { get; set; }
		#endregion

		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		/// <inheritdoc cref="Address.Room" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(Address.room))]
		[PXUIField(DisplayName = "Room")]
		[PXPersonalDataField]
		public virtual string Room { get; set; }
		#endregion

		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		/// <inheritdoc cref="Address.TownLocationName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(Address.townLocationName))]
		[PXUIField(DisplayName = "Town Location Name")]
		[PXPersonalDataField]
		public virtual string TownLocationName { get; set; }
		#endregion

		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		/// <inheritdoc cref="Address.DistrictName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(Address.districtName))]
		[PXUIField(DisplayName = "District Name")]
		[PXPersonalDataField]
		public virtual string DistrictName { get; set; }
		#endregion

		#region Latitude
		public abstract class latitude : PX.Data.BQL.BqlDecimal.Field<latitude> { }

		/// <inheritdoc cref="Address.Latitude" />
		[PXDBDecimal(6, BqlField = typeof(Address.latitude))]
		[PXUIField(DisplayName = "Latitude", Visible = false)]
		public virtual decimal? Latitude { get; set; }
		#endregion
		#region Longitude
		public abstract class longitude : PX.Data.BQL.BqlDecimal.Field<longitude> { }

		/// <inheritdoc cref="Address.Longitude" />
		[PXDBDecimal(6, BqlField = typeof(Address.longitude))]
		[PXUIField(DisplayName = "Longitude", Visible = false)]
		public virtual decimal? Longitude { get; set; }
		#endregion

		#endregion

		#region CRLead

		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }

		[PXDBString(255, IsUnicode = true, BqlField = typeof(Standalone.CRLead.description))]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String Description { get; set; }
		#endregion

		#endregion
	}
}

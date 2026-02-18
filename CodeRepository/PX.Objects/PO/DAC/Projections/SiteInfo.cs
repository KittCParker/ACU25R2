using System;

using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;

namespace PX.Objects.PO.DAC.Projections
{
	/// <summary>
	/// A projection that is used in the Purchase Receipt (PO646000) report to display information about the warehouse.
	/// </summary>
	[PXCacheName(Messages.SiteInfo)]
	[PXProjection(typeof(Select2<INSite,
		InnerJoin<CR.Address, On<INSite.FK.Address>,
		InnerJoin<CR.Contact, On<INSite.FK.Contact>>>,
		Where<INSite.siteID.IsNotEqual<SiteAttribute.transitSiteID>>>))]
	public class SiteInfo : PXBqlTable, IBqlTable
	{
		#region SiteID
		/// <inheritdoc cref="INSite.SiteID"/>
		[PXDBInt(BqlField = typeof(INSite.siteID))]
		public virtual Int32? SiteID { get; set; }
		public abstract class siteID : BqlInt.Field<siteID> { }
		#endregion

		#region Descr
		/// <inheritdoc cref="INSite.Descr"/>
		[PXDBString(60, IsUnicode = true, BqlField = typeof(INSite.descr))]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String Descr { get; set; }
		public abstract class descr : BqlString.Field<descr> { }
		#endregion

		#region Address Fields

		#region AddressLine1
		/// <inheritdoc cref="CR.Address.AddressLine1"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Address.addressLine1))]
		[PXUIField(DisplayName = "Address Line 1", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String AddressLine1 { get; set; }
		public abstract class addressLine1 : PX.Data.BQL.BqlString.Field<addressLine1> { }
		#endregion

		#region AddressLine2
		/// <inheritdoc cref="CR.Address.AddressLine2"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Address.addressLine2))]
		[PXUIField(DisplayName = "Address Line 2")]
		public virtual String AddressLine2 { get; set; }
		public abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }
		#endregion

		#region AddressLine3
		/// <inheritdoc cref="CR.Address.AddressLine3"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Address.addressLine3))]
		[PXUIField(DisplayName = "Address Line 3")]
		public virtual String AddressLine3 { get; set; }
		public abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }
		#endregion

		#region City
		/// <inheritdoc cref="CR.Address.City"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Address.city))]
		[PXUIField(DisplayName = "City", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String City { get; set; }
		public abstract class city : PX.Data.BQL.BqlString.Field<city> { }
		#endregion

		#region CountryID
		/// <inheritdoc cref="CR.Address.CountryID"/>
		[PXDBString(100, BqlField = typeof(CR.Address.countryID))]
		[PXUIField(DisplayName = "Country")]
		[CR.Country]
		public virtual String CountryID { get; set; }
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		#endregion

		#region State
		/// <inheritdoc cref="CR.Address.State"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Address.state))]
		[PXUIField(DisplayName = "State")]
		[CR.State(typeof(countryID))]
		public virtual String State { get; set; }
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		#endregion

		#region PostalCode
		/// <inheritdoc cref="CR.Address.PostalCode"/>
		[PXDBString(20, BqlField = typeof(CR.Address.postalCode))]
		[PXUIField(DisplayName = "Postal Code")]
		public virtual String PostalCode { get; set; }
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }
		#endregion

		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		/// <inheritdoc cref="CR.Address.SubDepartment" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(CR.Address.subDepartment))]
		[PXUIField(DisplayName = "Subdepartment")]
		[PXPersonalDataField]
		public virtual string SubDepartment { get; set; }
		#endregion
		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		/// <inheritdoc cref="CR.Address.StreetName" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(CR.Address.streetName))]
		[PXUIField(DisplayName = "Street Name")]
		[PXPersonalDataField]
		public virtual string StreetName { get; set; }
		#endregion
		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		/// <inheritdoc cref="CR.Address.BuildingNumber" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(CR.Address.buildingNumber))]
		[PXUIField(DisplayName = "Building Number")]
		[PXPersonalDataField]
		public virtual string BuildingNumber { get; set; }
		#endregion
		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		/// <inheritdoc cref="CR.Address.BuildingName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(CR.Address.buildingName))]
		[PXUIField(DisplayName = "Building Name")]
		[PXPersonalDataField]
		public virtual string BuildingName { get; set; }
		#endregion
		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		/// <inheritdoc cref="CR.Address.Floor" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(CR.Address.floor))]
		[PXUIField(DisplayName = "Floor")]
		[PXPersonalDataField]
		public virtual string Floor { get; set; }
		#endregion
		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		/// <inheritdoc cref="CR.Address.UnitNumber" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(CR.Address.unitNumber))]
		[PXUIField(DisplayName = "Unit Number")]
		[PXPersonalDataField]
		public virtual string UnitNumber { get; set; }
		#endregion
		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		/// <inheritdoc cref="CR.Address.PostBox" />
		[PXDBString(16, IsUnicode = true, BqlField = typeof(CR.Address.postBox))]
		[PXUIField(DisplayName = "Post Box")]
		[PXPersonalDataField]
		public virtual string PostBox { get; set; }
		#endregion
		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		/// <inheritdoc cref="CR.Address.Room" />
		[PXDBString(70, IsUnicode = true, BqlField = typeof(CR.Address.room))]
		[PXUIField(DisplayName = "Room")]
		[PXPersonalDataField]
		public virtual string Room { get; set; }
		#endregion
		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		/// <inheritdoc cref="CR.Address.TownLocationName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(CR.Address.townLocationName))]
		[PXUIField(DisplayName = "Town Location Name")]
		[PXPersonalDataField]
		public virtual string TownLocationName { get; set; }
		#endregion
		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		/// <inheritdoc cref="CR.Address.DistrictName" />
		[PXDBString(35, IsUnicode = true, BqlField = typeof(CR.Address.districtName))]
		[PXUIField(DisplayName = "District Name")]
		[PXPersonalDataField]
		public virtual string DistrictName { get; set; }
		#endregion

		#endregion

		#region Contact Fields

		#region Phone1
		/// <inheritdoc cref="CR.Contact.Phone1"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Contact.phone1))]
		[PXUIField(DisplayName = "Phone 1", Visibility = PXUIVisibility.SelectorVisible)]
        [PXPhone]
		public virtual String Phone1 { get; set; }
		public abstract class phone1 : PX.Data.BQL.BqlString.Field<phone1> { }
		#endregion

		#region Fax
		/// <inheritdoc cref="CR.Contact.Fax"/>
		[PXDBString(50, IsUnicode = true, BqlField = typeof(CR.Contact.fax))]
		[PXUIField(DisplayName = "Fax")]
		public virtual String Fax { get; set; }
		public abstract class fax : PX.Data.BQL.BqlString.Field<fax> { }
		#endregion

		#region Attention
		/// <inheritdoc cref="CR.Contact.Attention"/>
		[PXDBString(255, IsUnicode = true, BqlField = typeof(CR.Contact.attention))]
		[PXUIField(DisplayName = "Attention")]
		public virtual String Attention { get; set; }
		public abstract class attention : PX.Data.BQL.BqlString.Field<attention> { }
		#endregion
		#endregion
	}
}

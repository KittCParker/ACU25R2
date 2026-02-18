using System;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.AP
{
	/// <summary>
	/// A payment-specific remittance address.
	/// </summary>
	[System.SerializableAttribute()]
	[PXCacheName(Messages.APAddress)]
	public partial class APAddress : PXBqlTable, PX.Data.IBqlTable, IAddress, IAddressLocation, IAddressISO20022
	{
		#region Keys
		public class PK : PrimaryKeyOf<APAddress>.By<addressID>
		{
			public static APAddress Find(PXGraph graph, Int32? addressID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, addressID, options);
		}
		public static class FK
		{
			public class Vendor : AP.Vendor.PK.ForeignKeyOf<APAddress>.By<vendorID> { }
			public class VendorAddress : CR.Address.PK.ForeignKeyOf<APAddress>.By<vendorAddressID> { }
			public class Country : CS.Country.PK.ForeignKeyOf<APAddress>.By<countryID> { }			
		}
		#endregion

		#region AddressID
		public abstract class addressID : PX.Data.BQL.BqlInt.Field<addressID> { }
		protected Int32? _AddressID;
		[PXDBIdentity(IsKey = true)]
		[PXUIField(DisplayName="Address ID", Visible=false)]
		public virtual Int32? AddressID
		{
			get
			{
				return this._AddressID;
			}
			set
			{
				this._AddressID = value;
			}
		}
		#endregion
		#region VendorID
		public abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }
		protected Int32? _VendorID;
		[PXDBInt()]
		[PXDBDefault(typeof(APRegister.vendorID))]
		public virtual Int32? VendorID
		{
			get
			{
				return this._VendorID;
			}
			set
			{
				this._VendorID = value;
			}
		}
		#endregion
		public virtual Int32? BAccountID
		{
			get
			{
				return this._VendorID;
			}
			set
			{
				this._VendorID = value;
			}
		}
		#region VendorLocationID
		public abstract class vendorAddressID : PX.Data.BQL.BqlInt.Field<vendorAddressID> { }
		protected Int32? _VendorAddressID;
		[PXDBInt()]
		public virtual Int32? VendorAddressID
		{
			get
			{
				return this._VendorAddressID;
			}
			set
			{
				this._VendorAddressID = value;
			}
		}
		public virtual Int32? BAccountAddressID
		{
			get
			{
				return this._VendorAddressID;
			}
			set
			{
				this._VendorAddressID = value;
			}
		}
		#endregion
		#region IsDefaultAddress
		public abstract class isDefaultAddress : PX.Data.BQL.BqlBool.Field<isDefaultAddress> { }
		protected Boolean? _IsDefaultAddress;
		[PXDBBool()]
		[PXUIField(DisplayName = "Vendor Default", Visibility = PXUIVisibility.Visible)]
		[PXDefault(true)]
		[PXExtraKey]
		public virtual Boolean? IsDefaultAddress
		{
			get
			{
				return this._IsDefaultAddress;
			}
			set
			{
				this._IsDefaultAddress = value;
			}
		}
		#endregion
		#region OverrideAddress
		public abstract class overrideAddress : PX.Data.BQL.BqlBool.Field<overrideAddress> { }
		[PXBool()]
		[PXUIField(DisplayName = "Override Address", Visibility = PXUIVisibility.Visible)]
		public virtual Boolean? OverrideAddress
		{
			[PXDependsOnFields(typeof(isDefaultAddress))]
			get
			{
				return (bool?)(this._IsDefaultAddress == null ? this._IsDefaultAddress : this._IsDefaultAddress == false);
			}
			set
			{
				this._IsDefaultAddress = (bool?)(value == null ? value : value == false);
			}
		}
		#endregion
		#region RevisionID
		public abstract class revisionID : PX.Data.BQL.BqlInt.Field<revisionID> { }
		protected Int32? _RevisionID;
		[PXDBInt()]
		[PXDefault(0)]
		public virtual Int32? RevisionID
		{
			get
			{
				return this._RevisionID;
			}
			set
			{
				this._RevisionID = value;
			}
		}
		#endregion
		#region AddressLine1
		public abstract class addressLine1 : PX.Data.BQL.BqlString.Field<addressLine1> { }
		protected String _AddressLine1;
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Address Line 1", Visibility = PXUIVisibility.SelectorVisible)]
		[PXPersonalDataField]
		public virtual String AddressLine1
		{
			get
			{
				return this._AddressLine1;
			}
			set
			{
				this._AddressLine1 = value;
			}
		}
		#endregion
		#region AddressLine2
		public abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }
		protected String _AddressLine2;
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Address Line 2")]
		[PXPersonalDataField]
		public virtual String AddressLine2
		{
			get
			{
				return this._AddressLine2;
			}
			set
			{
				this._AddressLine2 = value;
			}
		}
		#endregion
		#region AddressLine3
		public abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }
		protected String _AddressLine3;
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Address Line 3")]
		[PXPersonalDataField]
		public virtual String AddressLine3
		{
			get
			{
				return this._AddressLine3;
			}
			set
			{
				this._AddressLine3 = value;
			}
		}
		#endregion
		#region City
		public abstract class city : PX.Data.BQL.BqlString.Field<city> { }
		protected String _City;
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "City", Visibility = PXUIVisibility.SelectorVisible)]
		[PXPersonalDataField]
		public virtual String City
		{
			get
			{
				return this._City;
			}
			set
			{
				this._City = value;
			}
		}
		#endregion
		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		protected String _CountryID;
		[PXDefault(typeof(Search<GL.Branch.countryID, Where<GL.Branch.branchID, Equal<Current<AccessInfo.branchID>>>>))]
		[PXDBString(100)]
		[PXUIField(DisplayName = "Country")]
		[Country]
		public virtual String CountryID
		{
			get
			{
				return this._CountryID;
			}
			set
			{
				this._CountryID = value;
			}
		}
		#endregion
		#region State
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		protected String _State;
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "State")]
		[State(typeof(APAddress.countryID))]
		public virtual String State
		{
			get
			{
				return this._State;
			}
			set
			{
				this._State = value;
			}
		}
		#endregion
		#region PostalCode
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }
		protected String _PostalCode;
		[PXDBString(20)]
		[PXUIField(DisplayName = "Postal Code")]
		[PXZipValidation(typeof(Country.zipCodeRegexp), typeof(Country.zipCodeMask), countryIdField: typeof(APAddress.countryID))]
		[PXPersonalDataField]
		public virtual String PostalCode
		{
			get
			{
				return this._PostalCode;
			}
			set
			{
				this._PostalCode = value;
			}
		}
		#endregion
		#region Department
		public abstract class department : PX.Data.BQL.BqlString.Field<department> { }
		/// <inheritdoc cref="Address.Department" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Department")]
		[PXPersonalDataField]
		public virtual string Department { get; set; }
		#endregion
		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		/// <inheritdoc cref="Address.SubDepartment" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Subdepartment")]
		[PXPersonalDataField]
		public virtual string SubDepartment { get; set; }
		#endregion
		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		/// <inheritdoc cref="Address.StreetName" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Street Name")]
		[PXPersonalDataField]
		public virtual string StreetName { get; set; }
		#endregion
		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		/// <inheritdoc cref="Address.BuildingNumber" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Building Number")]
		[PXPersonalDataField]
		public virtual string BuildingNumber { get; set; }
		#endregion
		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		/// <inheritdoc cref="Address.BuildingName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "Building Name")]
		[PXPersonalDataField]
		public virtual string BuildingName { get; set; }
		#endregion
		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		/// <inheritdoc cref="Address.Floor" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Floor")]
		[PXPersonalDataField]
		public virtual string Floor { get; set; }
		#endregion
		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		/// <inheritdoc cref="Address.UnitNumber" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Unit Number")]
		[PXPersonalDataField]
		public virtual string UnitNumber { get; set; }
		#endregion
		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		/// <inheritdoc cref="Address.PostBox" />
		[PXDBString(16, IsUnicode = true)]
		[PXUIField(DisplayName = "Post Box")]
		[PXPersonalDataField]
		public virtual string PostBox { get; set; }
		#endregion
		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		/// <inheritdoc cref="Address.Room" />
		[PXDBString(70, IsUnicode = true)]
		[PXUIField(DisplayName = "Room")]
		[PXPersonalDataField]
		public virtual string Room { get; set; }
		#endregion
		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		/// <inheritdoc cref="Address.TownLocationName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "Town Location Name")]
		[PXPersonalDataField]
		public virtual string TownLocationName { get; set; }
		#endregion
		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		/// <inheritdoc cref="Address.DistrictName" />
		[PXDBString(35, IsUnicode = true)]
		[PXUIField(DisplayName = "District Name")]
		[PXPersonalDataField]
		public virtual string DistrictName { get; set; }
		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXDBGuidNotNull]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region IsValidated
		public abstract class isValidated : PX.Data.BQL.BqlBool.Field<isValidated> { }
		protected Boolean? _IsValidated;

		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBBool()]
		[CS.ValidatedAddress()]
		[PXUIField(DisplayName = "Validated", Enabled = false,FieldClass = CS.Messages.ValidateAddress)]
		public virtual Boolean? IsValidated
		{
			get
			{
				return this._IsValidated;
			}
			set
			{
				this._IsValidated = value;
			}
		}
		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		protected Byte[] _tstamp;
		[PXDBTimestamp()]
		public virtual Byte[] tstamp
		{
			get
			{
				return this._tstamp;
			}
			set
			{
				this._tstamp = value;
			}
		}
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		protected Guid? _CreatedByID;
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID
		{
			get
			{
				return this._CreatedByID;
			}
			set
			{
				this._CreatedByID = value;
			}
		}
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		protected String _CreatedByScreenID;
		[PXDBCreatedByScreenID()]
		public virtual String CreatedByScreenID
		{
			get
			{
				return this._CreatedByScreenID;
			}
			set
			{
				this._CreatedByScreenID = value;
			}
		}
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		protected DateTime? _CreatedDateTime;
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime
		{
			get
			{
				return this._CreatedDateTime;
			}
			set
			{
				this._CreatedDateTime = value;
			}
		}
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		protected Guid? _LastModifiedByID;
		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID
		{
			get
			{
				return this._LastModifiedByID;
			}
			set
			{
				this._LastModifiedByID = value;
			}
		}
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		protected String _LastModifiedByScreenID;
		[PXDBLastModifiedByScreenID()]
		public virtual String LastModifiedByScreenID
		{
			get
			{
				return this._LastModifiedByScreenID;
			}
			set
			{
				this._LastModifiedByScreenID = value;
			}
		}
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		protected DateTime? _LastModifiedDateTime;
		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime
		{
			get
			{
				return this._LastModifiedDateTime;
			}
			set
			{
				this._LastModifiedDateTime = value;
			}
		}
		#endregion
		#region Latitude
		public abstract class latitude : PX.Data.BQL.BqlDecimal.Field<latitude> { }
		[PXDBDecimal(6)]
		[PXUIField(DisplayName = "Latitude", Visible = false)]
		public virtual decimal? Latitude { get; set; }
		#endregion
		#region Longitude
		public abstract class longitude : PX.Data.BQL.BqlDecimal.Field<longitude> { }
		[PXDBDecimal(6)]
		[PXUIField(DisplayName = "Longitude", Visible = false)]
		public virtual decimal? Longitude { get; set; }
		#endregion
	}
}

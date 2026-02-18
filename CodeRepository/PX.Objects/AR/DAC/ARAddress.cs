using System;
using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	/// <summary>
	/// An address that is specified in a customer document, such as
	/// <see cref="ARInvoice.BillAddressID">an invoice's billing address</see>.
	/// An <see cref="ARAddress"/> record is as a copy of default customer location's 
	/// <see cref="Address"/> and can be used to override the document-level address; 
	/// the record is independent of changes to the original <see cref="Address"/> record.
	/// The entities of this type are created and edited on the Invoices and Memos 
	/// (AR301000) form, which corresponds to the <see cref="ARInvoiceEntry"/> graph.
	/// </summary>
	[System.SerializableAttribute()]
	[PXCacheName(Messages.ARAddress)]
	public partial class ARAddress : PXBqlTable, PX.Data.IBqlTable, IAddress, IAddressLocation, IAddressISO20022
	{
		#region Keys
		public class PK : PrimaryKeyOf<ARAddress>.By<addressID>
		{
			public static ARAddress Find(PXGraph graph, Int32? addressID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, addressID, options);
		}
		public static class FK
		{
			public class Customer : AR.Customer.PK.ForeignKeyOf<ARAddress>.By<customerID> { }
			public class CustomerAddress : CR.Address.PK.ForeignKeyOf<ARAddress>.By<customerAddressID> { }
			public class Country : CS.Country.PK.ForeignKeyOf<ARAddress>.By<countryID> { }
		}
		#endregion

		#region AddressID
		public abstract class addressID : PX.Data.BQL.BqlInt.Field<addressID> { }
		protected Int32? _AddressID;
		/// <summary>
		/// The unique integer identifier of the record.
		/// This field is the key field.
		/// </summary>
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
		#region CustomerID
		public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
		protected Int32? _CustomerID;
		/// <summary>
		/// The identifier of the <see cref="Customer"/> record, 
		/// which is specified in the document to which the address belongs.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Customer.BAccountID"/> field.
		/// </value>
		[PXDBInt()]
		[PXDBDefault(typeof(ARRegister.customerID))]
		public virtual Int32? CustomerID
		{
			get
			{
				return this._CustomerID;
			}
			set
			{
				this._CustomerID = value;
			}
		}
		#endregion
		/// <summary>
		/// An alias for <see cref="ARAddress.CustomerID"/>, which exists
		/// for the purpose of implementing the <see cref="IAddress"/> interface.
		/// </summary>
		public virtual Int32? BAccountID
		{
			get
			{
				return this._CustomerID;
			}
			set
			{
				this._CustomerID = value;
			}
		}
		#region CustomerLocationID
		public abstract class customerAddressID : PX.Data.BQL.BqlInt.Field<customerAddressID> { }
		protected Int32? _CustomerAddressID;
		/// <summary>
		/// The identifier of the <see cref="Address"/> record from which 
		/// the address was originally created.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Address.AddressID"/> field.
		/// </value>
		[PXDBInt()]
		public virtual Int32? CustomerAddressID
		{
			get
			{
				return this._CustomerAddressID;
			}
			set
			{
				this._CustomerAddressID = value;
			}
		}
		/// <summary>
		/// An alias for <see cref="ARAddress.CustomerAddressID"/>,
		/// which exists for the purpose of implementing the 
		/// <see cref="IAddress"/> interface.
		/// </summary>
		public virtual Int32? BAccountAddressID
		{
			get
			{
				return this._CustomerAddressID;
			}
			set
			{
				this._CustomerAddressID = value;
			}
		}
		#endregion
		#region IsDefaultBillAddress
		public abstract class isDefaultBillAddress : PX.Data.BQL.BqlBool.Field<isDefaultBillAddress> { }
		protected Boolean? _IsDefaultBillAddress;
		/// <summary>
		/// If set to <c>true</c>, indicates that the address record 
		/// is identical to the original <see cref="Address"/>
		/// record, which is referenced by <see cref="CustomerAddressID"/>.
		/// </summary>
		[PXDBBool()]
		[PXUIField(DisplayName = "Customer Default", Visibility = PXUIVisibility.Visible)]
		[PXDefault(true)]
		[PXExtraKey]
		public virtual Boolean? IsDefaultBillAddress
		{
			get
			{
				return this._IsDefaultBillAddress;
			}
			set
			{
				this._IsDefaultBillAddress = value;
			}
		}
		/// <summary>
		/// An alias for <see cref="IsDefaultBillAddress"/>,
		/// which exists for the purpose of implementing the
		/// <see cref="IAddress"/> interface.
		/// </summary>
		public virtual Boolean? IsDefaultAddress
		{
			get
			{
				return this._IsDefaultBillAddress;
			}
			set
			{
				this._IsDefaultBillAddress = value;
			}
		}
		#endregion
		#region OverrideAddress
		public abstract class overrideAddress : PX.Data.BQL.BqlBool.Field<overrideAddress> { }
		/// <summary>
		/// If set to <c>true</c>, indicates that the address
		/// overrides the default <see cref="Address"/> record, which is
		/// referenced by <see cref="CustomerAddressID"/>. This field 
		/// is the inverse of <see cref="IsDefaultBillAddress"/>.
		/// </summary>
		[PXBool()]
		[PXUIField(DisplayName = "Override Address", Visibility = PXUIVisibility.Visible)]
		public virtual Boolean? OverrideAddress
		{
			[PXDependsOnFields(typeof(isDefaultBillAddress))]
			get
			{
				return (bool?)(this._IsDefaultBillAddress == null ? this._IsDefaultBillAddress : this._IsDefaultBillAddress == false);
			}
			set
			{
				this._IsDefaultBillAddress = (bool?)(value == null ? value : value == false);
			}
		}
		#endregion
		#region IsEncrypted
		/// <summary>
		/// Indicates if  Personally identifiable Information fields
		/// (example AddressLine1 , AddressLine2 etc.) are encrypted or not
		/// </summary>
		public abstract class isEncrypted : PX.Data.BQL.BqlBool.Field<isEncrypted> { }
		[PXDBBool]
		public virtual bool? IsEncrypted { get; set; }

		#endregion
		#region RevisionID
		public abstract class revisionID : PX.Data.BQL.BqlInt.Field<revisionID> { }
		protected Int32? _RevisionID;
		/// <summary>
		/// The revision ID of the original <see cref="Address"/> record
		/// from which the record originates.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Address.RevisionID"/> field.
		/// </value>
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
		/// <inheritdoc cref="Address.AddressLine1" />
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
		/// <inheritdoc cref="Address.AddressLine2" />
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
		/// <inheritdoc cref="Address.AddressLine3" />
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
		/// <inheritdoc cref="Address.City" />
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
		/// <inheritdoc cref="Address.CountryID" />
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
		/// <inheritdoc cref="Address.State" />
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "State")]
		[State(typeof(ARAddress.countryID))]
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
		/// <inheritdoc cref="Address.PostalCode" />
		[PXDBString(20)]
		[PXUIField(DisplayName = "Postal Code")]
		[PXZipValidation(typeof(Country.zipCodeRegexp), typeof(Country.zipCodeMask), countryIdField: typeof(ARAddress.countryID))]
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
		/// <summary>
		/// If set to <c>true</c>, indicates that the address has been
		/// successfully validated by Acumatica.
		/// </summary>
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBBool()]
		[CS.ValidatedAddress()]
		[PXUIField(DisplayName = "Validated", FieldClass = CS.Messages.ValidateAddress)]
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

	[Serializable]
	[PXCacheName(Messages.ARAddress)]
	[PXBreakInheritance]
	public partial class ARShippingAddress : ARAddress
	{
		public new abstract class addressID : PX.Data.BQL.BqlInt.Field<addressID> { }
		public new abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
		public new abstract class customerAddressID : PX.Data.BQL.BqlInt.Field<customerAddressID> { }
		public new abstract class isDefaultBillAddress : PX.Data.BQL.BqlBool.Field<isDefaultBillAddress> { }
		public new abstract class overrideAddress : PX.Data.BQL.BqlBool.Field<overrideAddress> { }
		public new abstract class revisionID : PX.Data.BQL.BqlInt.Field<revisionID> { }
		public new abstract class addressLine1 : PX.Data.BQL.BqlString.Field<addressLine1> { }
		public new abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }
		public new abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }
		public new abstract class city : PX.Data.BQL.BqlString.Field<city> { }
		public new abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		#region State
		public new abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		/// <summary>
		/// The name of the state.
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "State")]
		[State(typeof(ARShippingAddress.countryID))]
		public override String State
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
		public new abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }
		/// <summary>
		/// The postal code.
		/// </summary>
		[PXDBString(20)]
		[PXUIField(DisplayName = "Postal Code")]
		[PXZipValidation(typeof(Country.zipCodeRegexp), typeof(Country.zipCodeMask), countryIdField: typeof(ARShippingAddress.countryID))]
		[PXPersonalDataField]
		public override String PostalCode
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
		public new abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
		public new abstract class isValidated : PX.Data.BQL.BqlBool.Field<isValidated> { }
		public new abstract class latitude : PX.Data.BQL.BqlDecimal.Field<latitude> { }
		public new abstract class longitude : PX.Data.BQL.BqlDecimal.Field<longitude> { }
	}
}

using System;
using PX.Data;
using PX.Objects.CR;

namespace PX.Objects.Extensions.ContactAddress
{
	public partial class DocumentAddress : PXMappedCacheExtension
	{
        #region IsDefaultAddress
        public abstract class isDefaultAddress : PX.Data.BQL.BqlBool.Field<isDefaultAddress> { }
        public virtual Boolean? IsDefaultAddress { get; set; }
        #endregion
        #region OverrideAddress
        public abstract class overrideAddress : PX.Data.BQL.BqlBool.Field<overrideAddress> { }
		public virtual Boolean? OverrideAddress { get; set; }
		#endregion

		#region IsValidated
		public abstract class isValidated : IBqlField { }
		public virtual Boolean? IsValidated { get; set; }
		#endregion

		#region AddressLine1
		public abstract class addressLine1 : PX.Data.BQL.BqlString.Field<addressLine1> { }
		/// <inheritdoc cref="Address.AddressLine1" />
		public virtual String AddressLine1 { get; set; }
		#endregion

		#region AddressLine2
		public abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }
		/// <inheritdoc cref="Address.AddressLine2" />
		public virtual String AddressLine2 { get; set; }
		#endregion

		#region AddressLine3
		public abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }
		/// <inheritdoc cref="Address.AddressLine3" />
		public virtual String AddressLine3 { get; set; }
		#endregion

		#region City
		public abstract class city : PX.Data.BQL.BqlString.Field<city> { }
		/// <inheritdoc cref="Address.City" />
		public virtual String City { get; set; }
		#endregion

		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		/// <inheritdoc cref="Address.CountryID" />
		public virtual String CountryID { get; set; }
		#endregion

		#region State
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		/// <inheritdoc cref="Address.State" />
		public virtual String State { get; set; }
		#endregion

		#region PostalCode
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }
		/// <inheritdoc cref="Address.PostalCode" />
		public virtual String PostalCode { get; set; }
		#endregion

		#region Department
		public abstract class department : PX.Data.BQL.BqlString.Field<department> { }
		/// <inheritdoc cref="Address.Department" />
		public virtual string Department { get; set; }
		#endregion

		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		/// <inheritdoc cref="Address.SubDepartment" />
		public virtual string SubDepartment { get; set; }
		#endregion

		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		/// <inheritdoc cref="Address.StreetName" />
		public virtual string StreetName { get; set; }
		#endregion

		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		/// <inheritdoc cref="Address.BuildingNumber" />
		public virtual string BuildingNumber { get; set; }
		#endregion

		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		/// <inheritdoc cref="Address.BuildingName" />
		public virtual string BuildingName { get; set; }
		#endregion

		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		/// <inheritdoc cref="Address.Floor" />
		public virtual string Floor { get; set; }
		#endregion

		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		/// <inheritdoc cref="Address.UnitNumber" />
		public virtual string UnitNumber { get; set; }
		#endregion

		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		/// <inheritdoc cref="Address.PostBox" />
		public virtual string PostBox { get; set; }
		#endregion

		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		/// <inheritdoc cref="Address.Room" />
		public virtual string Room { get; set; }
		#endregion

		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		/// <inheritdoc cref="Address.TownLocationName" />
		public virtual string TownLocationName { get; set; }
		#endregion

		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		/// <inheritdoc cref="Address.DistrictName" />
		public virtual string DistrictName { get; set; }
		#endregion
	}
}

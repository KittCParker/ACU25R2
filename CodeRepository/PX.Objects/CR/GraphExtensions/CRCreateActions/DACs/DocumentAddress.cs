using System;
using PX.Data;

namespace PX.Objects.CR.Extensions.CRCreateActions
{
	/// <exclude/>
	[PXHidden]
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
		public virtual String AddressLine1 { get; set; }
		#endregion

		#region AddressLine2
		public abstract class addressLine2 : PX.Data.BQL.BqlString.Field<addressLine2> { }
		public virtual String AddressLine2 { get; set; }
		#endregion

		#region AddressLine3
		public abstract class addressLine3 : PX.Data.BQL.BqlString.Field<addressLine3> { }
		public virtual String AddressLine3 { get; set; }
		#endregion

		#region City
		public abstract class city : PX.Data.BQL.BqlString.Field<city> { }
		public virtual String City { get; set; }
		#endregion

		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		public virtual String CountryID { get; set; }
		#endregion

		#region State
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		public virtual String State { get; set; }
		#endregion

		#region PostalCode
		public abstract class postalCode : PX.Data.BQL.BqlString.Field<postalCode> { }
		public virtual String PostalCode { get; set; }
		#endregion

		#region Department
		public abstract class department : PX.Data.BQL.BqlString.Field<department> { }
		public virtual string Department { get; set; }
		#endregion

		#region SubDepartment
		public abstract class subDepartment : PX.Data.BQL.BqlString.Field<subDepartment> { }
		public virtual string SubDepartment { get; set; }
		#endregion

		#region StreetName
		public abstract class streetName : PX.Data.BQL.BqlString.Field<streetName> { }
		public virtual string StreetName { get; set; }
		#endregion

		#region BuildingNumber
		public abstract class buildingNumber : PX.Data.BQL.BqlString.Field<buildingNumber> { }
		public virtual string BuildingNumber { get; set; }
		#endregion

		#region BuildingName
		public abstract class buildingName : PX.Data.BQL.BqlString.Field<buildingName> { }
		public virtual string BuildingName { get; set; }
		#endregion

		#region Floor
		public abstract class floor : PX.Data.BQL.BqlString.Field<floor> { }
		public virtual string Floor { get; set; }
		#endregion

		#region UnitNumber
		public abstract class unitNumber : PX.Data.BQL.BqlString.Field<unitNumber> { }
		public virtual string UnitNumber { get; set; }
		#endregion

		#region PostBox
		public abstract class postBox : PX.Data.BQL.BqlString.Field<postBox> { }
		public virtual string PostBox { get; set; }
		#endregion

		#region Room
		public abstract class room : PX.Data.BQL.BqlString.Field<room> { }
		public virtual string Room { get; set; }
		#endregion

		#region TownLocationName
		public abstract class townLocationName : PX.Data.BQL.BqlString.Field<townLocationName> { }
		public virtual string TownLocationName { get; set; }
		#endregion

		#region DistrictName
		public abstract class districtName : PX.Data.BQL.BqlString.Field<districtName> { }
		public virtual string DistrictName { get; set; }
		#endregion

		#region Latitude
		public abstract class latitude : PX.Data.BQL.BqlDecimal.Field<latitude> { }
		public virtual decimal? Latitude { get; set; }
		#endregion

		#region Longitude
		public abstract class longitude : PX.Data.BQL.BqlDecimal.Field<longitude> { }
		public virtual decimal? Longitude { get; set; }
		#endregion
	}
}

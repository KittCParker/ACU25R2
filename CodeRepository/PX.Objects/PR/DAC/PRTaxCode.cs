using PX.Data;
using System;

namespace PX.Objects.PR.Standalone
{
	[PXCacheName("Payroll Tax Code")]
	[Serializable]
	public partial class PRTaxCode : PXBqlTable, IBqlTable
	{
		#region TaxID
		public abstract class taxID : PX.Data.BQL.BqlInt.Field<taxID> { }
		[PXDBIdentity]
		public int? TaxID { get; set; }
		#endregion
		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		[PXDBString(2, IsFixed = true)]
		public virtual string CountryID { get; set; }
		#endregion
		#region IsDeleted
		/// <summary>
		/// Indicates (if set to <see langword="true" />) that the tax code was soft deleted.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? IsDeleted { get; set; }
		public abstract class isDeleted : PX.Data.BQL.BqlBool.Field<isDeleted> { }
		#endregion
	}
}

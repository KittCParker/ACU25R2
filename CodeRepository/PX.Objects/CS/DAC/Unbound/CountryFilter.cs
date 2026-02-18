using PX.Data;
using PX.Objects.CR;
using System;

namespace PX.Objects.CS
{
	/// <summary>
	/// A DAC that is used as a filter in the dialog box for adding a country or state.
	/// </summary>
	[PXCacheName("Country Filter")]
	public class CountryFilter : PXBqlTable, IBqlTable
	{
		#region CountryID
		public abstract class countryID : Data.BQL.BqlString.Field<countryID> { }

		/// <inheritdoc cref=Country.countryID"/>  
		[PXString]
		[PXUIField(DisplayName = "Country ID")]
		[Country(DescriptionField = typeof(Country.description))]
		public string CountryID { get; set; }
		#endregion

		#region CountryName
		public abstract class countryName : Data.BQL.BqlString.Field<countryName> { }

		/// <inheritdoc cref="Country.description"/>  
		[PXString]
		[PXUIField(DisplayName = "Country Name", Enabled = false)]
		[PXFormula(typeof(Selector<countryID, Country.description>))]
		public string CountryName { get; set; }
		#endregion

	}
}

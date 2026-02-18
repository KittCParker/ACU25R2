using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.SM;

namespace PX.Objects.SM
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public sealed class SMScaleWeightConversion: PXCacheExtension<SMScale>
	{
		#region CompanyUOM
		[INUnboundUnit(DisplayName = "UOM", Enabled = false)]
		[PXFormula(typeof(CommonSetup.weightUOM.FromSetup))]
		public string CompanyUOM { get; set; }
		public abstract class companyUOM : BqlString.Field<companyUOM> { }
		#endregion

		#region CompanyLastWeight
		[INUnitConvert(
			typeof(SMScale.lastWeight),
			typeof(SMScale.uOM),
			typeof(companyUOM),
			DisplayName = "Last Weight",
			Enabled = false)]
		public decimal? CompanyLastWeight { get; set; }
		public abstract class companyLastWeight : BqlDecimal.Field<companyLastWeight> { }
		#endregion
	}
}

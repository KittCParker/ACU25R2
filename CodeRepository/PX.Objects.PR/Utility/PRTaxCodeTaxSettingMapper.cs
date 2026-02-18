using PX.Payroll.Data;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// This utility class is needed because the PRTaxCode DAC needs to be an inheritor of the PXBqlTable class like all other DACs.
	/// Earlier the PRTaxCode class was an inheritor of the PRTaxTypeSettingMapper class.
	/// However, starting from the 2024r1 version this inheritance (PRTaxCode : PRTaxTypeSettingMapper) prevents
	/// adding user fields to the PRTaxCode DAC and table in customization projects.
	/// </summary>
	[Serializable]
	public class PRTaxCodeTaxSettingMapper : PRTaxTypeSettingMapper
	{
		public PRTaxCodeTaxSettingMapper(PRTaxCode taxCode)
		{
			TaxState = taxCode.TaxState;
			TypeName = taxCode.TypeName;
		}

		public override string TaxState { get; set; }
		public override string TypeName { get; set; }
	}
}

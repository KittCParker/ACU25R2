using PX.Payroll.Data;
using PX.Payroll.GovernmentSlips;
using System;
using System.Collections.Generic;

namespace PX.Objects.PR
{
	public interface IPayrollSettingsCache
	{
		int[] GetUSWageTypeValues();
		string[] GetUSWageTypeLabels();

		IEnumerable<PRTaxType> GetTaxTypeRecords();

		List<PRTypeMeta> GetPRTypeList(Type prTypeClass, bool useReportingType);

		//ToDo AC-329809: Uncomment in 2025r2Beta.
		//PensionPlanTierDetails GetCanadianPensionPlanTierDetails(int year);
		//PensionPlanTierDetails GetQuebecPensionPlanTierDetails(int year);
	}
}

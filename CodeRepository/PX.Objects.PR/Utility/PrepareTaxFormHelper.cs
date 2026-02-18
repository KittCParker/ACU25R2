using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Payroll.GovernmentSlips;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;

namespace PX.Objects.PR
{
	public static class PrepareTaxFormHelper
	{
		private static readonly ConcurrentDictionary<int?, string> ProvinceCache = new ConcurrentDictionary<int?, string>();

		public static bool HasPaycheckWithPITFromProvince(PXGraph graph, PREmployee employee, string provinceFilter, PRPayment[] payments)
		{
			foreach (PRPayment payment in payments)
			{
				var paymentEarnings = SelectFrom<PRPaymentEarning>
					.Where<PRPaymentEarning.refNbr.IsEqual<P.AsString>
						.And<PRPaymentEarning.docType.IsEqual<P.AsString>>>
						.OrderBy<PRPaymentEarning.hours.Desc>
					.View.Select(graph, payment.RefNbr, payment.DocType).FirstTableItems.ToArray();

				if (IsPaycheckPITProvinceMatchingProvinceOfEmploymentFilter(graph, employee, provinceFilter, paymentEarnings))
				{
					return true;
				}
			}

			return false;
		}

		public static bool IsPaycheckPITProvinceMatchingProvinceOfEmploymentFilter(PXGraph graph, PREmployee employee, string provinceFilter, PRPaymentEarning[] paymentEarnings)
		{
			var provinceOfEmployment = GetPaycheckPITProvince(graph, employee, paymentEarnings);

			return provinceOfEmployment == provinceFilter;
		}

		public static string GetPaycheckPITProvince(PXGraph graph, PREmployee employee, PRPaymentEarning[] paymentEarnings)
		{
			if (paymentEarnings.Length == 0)
			{
				int? defaultWorkLocation = GetDefaultWorkLocation(graph, employee);

				if (defaultWorkLocation != null)
				{
					var locationProvince = GetCachedProvinceByLocationID(graph, defaultWorkLocation);
					return locationProvince;
				}

				return null;
			}

			var maxHours = paymentEarnings.OrderByDescending(paymentEarning => paymentEarning.Hours).First().Hours;
			var topPaymentEarnings = paymentEarnings.Where(paymentEarning => paymentEarning.Hours == maxHours).ToArray();

			// Rule 1: Find the province with the highest earning hours
			PRPaymentEarning mainPaymentEarning = topPaymentEarnings.Length == 1 ? topPaymentEarnings.First() : null;

			if (mainPaymentEarning == null)
			{
				// Rule 2: Select Quebec if there are no clear highest hours or tie
				mainPaymentEarning = topPaymentEarnings.FirstOrDefault(paymentEarning => GetCachedProvinceByLocationID(graph, paymentEarning.LocationID) == ProvinceOfEmployment.Quebec);

				if (mainPaymentEarning == null)
				{
					// Rule 3: Select by employee address province
					var employeeAddressProvince = GetProvinceFromAddress(graph, employee.DefAddressID);

					if (employeeAddressProvince != null)
					{
						mainPaymentEarning = topPaymentEarnings.FirstOrDefault(paymentEarning => GetCachedProvinceByLocationID(graph, paymentEarning.LocationID) == employeeAddressProvince);
					}

					if (mainPaymentEarning == null)
					{
						// Rule 4: Select by default work location province
						int? defaultWorkLocation = GetDefaultWorkLocation(graph, employee);

						if (defaultWorkLocation != null)
						{
							mainPaymentEarning = topPaymentEarnings.FirstOrDefault(paymentEarning => paymentEarning.LocationID == defaultWorkLocation);
						}

						if (mainPaymentEarning == null)
						{
							// Rule 5: Select by alphabetical order
							mainPaymentEarning = topPaymentEarnings.OrderBy(paymentEarning => GetCachedProvinceByLocationID(graph, paymentEarning.LocationID)).FirstOrDefault();
						}
					}
				}
			}

			if (mainPaymentEarning != null)
			{
				return GetCachedProvinceByLocationID(graph, mainPaymentEarning.LocationID);
			}

			return null;
		}

		public static bool IsQuebecPaycheckPITProvince(PXGraph graph, PREmployee employee, string docType, string refNbr)
		{
			var paymentEarnings = SelectFrom<PRPaymentEarning>
						.Where<PRPaymentEarning.docType.IsEqual<P.AsString>
							.And<PRPaymentEarning.refNbr.IsEqual<P.AsString>>>
						.OrderBy<PRPaymentEarning.hours.Desc>
						.View.Select(graph, docType, refNbr).FirstTableItems.ToArray();

			var provinceOfEmployment = GetPaycheckPITProvince(graph, employee, paymentEarnings);

			return provinceOfEmployment == ProvinceOfEmployment.Quebec;
		}

		private static string GetCachedProvinceByLocationID(PXGraph graph, int? locationID)
		{
			if (ProvinceCache.TryGetValue(locationID, out var province))
			{
				return province;
			}

			province = GetProvinceByLocationID(graph, locationID);
			ProvinceCache.TryAdd(locationID, province);

			return province;
		}

		public static string GetProvinceFromAddress(PXGraph graph, int? addressID)
		{
			Address employeeAddress = CR.Address.PK.Find(graph, addressID);

			return employeeAddress?.State;
		}

		public static int? GetDefaultWorkLocation(PXGraph graph, PREmployee employee)
		{
			if (employee.LocationUseDflt == true)
			{
				PREmployeeClassWorkLocation employeeClassWorkLocation = SelectFrom<PREmployeeClassWorkLocation>
					.InnerJoin<PREmployee>.On<PREmployeeClassWorkLocation.employeeClassID.IsEqual<PREmployee.employeeClassID>>
					.Where<PREmployee.bAccountID.IsEqual<P.AsInt>
						.And<PREmployee.locationUseDflt.IsEqual<True>>
						.And<PREmployeeClassWorkLocation.isDefault.IsEqual<True>>>
					.View.SelectSingleBound(graph, null, employee.BAccountID);

				return employeeClassWorkLocation?.LocationID;
			}
			else
			{
				PREmployeeWorkLocation employeeWorkLocation = SelectFrom<PREmployeeWorkLocation>
					.Where<PREmployeeWorkLocation.employeeID.IsEqual<P.AsInt>
						.And<PREmployeeWorkLocation.isDefault.IsEqual<True>>>
					.View.SelectSingleBound(graph, null, employee.BAccountID);

				return employeeWorkLocation?.LocationID;
			}
		}

		public static string GetProvinceByLocationID(PXGraph graph, int? locationID)
		{
			PRLocation location = SelectFrom<PRLocation>
				.Where<PRLocation.locationID.IsEqual<P.AsInt>>
				.View.SelectSingleBound(graph, null, locationID);

			return GetProvinceFromAddress(graph, location?.AddressID);
		}

		// Unified result containing all pension calculation data
		public class PensionTotalsResult
		{
			public decimal CppTotalEarnings { get; set; }
			public decimal CppProvinceEarnings { get; set; }
			public decimal QppTotalEarnings { get; set; }
			public decimal QppProvinceEarnings { get; set; }
			public decimal CppTotalContribution { get; set; }
			public decimal QppTotalContribution { get; set; }

			// Individual tier values for debugging and detailed reporting
			public decimal CppTier1 { get; set; }
			public decimal CppTier2 { get; set; }
			public decimal QppTier1 { get; set; }
			public decimal QppTier2 { get; set; }
		}


		public class PensionPlanTaxDetails
		{
			public bool IsPaycheckFromProvinceOfEmployment { get; set; }
			public string TaxUniqueCode { get; set; }
			public decimal? TaxAmount { get; set; }
			public decimal? WageBaseAmount { get; set; }
			public decimal? WageBaseGrossAmt { get; set; }
			public DateTime? PaymentDate { get; set; }
			public string Province { get; set; }
		}

		// Unified function that calculates all pension data in one pass
		public static PensionTotalsResult CalculateAllPensionData(
			List<PensionPlanTaxDetails> pensionTaxes,
			PensionPlanTierDetails canadaPensionPlan,
			PensionPlanTierDetails quebecPensionPlan,
			string formType,
			string provinceOfEmployment)
		{
			PensionTiers cppTiers = new PensionTiers(canadaPensionPlan); // this holds cpp tax tier calculations based on all paychecks
			PensionTiers qppTiers = new PensionTiers(quebecPensionPlan); // this holds qpp tax tier calculations based on all paychecks

			var sortedPensionTaxes = pensionTaxes
				.OrderBy(pt => pt.PaymentDate)
				.ThenBy(pt => pt.Province)
				.ToList();

			foreach (var pensionTax in sortedPensionTaxes)
			{
				decimal taxAmount = pensionTax.TaxAmount.GetValueOrDefault();
				decimal wageBaseGrossAmount = pensionTax.WageBaseGrossAmt.GetValueOrDefault();
				decimal wageBaseAmount = pensionTax.WageBaseAmount.GetValueOrDefault();

				decimal wageAmount = wageBaseAmount;

				if (pensionTax.TaxUniqueCode == PRTaxFormGenerator.CanCPPTaxUniqueCode)
				{
					cppTiers.UpdateTax(cppTiers.Wages + qppTiers.Wages, taxAmount, wageAmount, pensionTax.IsPaycheckFromProvinceOfEmployment);
				}
				else if (pensionTax.TaxUniqueCode == PRTaxFormGenerator.CanQPPTaxUniqueCode)
				{
					qppTiers.UpdateTax(cppTiers.Wages + qppTiers.Wages, taxAmount, wageAmount, pensionTax.IsPaycheckFromProvinceOfEmployment);
				}
			}

			decimal cppTier1 = 0m;
			decimal cppTier2 = 0m;
			decimal qppTier1 = 0m;
			decimal qppTier2 = 0m;

			decimal totalCPPContributions = cppTiers.Tier1Tax + cppTiers.Tier2Tax;
			decimal totalQPPContributions = qppTiers.Tier1Tax + qppTiers.Tier2Tax;

			if (formType == GovernmentSlipTypes.T4)
			{
				cppTier1 = cppTiers.ProvinceTier1Tax;
				cppTier2 = cppTiers.ProvinceTier2Tax;
				qppTier1 = qppTiers.ProvinceTier1Tax;
				qppTier2 = qppTiers.ProvinceTier2Tax;

				// we want current province contribution only
				totalCPPContributions = cppTiers.ProvinceTier1Tax + cppTiers.ProvinceTier2Tax;
			}
			else
			{
				cppTier1 = cppTiers.Tier1Tax;
				cppTier2 = cppTiers.Tier2Tax;
				qppTier1 = qppTiers.Tier1Tax;
				qppTier2 = qppTiers.Tier2Tax;
			}

			return new PensionTotalsResult
			{
				CppTotalEarnings = cppTiers.Wages,
				CppProvinceEarnings = cppTiers.ProvinceWages,
				QppTotalEarnings = qppTiers.Wages,
				QppProvinceEarnings = qppTiers.ProvinceWages,
				CppTotalContribution = totalCPPContributions,
				QppTotalContribution = totalQPPContributions,
				CppTier1 = cppTier1,
				CppTier2 = cppTier2,
				QppTier1 = qppTier1,
				QppTier2 = qppTier2
			};
		}

		public static void AddPensionPlanDetailsForPaymentTaxes(TaxFormRequestParameters parameters, string paycheckProvince,
			PRPayment payment, PXResult<PRPaymentTax>[] paymentTaxes,
			List<PensionPlanTaxDetails> pensionPlanDetails)
		{
			foreach (PXResult<PRPaymentTax, PRTaxCode> record in paymentTaxes)
			{
				PRTaxCode taxCode = record;
				PRPaymentTax paymentTax = record;

				if (taxCode.TaxUniqueCode == PRTaxFormGenerator.CanCPPTaxUniqueCode || taxCode.TaxUniqueCode == PRTaxFormGenerator.CanQPPTaxUniqueCode)
				{
					pensionPlanDetails.Add(new PensionPlanTaxDetails
					{
						IsPaycheckFromProvinceOfEmployment = paycheckProvince == (parameters.FormName == GovernmentSlipTypes.RL1 ? ProvinceOfEmployment.Quebec : parameters.ProvinceOfEmployment),
						TaxUniqueCode = taxCode.TaxUniqueCode,
						TaxAmount = paymentTax.TaxAmount,
						WageBaseAmount = paymentTax.WageBaseAmount,
						WageBaseGrossAmt = paymentTax.WageBaseGrossAmt,
						PaymentDate = payment.TransactionDate,
						Province = paycheckProvince
					});
				}
			}
		}
	}
}

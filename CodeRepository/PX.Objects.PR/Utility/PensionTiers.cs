using PX.Payroll.GovernmentSlips;
using System;

namespace PX.Objects.PR
{
	public class PensionTiers
	{
		private PensionPlanTierDetails _PensionPlan;

		public decimal Tier1Tax { get; private set; }
		public decimal Tier2Tax { get; private set; }
		public decimal ProvinceTier1Tax { get; private set; }
		public decimal ProvinceTier2Tax { get; private set; }
		public decimal Wages { get; private set; }
		public decimal ProvinceWages { get; private set; }

		public PensionTiers(PensionPlanTierDetails pensionPlan)
		{
			_PensionPlan = pensionPlan;
			Wages = 0;
		}

		public void UpdateTax(decimal totalPensionableWages, decimal taxAmount, decimal wageBaseGrossAmount)
		{
			UpdateTax(totalPensionableWages, taxAmount, wageBaseGrossAmount, false);
		}

		public void UpdateTax(decimal totalPensionableWages, decimal taxAmount, decimal wageAmount, bool fromTrackedProvince)
		{
			if (_PensionPlan != null)
			{
				if (totalPensionableWages + wageAmount <= _PensionPlan.FirstEarningsCeiling)
				{
					// All wages are in tier 1
					Tier1Tax += taxAmount;
					ProvinceTier1Tax += fromTrackedProvince ? taxAmount : 0m;
					ProvinceWages += fromTrackedProvince ? wageAmount : 0m;
				}
				else if (totalPensionableWages < _PensionPlan.FirstEarningsCeiling)
				{
					// Wages span across tier 1 and tier 2
					decimal tier2WagePortion = totalPensionableWages + wageAmount - _PensionPlan.FirstEarningsCeiling;
					decimal tier2TaxPortion = Math.Round(tier2WagePortion * _PensionPlan.SecondTierPercent / 100m, 2, MidpointRounding.AwayFromZero);

					if (tier2TaxPortion > taxAmount)
					{
						tier2TaxPortion = taxAmount;
					}

					decimal tier1TaxPortion = taxAmount - tier2TaxPortion;

					Tier1Tax += tier1TaxPortion;
					ProvinceTier1Tax += fromTrackedProvince ? tier1TaxPortion : 0m;
					Tier2Tax += tier2TaxPortion;
					ProvinceTier2Tax += fromTrackedProvince ? tier2TaxPortion : 0m;

					ProvinceWages += fromTrackedProvince ? wageAmount : 0m;
				}
				else
				{
					// All wages are in tier 2
					Tier2Tax += taxAmount;
					ProvinceTier2Tax += fromTrackedProvince ? taxAmount : 0m;
					ProvinceWages += fromTrackedProvince ? wageAmount : 0m;
				}
			}
			else
			{
				Tier1Tax += taxAmount;
				ProvinceTier1Tax += fromTrackedProvince ? taxAmount : 0m;
				ProvinceWages += fromTrackedProvince ? wageAmount : 0m;
			}

			Wages += wageAmount;
		}
	}
}

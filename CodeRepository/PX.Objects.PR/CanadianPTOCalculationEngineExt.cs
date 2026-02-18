using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Payroll.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PR
{
	using PTOAccrualSplits = PRCalculationEngine.PTOAccrualSplits;

	public class CanadianPTOCalculationEngineExt : PXGraphExtension<PRCalculationEngine>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>();
		}

		#region Data views
		public SelectFrom<PRPTODetail>.
			Where<PRPTODetail.FK.Payment.SameAsCurrent>
			.OrderBy<PRPTODetail.bankID.Asc>.View PTODetails;
		#endregion Data views

		#region Base graph overrides
		public delegate void DeleteCalculatedEarningLinesDelegate(ref List<PRPayment> paymentList);
		/// Overrides <seealso cref="PRCalculationEngine.DeleteCalculatedEarningLines(ref List{PRPayment})"/>
		[PXOverride]
		public void DeleteCalculatedEarningLines(ref List<PRPayment> paymentList,
			DeleteCalculatedEarningLinesDelegate base_DeleteCalculatedEarningLines)
		{
			base_DeleteCalculatedEarningLines(ref paymentList);

			List<PRPayment> updatedPayments = new List<PRPayment>();
			foreach (PRPayment payment in paymentList)
			{
				Base.Payments.Current = payment;
				RegularAmountAttribute.EnforceEarningDetailUpdate<PRPayment.regularAmount>(Base.Payments.Cache, Base.Payments.Current, false);
				CanadianPTOPaychecksAndAdjustmentsExt.RevertPaymentSplitPTOEarnings(Base, payment, Base.PaymentEarningDetails.View);
				RegularAmountAttribute.EnforceEarningDetailUpdate<PRPayment.regularAmount>(Base.Payments.Cache, Base.Payments.Current, true);
				updatedPayments.Add(Base.Payments.Current);
			}

			Base.Actions.PressSave();
			paymentList = updatedPayments;
		}

		public delegate void PerformPTOCalculationsDelegate();
		/// Overrides <seealso cref="PRCalculationEngine.PerformPTOCalculations"/>
		[PXOverride]
		public void PerformPTOCalculations(
			PerformPTOCalculationsDelegate base_PerformPTOCalculations) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			int accrualMoneyCalculationPrecision = 6;
			int accrualMoneyDisplayPrecision = 2;

			PXDBDecimalAttribute.SetPrecision(Base.PaymentPTOBanks.Cache, nameof(PRPaymentPTOBank.AccrualMoney), accrualMoneyCalculationPrecision);

			base_PerformPTOCalculations();

			PXDBDecimalAttribute.SetPrecision(Base.PaymentPTOBanks.Cache, nameof(PRPaymentPTOBank.AccrualMoney), accrualMoneyDisplayPrecision);
		}

		public delegate void CalculatePTODelegate(PREarningDetail earningDetail);
		/// Overrides <seealso cref="PRCalculationEngine.CalculatePTO(PREarningDetail)"/>
		[PXOverride]
		public void CalculatePTO(PREarningDetail earningDetail,
			CalculatePTODelegate base_CalculatePTO) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CalculatePTO(earningDetail); // TODO: this is a meaningless override
		}

		public delegate void CreatePTODetailsDelegate();
		/// Overrides <seealso cref="PRCalculationEngine.CreatePTODetails"/>
		[PXOverride]
		public void CreatePTODetails(
			CreatePTODetailsDelegate base_CreatePTODetails)
		{
			PTODetails.Select().ForEach(x => PTODetails.Delete(x));

			PRPayment currentPayment = Base.Payments.Current;
			foreach (string ptoBankID in Base.PaymentPTOBanks.Select().FirstTableItems
				.Where(x => x.CreateFinancialTransaction == true && x.IsActive == true)
				.GroupBy(x => x.BankID)
				.Select(x => x.Key))
			{
				Base.PaymentsToProcess[currentPayment].PTOAccrualMoneySplitByEarning.TryGetValue(ptoBankID, out PTOAccrualSplits accrualSplits);
				CreatePTODetail(Base, currentPayment, PTODetails.Cache, ptoBankID, Base.PaymentEarningDetails.Select().FirstTableItems, accrualSplits);
			}
		}
		#endregion Base graph overrides

		#region Helpers
		public static void CreatePTODetail(
			PXGraph graph,
			PRPayment currentPayment,
			PXCache ptoDetailViewCache,
			string bankID,
			IEnumerable<PREarningDetail> earnings,
			PTOAccrualSplits applicableAmountsPerEarning = null)
		{
			PXGraph.CreateInstance<PRCalculationEngine.PRCalculationEngineUtils>()
				.GetExtension<CanadianPTOCalculationEngineUtilsExt>()
				.CreatePTODetail(graph, currentPayment, ptoDetailViewCache, bankID, earnings, applicableAmountsPerEarning);
		}

		public virtual void AdjustPTODisbursementRate(PREmployeePTOBank bank, PREarningDetail row, decimal availableHours, decimal availableMoney)
		{
			if (Base.Payments.Current.CountryID != LocationConstants.CanadaCountryCode || bank.CreateFinancialTransaction != true)
			{
				return;
			}

			PRPTOBank ptoBank = PRPTOBank.PK.Find(Base, bank.BankID);

			if (ptoBank.DisbursingType == PTODisbursingType.AverageRate)
			{
				row.Rate = availableHours <= 0 || availableMoney <= 0 ? 0 : availableMoney / availableHours;
				Base.PaymentEarningDetails.Update(row);
			}
		}

		public virtual void AdjustPTODisbursementAcctAndSub(PREmployeePTOBank bank, PREarningDetail disbursementEarning, decimal effectiveAvailableMoney, decimal disbursementAmount)
		{
			if (Base.Payments.Current.CountryID != LocationConstants.CanadaCountryCode || bank.CreateFinancialTransaction != true)
			{
				return;
			}

			PRCalculationEngine.PTODisbursementEarningDetail disbursementEarningSetup = new PRCalculationEngine.PTODisbursementEarningDetail() { PTOBankID = bank.BankID, EmployeeID = disbursementEarning.EmployeeID };

			Base.Caches[typeof(PREarningDetail)].Current = disbursementEarning;

			Base.Caches[typeof(PRCalculationEngine.PTODisbursementEarningDetail)].SetDefaultExt<PRCalculationEngine.PTODisbursementEarningDetail.liabilityAccountID>(disbursementEarningSetup);
			Base.Caches[typeof(PRCalculationEngine.PTODisbursementEarningDetail)].SetDefaultExt<PRCalculationEngine.PTODisbursementEarningDetail.liabilitySubID>(disbursementEarningSetup);
			Base.Caches[typeof(PRCalculationEngine.PTODisbursementEarningDetail)].SetDefaultExt<PRCalculationEngine.PTODisbursementEarningDetail.assetAccountID>(disbursementEarningSetup);
			Base.Caches[typeof(PRCalculationEngine.PTODisbursementEarningDetail)].SetDefaultExt<PRCalculationEngine.PTODisbursementEarningDetail.assetSubID>(disbursementEarningSetup);

			RegularAmountAttribute.EnforceEarningDetailUpdate<PRPayment.regularAmount>(Base.Payments.Cache, Base.Payments.Current, false);

			if (disbursementEarning.Amount != 0)
			{
				if (effectiveAvailableMoney <= 0)
				{
					if (effectiveAvailableMoney + disbursementEarning.Amount > 0)
					{
						// Split the earning into two parts: liability and asset
						PREarningDetail copy = CreateSplitEarningDetail(disbursementEarning);
						
						decimal nonExceededAmount = effectiveAvailableMoney + disbursementEarning.Amount.GetValueOrDefault();

						SplitEarningDetailHoursForLiabilityAndAsset(disbursementEarningSetup, disbursementEarning, copy, nonExceededAmount, bank.BankID);

						// Original earning uses liability accounts (covered portion)
						SetLiabilityAccounts(disbursementEarning, disbursementEarningSetup);
					}
					else
					{
						// Entire amount exceeds available money - use asset accounts
						SetAssetAccounts(disbursementEarning, disbursementEarningSetup);
					}
				}
				else
				{
					// Available money covers the disbursement - use liability accounts
					SetLiabilityAccounts(disbursementEarning, disbursementEarningSetup);
				}
			}

			Base.PaymentEarningDetails.Update(disbursementEarning);
			RegularAmountAttribute.EnforceEarningDetailUpdate<PRPayment.regularAmount>(Base.Payments.Cache, Base.Payments.Current, true);
		}

		public virtual PREarningDetail CreateSplitEarningDetail(PREarningDetail original)
		{
			var copy = (PREarningDetail)Base.PaymentEarningDetails.Cache.CreateCopy(original);
			copy.RecordID = null;
			copy.Amount = null;
			copy.BasePTORecordID = original.RecordID;
			return Base.PaymentEarningDetails.Insert(copy);
		}

		public virtual void SplitEarningDetailHoursForLiabilityAndAsset(PRCalculationEngine.PTODisbursementEarningDetail setup, PREarningDetail original, PREarningDetail copy, decimal nonExceededAmount, string bankID)
		{
			var ptoBank = PRPTOBank.PK.Find(Base, bankID);

			if (ptoBank != null)
			{
				decimal? originalHours = original.Hours;

				var remainingLiabilityHours = CalculateRemainingLiabilityHours(original, nonExceededAmount, ptoBank.DisbursingType);

				Base.PaymentEarningDetails.Cache.SetValueExt<PREarningDetail.hours>(original, remainingLiabilityHours);

				copy.Hours = originalHours - original.Hours;

				// Copy uses asset accounts (excess portion)
				SetAssetAccounts(copy, setup);

				Base.PaymentEarningDetails.Update(copy);
			}
		}

		public virtual decimal? CalculateRemainingLiabilityHours(PREarningDetail original, decimal nonExceededAmount, string disbursingType)
		{
			// Adjust hours if the disbursing type is Average Rate and the rate is 0 
			// to avoid division by zero which can happen if there are no available hours or money (see: AdjustPTODisbursementRate method)
			if (disbursingType == PTODisbursingType.AverageRate && original.Rate == 0)
			{
				if (original.Amount.GetValueOrDefault() != 0)
				{
					return nonExceededAmount * original.Hours / original.Amount.GetValueOrDefault();
				}
				else
				{
					// If both rate and amount are zero - preserve hours to avoid division by zero
					return original.Hours;
				}
			}
			else if (original.Rate != 0)
			{
				// Standard calculation
				return nonExceededAmount / original.Rate;
			}
			else
			{
				// Rate is zero but not average rate type - preserve hours to avoid division by zero
				return original.Hours;
			}
		}

		public virtual void SetLiabilityAccounts(PREarningDetail earning, PRCalculationEngine.PTODisbursementEarningDetail setup)
		{
			earning.AccountID = setup.LiabilityAccountID;
			earning.SubID = setup.LiabilitySubID;
		}

		public virtual void SetAssetAccounts(PREarningDetail earning, PRCalculationEngine.PTODisbursementEarningDetail setup)
		{
			earning.AccountID = setup.AssetAccountID;
			earning.SubID = setup.AssetSubID;
		}
		#endregion Helpers

		public class CanadianPTOCalculationEngineUtilsExt : PXGraphExtension<PRCalculationEngine.PRCalculationEngineUtils>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>();
			}

			public virtual void CreatePTODetail(
				PXGraph graph,
				PRPayment currentPayment,
				PXCache ptoDetailViewCache,
				string bankID,
				IEnumerable<PREarningDetail> earnings,
				PTOAccrualSplits applicableAmountsPerEarning)
			{
				var setupView = new SelectFrom<PRSetup>.View(graph);
				PRSetup preferences = setupView.SelectSingle();
				DetailSplitType splitType = Base.GetExpenseSplitSettings(
					setupView.Cache,
					preferences,
					typeof(PRSetup.ptoExpenseAcctDefault),
					typeof(PRSetup.ptoExpenseSubMask),
					PRPTOExpenseAcctSubDefault.MaskEarningType,
					PRPTOExpenseAcctSubDefault.MaskLaborItem);

				PREmployeePTOBank sourceBank = PTOHelper.GetBankSettings(graph, bankID, currentPayment.EmployeeID.Value, currentPayment.TransactionDate.Value);
				if (sourceBank?.CreateFinancialTransaction != true)
				{
					return;
				}

				PRCalculationEngine.PRCalculationEngineUtils.UnmatchedSplit unmatched = null;
				List<PREarningDetail> accruingEarningDetails = new List<PREarningDetail>();
				bool calculateApplicableAmounts = applicableAmountsPerEarning == null;
				applicableAmountsPerEarning = applicableAmountsPerEarning ?? new PTOAccrualSplits();
				foreach (PRPaymentPTOBank paymentPTOBank in SelectFrom<PRPaymentPTOBank>
					.Where<PRPaymentPTOBank.docType.IsEqual<P.AsString>
						.And<PRPaymentPTOBank.refNbr.IsEqual<P.AsString>>
						.And<PRPaymentPTOBank.bankID.IsEqual<P.AsString>>
						.And<PRPaymentPTOBank.isActive.IsEqual<True>>
						.And<PRPaymentPTOBank.accrualMoney.IsNotEqual<decimal0>>>.View.Select(graph, currentPayment.DocType, currentPayment.RefNbr, bankID))
				{
					List<PREarningDetail> currentBankAccruingEarningDetails = GetAccruingEarningDetails(graph, paymentPTOBank, sourceBank, earnings);
					accruingEarningDetails.AddRange(currentBankAccruingEarningDetails);
					if (calculateApplicableAmounts)
					{
						PTOAccrualSplits currentBankApplicableAmountsPerEarning = SplitPTOAccrualAmountsPerEarning(
						graph,
						paymentPTOBank,
						sourceBank,
						accruingEarningDetails,
						out PRCalculationEngine.PRCalculationEngineUtils.UnmatchedSplit currentBankUnmatched);

						foreach (KeyValuePair<int?, decimal?> kvp in currentBankApplicableAmountsPerEarning)
						{
							if (!applicableAmountsPerEarning.ContainsKey(kvp.Key))
							{
								applicableAmountsPerEarning[kvp.Key] = 0m;
							}
							applicableAmountsPerEarning[kvp.Key] += kvp.Value;
						}

						if (currentBankUnmatched != null)
						{
							if (unmatched == null)
							{
								unmatched = new PRCalculationEngine.PRCalculationEngineUtils.UnmatchedSplit();
							}
							unmatched.Amount += currentBankUnmatched.Amount;
						}
					}
				}

				int? paymentBranch = currentPayment.BranchID;
				if (preferences.ProjectCostAssignment != ProjectCostAssignmentType.WageLaborBurdenAssigned
					&& !splitType.SplitByProjectTask
					&& !splitType.SplitByEarningType
					&& !splitType.SplitByLaborItem)
				{
					Base.CreateDetailSplitByBranch<PRPTODetail, string>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched, paymentBranch);
				}
				else
				{
					if (preferences.ProjectCostAssignment == ProjectCostAssignmentType.WageLaborBurdenAssigned || splitType.SplitByProjectTask)
					{
						if (splitType.SplitByEarningType)
						{
							Base.CreateDetailSplitByProjectTaskAndEarningType<PRPTODetail, string>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched);
						}
						else if (splitType.SplitByLaborItem)
						{
							Base.CreateDetailSplitByProjectTaskAndLaborItem<PRPTODetail, string, PRSetup.ptoExpenseAlternateAcctDefault, PRSetup.ptoExpenseAlternateSubMask>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched, paymentBranch);

						}
						else
						{
							Base.CreateDetailSplitByProjectTask<PRPTODetail, string, PRSetup.ptoExpenseAlternateAcctDefault, PRSetup.ptoExpenseAlternateSubMask>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched, paymentBranch);
						}

					}
					else
					{
						if (splitType.SplitByEarningType)
						{
							Base.CreateDetailSplitByEarningType<PRPTODetail, string>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched);
						}
						else if (splitType.SplitByLaborItem)
						{
							Base.CreateDetailSplitByLaborItem<PRPTODetail, string, PRSetup.ptoExpenseAlternateAcctDefault, PRSetup.ptoExpenseAlternateSubMask>(ptoDetailViewCache, bankID, applicableAmountsPerEarning, accruingEarningDetails, unmatched, paymentBranch);
						}
					}
				}
			}

			protected virtual PTOAccrualSplits SplitPTOAccrualAmountsPerEarning(
				PXGraph graph,
				PRPaymentPTOBank paymentPTOBank,
				PREmployeePTOBank sourceBank,
				List<PREarningDetail> accruingEarningDetails,
				out PRCalculationEngine.PRCalculationEngineUtils.UnmatchedSplit unmatched)
			{
				unmatched = null;
				PTOAccrualSplits splits = new PTOAccrualSplits();
				PTOAccrualSplits nominalSplits = GetPTOAccrualSplits(graph, paymentPTOBank, sourceBank, accruingEarningDetails);
				decimal totalNominalAccrualMoney = nominalSplits.Sum(x => x.Value.GetValueOrDefault());

				if (totalNominalAccrualMoney != 0 && paymentPTOBank.AccrualMoney > totalNominalAccrualMoney)
				{
					foreach (PREarningDetail earning in accruingEarningDetails)
					{
						splits[earning.RecordID] = PRUtils.Round(nominalSplits[earning.RecordID] * paymentPTOBank.AccrualMoney / totalNominalAccrualMoney);
					}
				}
				else if (paymentPTOBank.AccrualMoney != 0)
				{
					decimal totalAccuralRemaining = paymentPTOBank.AccrualMoney.Value;
					foreach (PREarningDetail earning in accruingEarningDetails)
					{
						decimal currentEarningAccrual = Math.Min(totalAccuralRemaining, nominalSplits[earning.RecordID].GetValueOrDefault());
						if (currentEarningAccrual != 0)
						{
							splits[earning.RecordID] = currentEarningAccrual;
							totalAccuralRemaining -= currentEarningAccrual; 
						}

						if (totalAccuralRemaining <= 0)
						{
							break;
						}
					}
				}

				if (splits.Any())
				{
					Base.HandleRounding(splits, paymentPTOBank.AccrualMoney);
				}
				else if (paymentPTOBank.AccrualMoney != 0)
				{
					unmatched = new PRCalculationEngine.PRCalculationEngineUtils.UnmatchedSplit()
					{
						Amount = paymentPTOBank.AccrualMoney.GetValueOrDefault()
					};
				}

				return splits;
			}

			public virtual List<PREarningDetail> GetAccruingEarningDetails(PXGraph graph, PRPaymentPTOBank paymentPTOBank, PREmployeePTOBank sourceBank, IEnumerable<PREarningDetail> allEarningDetails)
			{
				HashSet<string> accrueTimeOff = new HashSet<string>();
				foreach (EPEarningType earningType in SelectFrom<EPEarningType>.View.Select(graph).FirstTableItems)
				{
					PREarningType prEarningType = earningType?.GetExtension<PREarningType>();
					if (prEarningType == null || PTOHelper.IsEarningTypeApplicableToBank(graph, paymentPTOBank, earningType.TypeCD))
					{
						accrueTimeOff.Add(earningType.TypeCD);
					}
				}

				IEnumerable<PREarningDetail> accruingEarningDetails = allEarningDetails.Where(x => accrueTimeOff.Contains(x.TypeCD)
					&& x.IsFringeRateEarning == false
					&& x.Date != null
					&& x.Date.Value.Date >= paymentPTOBank.EffectiveStartDate.Value.Date
					&& x.Date.Value.Date <= paymentPTOBank.EffectiveEndDate.Value.Date);
				if (paymentPTOBank.IsCertifiedJob == true)
				{
					accruingEarningDetails = accruingEarningDetails.Where(x => x.CertifiedJob == true);
				}

				return accruingEarningDetails.ToList();
			}

			public virtual PTOAccrualSplits GetPTOAccrualSplits(PXGraph graph, PRPaymentPTOBank paymentBank, PREmployeePTOBank sourceBank, List<PREarningDetail> accruingEarningDetails)
			{
				PTOAccrualSplits splits = new PTOAccrualSplits();
				if (paymentBank.CreateFinancialTransaction != true)
				{
					return splits;
				}

				GetAccrualPctAndMultiplier(graph, paymentBank, out decimal accrualPct, out decimal accrualMultiplier);
				PXCache earningDetailCache = graph.Caches[typeof(PREarningDetail)];
				PRPTOBank ptoBank = PRPTOBank.PK.Find(graph, sourceBank.BankID);

				foreach (PREarningDetail earning in accruingEarningDetails)
				{
					if (ptoBank.DisbursingType != PTODisbursingType.AverageRate)
					{
						splits[earning.RecordID] = earning.Amount.GetValueOrDefault() * accrualPct * accrualMultiplier;
					}
					else
					{
						// If the earning is a PTO disbursement with Average Rate disbursing type,
						// the accrual is calculated with the default rate, not the actual rate, to avoid
						// circular logic.
						PREarningDetail copy = earningDetailCache.CreateCopy(earning) as PREarningDetail;
						copy.ManualRate = false;
						PayRateAttribute.SetRate(earningDetailCache, copy);
						splits[earning.RecordID] = copy.Amount.GetValueOrDefault() * accrualPct * accrualMultiplier;
					}
				}

				return splits;
			}

			public virtual void GetAccrualPctAndMultiplier(PXGraph graph, PRPaymentPTOBank bank, out decimal accrualPct, out decimal accrualMultiplier)
			{
				accrualPct = bank.AccrualRate.GetValueOrDefault() / 100;
				accrualMultiplier = (graph.Caches<PRPayment>().Current as PRPayment)?.DocType == PayrollType.VoidCheck ? -1 : 1;
			}
		}
	}
}

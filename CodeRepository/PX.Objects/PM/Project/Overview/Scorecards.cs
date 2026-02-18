using PX.Data;
using System;

namespace PX.Objects.PM.Project.Overview
{
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class ScorecardState : PXBqlTable, IBqlTable
	{
		public abstract class key : PX.Data.BQL.BqlString.Field<key> { }

		/// <summary>
		/// The unique identifier
		/// </summary>
		[PXString(IsKey = true)]
		public virtual string Key
		{
			get;
			set;
		}

		public abstract class name : PX.Data.BQL.BqlString.Field<name> { }

		/// <summary>
		/// The scoreCard title
		/// </summary>
		[PXString]
		public virtual string Name
		{
			get;
			set;
		}

		public abstract class value : PX.Data.BQL.BqlString.Field<value> { }

		/// <summary>
		/// The scorecard value
		/// </summary>
		[PXString]
		public virtual string Value
		{
			get;
			set;
		}

		public abstract class level : PX.Data.BQL.BqlString.Field<level> { }

		/// <summary>
		/// The scorecard level (normal, warning or error)
		/// </summary>
		[PXString]
		public virtual string Level
		{
			get;
			set;
		}

		public abstract class disabled : PX.Data.BQL.BqlBool.Field<disabled> { }

		/// <summary>
		/// A field indicating that the user does not have access to this indicator.
		/// </summary>
		[PXBool]
		public virtual bool? Disabled
		{
			get;
			set;
		}
	}

	public static class ScorecardGenericInquiryScreens
	{
		public const string ProjectCompleted = GenericInquiryScreens.CostProjectionByDate;
		public const string GrossProfitAtCompletion = GenericInquiryScreens.CostProjectionByDate;
		public const string GrossProfitToDate = GenericInquiryScreens.ProjectProfitabilityByProject;
		public const string MarginToDate = GenericInquiryScreens.ProjectProfitabilityByProject;
		public const string ProjectedMargin = GenericInquiryScreens.CostProjectionByDate;
		public const string BudgetedRevenue = GenericInquiryScreens.ProjectProfitabilityByProject;
		public const string ActualRevenueToDate = GenericInquiryScreens.ProjectProfitabilityByProject;
		public const string ContractBilled = GenericInquiryScreens.ProjectProfitabilityByProject;
		public const string OverbillingUnderbilling = GenericInquiryScreens.CostProjectionByDate;
		public const string RevenueBudgetBacklog = GenericInquiryScreens.CostProjectionByDate;
		public const string ExpectedRevenue = GenericInquiryScreens.CostProjectionByDate;
		public const string BudgetedCost = GenericInquiryScreens.CostProjectionByDate;
		public const string ActualCostsToDate = GenericInquiryScreens.CostProjectionByDate;
		public const string AnticipatedCost = GenericInquiryScreens.CostProjectionByDate;
		public const string OpenCommitments = GenericInquiryScreens.CostProjectionByDate;
		public const string CostBudgetBacklog = GenericInquiryScreens.CostProjectionByDate;
		public const string Performance = GenericInquiryScreens.CostProjectionByDate;
		public const string RemainingBudget = GenericInquiryScreens.CostProjectionByDate;
		public const string OutstandingAPBills = GenericInquiryScreens.UnpaidAPBills;
		public const string PotentialChangeOrders = GenericInquiryScreens.ChangeOrders;
		public const string OpenProjectIssues = GenericInquiryScreens.ProjectIssues;
		public const string OpenRFIs = GenericInquiryScreens.RequestsForInformation;
	}

	public static class ValueFormatter
	{
		public static string FormatAmount(decimal amount)
		{
			var absAmount = Math.Abs(amount);

			if (absAmount >= 1_000_000_000)
				return $"{amount / 1_000_000_000:0.##}B";

			if (absAmount >= 1_000_000)
				return $"{amount / 1_000_000:0.##}M";

			if (absAmount >= 1_000)
				return $"{amount / 1_000:0.##}K";

			return $"{amount:0.##}";
		}

		public static string FormatPercent(decimal percent)
		{
			return $"{percent:0.##}%";
		}
	}

	public static class LevelHelper
	{
		public const string Normal = "normal";
		public const string Warning = "warning";
		public const string Error = "error";

		public static string NormalNonConditional()
		{
			return Normal;
		}

		public static string NormalIfPositive(decimal amount)
		{
			if (amount > 0)
				return Normal;

			return Error;
		}

		public static string NormalIfNonNegative(decimal amount)
		{
			if (amount >= 0)
				return Normal;

			return Error;
		}

		public static string NormalIfZero(decimal amount)
		{
			if (amount == 0)
				return Normal;

			return Error;
		}

		public static string NormalIfLessThen(decimal amount, decimal value)
		{
			if (amount < value)
				return Normal;

			return Error;
		}

		public static string WarningIfNotZero(decimal amount)
		{
			if (amount == decimal.Zero)
				return Normal;

			return Warning;
		}
	}
}

using System;

namespace PX.Objects.FA.DepreciationMethods.Parameters
{
	public class SLMethodFullDayAdditionParameters : SLMethodAdditionParameters
	{
		/// <summary>
		/// The period in which the depreciation is starting
		/// </summary>
		public FABookPeriod DepreciateFromPeriod;

		/// <summary>
		/// The period in which the depreciation is ending
		/// </summary>
		public FABookPeriod DepreciateToPeriod;

		/// <summary>
		/// Number of days in the first period (<see cref="DepreciateFromPeriod"/>) in which the fixed asset is depreciated.
		/// This is the difference between the <see cref="AdditionParameters.DepreciateFromDate"/> and the end of the <see cref="DepreciateFromPeriod"/>
		/// </summary>
		public double DaysHeldInFromPeriod;

		/// <summary>
		/// Number of days in the last period (<see cref="DepreciateToPeriod"/>) in which the fixed asset is depreciated.
		/// This is the difference between the start of the <see cref="DepreciateToPeriod"/> and the <see cref="AdditionParameters.DepreciateToDate"/>
		/// </summary>
		public double DaysHeldInToPeriod;

		/// <summary>
		/// Number of total days in <see cref="DepreciateFromPeriod"/>
		/// </summary>
		public double TotalDaysInFromPeriod;

		/// <summary>
		/// Number of total days in <see cref="DepreciateToPeriod"/>
		/// </summary>
		public double TotalDaysInToPeriod;

		/// <summary>
		/// True when depreciation starts from the start of the first period
		/// (<see cref="AdditionParameters.DepreciateFromDate"/> is a first date of the <see cref="DepreciateFromPeriod"/>)
		/// </summary>
		public bool IsFirstPeriodFull;
		/// <summary>
		/// True when the ddition is an original acquisition (the addition Period is the <see cref="DepreciateFromPeriod"/>)
		/// </summary>
		public bool IsFirstAddition;
	}
}

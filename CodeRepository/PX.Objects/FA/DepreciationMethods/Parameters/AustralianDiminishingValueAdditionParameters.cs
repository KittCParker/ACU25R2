using System;

namespace PX.Objects.FA.DepreciationMethods.Parameters
{
	public class AustralianDiminishingValueAdditionParameters : AdditionParameters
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
		/// True when the adition is an original acquisition
		/// </summary>
		public bool IsFirstAddition;
	}
}

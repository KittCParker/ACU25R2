using System;
using PX.Common;
using PX.Data;

namespace PX.Objects.Common.Discount
{
	/// <summary>
	/// Provides instances of discount engines for a specific discounted line type
	/// </summary>
	public class DiscountEngineProvider
	{
		/// <summary>
		/// Get instance of discount engines for a specific discounted line type
		/// </summary>
		/// <typeparam name="TLine">The type of discounted line</typeparam>
		/// <returns></returns>
		public static DiscountEngine<TLine, TDiscountDetail> GetEngineFor<TLine, TDiscountDetail>()
			where TLine : class, IBqlTable, new()
			where TDiscountDetail : class, IBqlTable, IDiscountDetail, new()
			=> EnginesCache<TLine, TDiscountDetail>.Engine;

		/// <summary>
		/// Caches discount engines for a specific discounted line type
		/// </summary>
		/// <typeparam name="TLine">The type of discounted line</typeparam>
		private static class EnginesCache<TLine, TDiscountDetail>
			where TLine : class, IBqlTable, new()
			where TDiscountDetail : class, IBqlTable, IDiscountDetail, new()
		{
			public static DiscountEngine<TLine, TDiscountDetail> Engine
				=> PXContext.GetSlot<DiscountEngine<TLine, TDiscountDetail>>()
				?? PXContext.SetSlot(PXGraph.CreateInstance<DiscountEngine<TLine, TDiscountDetail>>());
		}
	}
}

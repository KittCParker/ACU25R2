using System;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.SO;

namespace PX.Objects.AM.GraphExtensions
{
	public class ManageSalesAllocationsAMExtension: PXGraphExtension<ManageSalesAllocations>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		/// Overrides <seealso cref="ManageSalesAllocations.CreateBaseQuery(SalesAllocationsFilter, List{object})"/>
		[PXOverride]
		public PXSelectBase<SalesAllocation> CreateBaseQuery(SalesAllocationsFilter filter, List<object> parameters,
			Func<SalesAllocationsFilter, List<object>, PXSelectBase<SalesAllocation>> base_CreateBaseQuery)
		{
			var query = base_CreateBaseQuery(filter, parameters);

			query.WhereAnd<Where<SalesAllocationExt.aMProdCreate.IsNull.Or<SalesAllocationExt.aMProdCreate.IsNotEqual<True>>>>();

			return query;
		}
	}

	/// <exclude/>
	public sealed class SalesAllocationExt: PXCacheExtension<SalesAllocation>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		#region AMProdCreate
		[PXDBBool(BqlField = typeof(SOLineExt.aMProdCreate))]
		public bool? AMProdCreate { get; set; }
		public abstract class aMProdCreate : BqlBool.Field<aMProdCreate> { }
		#endregion
	}
}

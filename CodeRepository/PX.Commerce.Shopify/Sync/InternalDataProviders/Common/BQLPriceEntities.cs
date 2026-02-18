using PX.Commerce.Core;
using PX.Common;
using PX.Data.BQL;
using PX.Data;
using PX.Objects.IN;
using System.Collections.Generic;

namespace PX.Commerce.Shopify
{

	/// <summary>
	/// Sequence used to filter inventory items by type
	/// </summary>
	public class InventoryItemsEntityTypeSequence : IBqlConstants,
							IBqlConstantsOf<IImplement<IBqlEquitable>>,
							IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlInt>>>,
							IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlString>>>
	{
		/// <summary>
		/// 
		/// </summary>
		/// <param name="graph"></param>
		/// <returns></returns>
		public IEnumerable<object> GetValues(PXGraph graph)
		{
			yield return BCEntitiesAttribute.StockItem;
			yield return BCEntitiesAttribute.NonStockItem;
			yield return BCEntitiesAttribute.ProductWithVariant;
		}
	}
	public class ExcludedInventoryItemStatusSequence : IBqlConstants,
								IBqlConstantsOf<IImplement<IBqlEquitable>>,
								IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlInt>>>,
								IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlString>>>
	{
		public IEnumerable<object> GetValues(PXGraph graph)
		{
			yield return INItemStatus.Inactive;
			yield return InventoryItemStatus.Unknown;
			yield return INItemStatus.ToDelete;
			yield return INItemStatus.NoSales;
		}
	}

	public class InvalidSyncStatusSquence : IBqlConstants,
							IBqlConstantsOf<IImplement<IBqlEquitable>>,
							IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlInt>>>,
							IBqlConstantsOf<IImplement<IBqlCastableTo<IBqlString>>>
	{
		public IEnumerable<object> GetValues(PXGraph graph)
		{
			yield return BCSyncStatusAttribute.Filtered;
			yield return BCSyncStatusAttribute.Invalid;
			yield return BCSyncStatusAttribute.Skipped;
			yield return BCSyncStatusAttribute.Deleted;
		}
	}

}

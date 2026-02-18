using PX.Commerce.Core;
using PX.Common;
using PX.Data.BQL;
using PX.Data;
using PX.Objects.IN;
using System.Collections.Generic;

namespace PX.Commerce.BigCommerce
{

	#region FBQL Sequences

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

	#endregion

	#region entities definition for FBQL queries (for multiple joins on the same tables)


	[PXInternalUseOnly]
	[PXHidden]
	public class BCSyncStatusForPriceClass : BCSyncStatus
	{
		public new abstract class localID : PX.Data.BQL.BqlGuid.Field<localID> { }
		public new abstract class externID : PX.Data.BQL.BqlString.Field<externID> { }

		[PXDBInt]
		public override int? BindingID { get; set; }
		public new abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
		public new abstract class entityType : PX.Data.BQL.BqlString.Field<entityType> { }
		public new abstract class connectorType : BqlType<IBqlString, string>.Field<connectorType> { }
		public new abstract class syncID : PX.Data.BQL.BqlString.Field<syncID> { }
		public new abstract class lastOperation : PX.Data.BQL.BqlString.Field<lastOperation> { }
		public new abstract class lastOperationTS : PX.Data.BQL.BqlDateTime.Field<lastOperationTS> { }
		public new abstract class status : PX.Data.BQL.BqlString.Field<status> { }
	}
	[PXInternalUseOnly]
	[PXHidden]
	public class BCSyncStatusForCustomerPriceClass : BCSyncStatus
	{
		public new abstract class localID : PX.Data.BQL.BqlGuid.Field<localID> { }
		public new abstract class externID : PX.Data.BQL.BqlString.Field<externID> { }

		[PXDBInt]
		public override int? BindingID { get; set; }
		public new abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
		public new abstract class entityType : PX.Data.BQL.BqlString.Field<entityType> { }
		public new abstract class connectorType : BqlType<IBqlString, string>.Field<connectorType> { }
		public new abstract class syncID : PX.Data.BQL.BqlString.Field<syncID> { }
		public new abstract class lastOperation : PX.Data.BQL.BqlString.Field<lastOperation> { }
		public new abstract class lastOperationTS : PX.Data.BQL.BqlDateTime.Field<lastOperationTS> { }
		public new abstract class status : PX.Data.BQL.BqlString.Field<status> { }
	}

	#endregion
}


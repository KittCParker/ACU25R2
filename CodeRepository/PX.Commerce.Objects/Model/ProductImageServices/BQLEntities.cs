#nullable enable

using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using System.Collections.Generic;

namespace PX.Commerce.Objects
{
	[PXInternalUseOnly]
	[PXHidden]
	public class BCSyncDetailForVariantInventoryItem : BCSyncDetail
	{
		public new abstract class localID : PX.Data.BQL.BqlGuid.Field<localID> { }
		public new abstract class externID : PX.Data.BQL.BqlString.Field<externID> { }
		public new abstract class entityType : PX.Data.BQL.BqlString.Field<entityType> { }
		public new abstract class syncID : PX.Data.BQL.BqlString.Field<syncID> { }

		public new abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
	}

	[PXInternalUseOnly]
	[PXHidden]
	public class BCSyncStatusForVariantInventoryItem : BCSyncStatus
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

	
	/// <summary>
	/// When writing FBQL queries and we need to join the same table multiple times, we need to define a different entity for each join.
	/// Hence the following entities are defined.
	/// </summary>
	[PXInternalUseOnly]
	[PXHidden]
	public class BCSyncStatusForInventoryItem : BCSyncStatus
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
	#endregion
}

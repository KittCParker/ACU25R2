using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.DAC.Unbound;
using System;

namespace PX.Objects.IN.DAC.Projections
{
	/// <exclude/>
	[PXProjection(typeof(
		SelectFrom<InventorySearchIndex>
		.Where<Contains<InventorySearchIndex.contentAlternateID, CurrentValue<InventoryFullTextSearchFilter.containsSearchCondition>, InventorySearchIndex.indexID, CurrentValue<InventoryFullTextSearchFilter.top>>>
		))]
	[PXHidden]
	public class InventorySearchIndexAlternateIDTop : PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(InventorySearchIndex.inventoryID))]
		public virtual Int32? InventoryID { get; set; }
		#endregion

		#region IndexID
		public abstract class indexID : Data.BQL.BqlGuid.Field<indexID> { }

		[PXDBGuid(BqlField = typeof(InventorySearchIndex.indexID))]
		public virtual Guid? IndexID { get; set; }
		#endregion

		#region ContentIDDesc
		public abstract class contentIDDesc : Data.BQL.BqlString.Field<contentIDDesc> { }

		[PXDBText(IsUnicode = true, BqlField = typeof(InventorySearchIndex.contentIDDesc))]
		public virtual string ContentIDDesc { get; set; }
		#endregion

		#region ContentAlternateID
		public abstract class contentAlternateID : Data.BQL.BqlString.Field<contentAlternateID> { }

		[PXDBText(IsUnicode = true, BqlField = typeof(InventorySearchIndex.contentAlternateID))]
		public virtual string ContentAlternateID { get; set; }
		#endregion

		#region Rank
		public abstract class rank : PX.Data.BQL.BqlInt.Field<rank> { }

		[DBRank(BqlField = typeof(InventorySearchIndex.rank))]
		public virtual int? Rank { get; set; }
		#endregion
	}
}

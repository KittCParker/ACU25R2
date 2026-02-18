using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;

namespace PX.Objects.IN.RelatedItems.DAC.Projections
{
	/// <exclude/>
	[PXProjection(typeof(
		SelectFrom<INRelatedInventory>
		.InnerJoin<InventoryItem>.On<INRelatedInventory.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<INItemClass>.On<InventoryItem.itemClassID.IsEqual<INItemClass.itemClassID>>
		.Where<INRelatedInventory.createdByPossibleRelatedItem.IsEqual<True>
			.And<INRelatedInventory.relation.IsEqual<InventoryRelation.crossSell>>
			.And<INRelatedInventory.acceptedMLSuggestion.IsEqual<False>>>))]
	[PXHidden]
	public class INCrossSellSuggestionProcessResult : PXBqlTable, IBqlTable
	{
		#region Selected
		public abstract class selected : BqlBool.Field<selected> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }
		#endregion

		#region OriginalInventoryID
		public abstract class originalInventoryID : BqlInt.Field<originalInventoryID> { }

		[AnyInventory(IsKey = true, BqlField = typeof(INRelatedInventory.inventoryID), DescriptionField = typeof(InventoryItem.descr), DisplayName = "Original Item ID", Enabled = false)]
		public virtual int? OriginalInventoryID { get; set; }
		#endregion

		#region OriginalDesc
		public abstract class originalDescr : BqlInt.Field<originalDescr> { }

		[PXString]
		[PXUIField(DisplayName = "Original Item Description", Enabled = false)]
		[PXFormula(typeof(Selector<originalInventoryID, InventoryItem.descr>))]
		public virtual string OriginalDescr { get; set; }
		#endregion

		#region LineID
		public abstract class lineID : BqlInt.Field<lineID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(INRelatedInventory.lineID))]
		public virtual int? LineID { get; set; }
		#endregion


		#region CrossSellInventoryID
		public abstract class crossSellInventoryID : BqlInt.Field<crossSellInventoryID> { }

		[AnyInventory(BqlField = typeof(INRelatedInventory.relatedInventoryID), DescriptionField = typeof(InventoryItem.descr), DisplayName = "Cross-Sell Item ID", Enabled = false)]
		public virtual int? CrossSellInventoryID { get; set; }
		#endregion

		#region CrossSellDesc
		public abstract class crossSellDescr : BqlInt.Field<crossSellDescr> { }

		[PXString]
		[PXUIField(DisplayName = "Cross-Sell Item Description", Enabled = false)]
		[PXFormula(typeof(Selector<crossSellInventoryID, InventoryItem.descr>))]
		public virtual string CrossSellDescr { get; set; }
		#endregion

		#region Rank
		public abstract class rank : BqlInt.Field<rank> { }

		[PXDBInt(BqlField = typeof(INRelatedInventory.rank))]
		[PXUIField(DisplayName = "Rank", Enabled = false)]
		public virtual int? Rank { get; set; }
		#endregion

		#region Tag
		public abstract class tag : BqlString.Field<tag> { }

		[PXDBString(4, IsFixed = true, BqlField = typeof(INRelatedInventory.tag))]
		[PXUIField(DisplayName = "Tag", Enabled = false)]
		[InventoryRelationTag.List]
		public virtual string Tag { get; set; }
		#endregion

		#region UOM
		public abstract class uom : BqlString.Field<uom> { }

		[INUnit(typeof(crossSellInventoryID), BqlField = typeof(INRelatedInventory.uom))]
		[PXDefault]
		public virtual string UOM { get; set; }
		#endregion

		#region Qty
		public abstract class qty : BqlDecimal.Field<qty> { }

		[PXDBQuantity(typeof(uom), typeof(baseQty), MinValue = 0, HandleEmptyKey = true, BqlField = typeof(INRelatedInventory.qty))]
		[PXUIField(DisplayName = "Quantity")]
		[PXDefault]
		public virtual decimal? Qty { get; set; }
		#endregion

		#region BaseQty
		public abstract class baseQty : BqlDecimal.Field<baseQty> { }

		[PXDBDecimal(6, MinValue = 0, BqlField = typeof(INRelatedInventory.baseQty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? BaseQty { get; set; }
		#endregion

		#region EffectiveDate
		public abstract class effectiveDate : BqlDateTime.Field<effectiveDate> { }

		[PXDBDate(BqlField = typeof(INRelatedInventory.effectiveDate))]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Effective Date")]
		public virtual DateTime? EffectiveDate { get; set; }
		#endregion

		#region ExpirationDate
		public abstract class expirationDate : BqlDateTime.Field<expirationDate> { }

		[PXDBDate(BqlField = typeof(INRelatedInventory.expirationDate))]
		[PXUIField(DisplayName = "Expiration Date")]
		public virtual DateTime? ExpirationDate { get; set; }
		#endregion

		#region MLScore
		[PXDBDecimal(6, MinValue = 0, MaxValue = 1, BqlField = typeof(INRelatedInventory.mLScore))]
		public virtual decimal? MLScore { get; set; }
		public abstract class mLScore : BqlDecimal.Field<mLScore> { }
		#endregion

		#region MLScorePercent
		[PXDecimal(0, MinValue = 0, MaxValue = 100)]
		[PXUIField(DisplayName = "Relevance Score (%)", Enabled = false)]
		[PXDBCalced(typeof(Mult<INRelatedInventory.mLScore, decimal100>), typeof(decimal))]
		public virtual decimal? MLScorePercent { get; set; }
		public abstract class mLScorePercent : BqlDecimal.Field<mLScorePercent> { }
		#endregion

		#region OriginalItemClassID
		public abstract class originalItemClassID : BqlInt.Field<originalItemClassID> { }

		[PXDBInt(BqlField = typeof(INItemClass.itemClassID))]
		[PXUIField(DisplayName = "Original Item Class ID", Visible = false, Enabled = false)]
		[PXDimensionSelector(INItemClass.Dimension, typeof(Search<INItemClass.itemClassID>), typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr))]
		public virtual int? OriginalItemClassID { get; set; }
		#endregion

		#region OriginalItemClassDescr
		public abstract class originalItemClassDescr : BqlString.Field<originalItemClassDescr> { }

		[PXDBString(BqlField = typeof(INItemClass.descr))]
		[PXUIField(DisplayName = "Original Item Class Description", Visible = false, Enabled = false)]
		public virtual string OriginalItemClassDescr { get; set; }
		#endregion

		#region Relation
		[PXDBString(5, IsFixed = true, BqlField = typeof(INRelatedInventory.relation))]
		public virtual string Relation { get; set; }
		public abstract class relation : BqlString.Field<relation> { }
		#endregion

		#region Required
		public abstract class required : BqlBool.Field<required> { }

		[PXDBBool(BqlField = typeof(INRelatedInventory.required))]
		[PXUIField(DisplayName = "Required", Visible = false, Enabled = false)]
		public virtual bool? Required { get; set; }
		#endregion

		#region IsActive
		public abstract class isActive : BqlBool.Field<isActive> { }

		[PXDBBool(BqlField = typeof(INRelatedInventory.isActive))]
		[PXUIField(DisplayName = "Active", Visible = false, Enabled = false)]
		public virtual bool? IsActive { get; set; }
		#endregion
	}
}

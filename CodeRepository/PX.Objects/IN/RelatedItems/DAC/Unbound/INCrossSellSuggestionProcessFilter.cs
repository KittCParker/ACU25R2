using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN.RelatedItems.DAC.Unbound
{
	/// <exclude/>
	[PXHidden]
	public class INCrossSellSuggestionProcessFilter : PXBqlTable, IBqlTable
	{
		#region Action
		public abstract class action : PX.Data.BQL.BqlString.Field<action>
		{
			public const string ApproveCrossSellSuggestion = nameof(ApproveCrossSellSuggestion);
			public const string DeleteCrossSellSuggestion = nameof(DeleteCrossSellSuggestion);

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute() : base(
					new[] {
						Pair(ApproveCrossSellSuggestion, Messages.ApproveCrossSellSuggestion),
						Pair(DeleteCrossSellSuggestion, Messages.DeleteCrossSellSuggestion),
					})
				{ }
			}

			public class approveCrossSellSuggestion : PX.Data.BQL.BqlString.Constant<approveCrossSellSuggestion>
			{
				public approveCrossSellSuggestion() : base(ApproveCrossSellSuggestion) { }
			}

			public class deleteCrossSellSuggestion : PX.Data.BQL.BqlString.Constant<deleteCrossSellSuggestion>
			{
				public deleteCrossSellSuggestion() : base(DeleteCrossSellSuggestion) { }
			}
		}

		[PXString]
		[PXUnboundDefault(action.ApproveCrossSellSuggestion)]
		[action.List]
		[PXUIField(DisplayName = "Action", Required = true)]
		public virtual string Action { get;	set; }
		#endregion

		#region Original Item Class
		public abstract class originalItemClassID : Data.BQL.BqlInt.Field<originalItemClassID> { }
		[PXDBInt]
		[PXUIField(DisplayName = "Original Item Class")]
		[PXDimensionSelector(INItemClass.Dimension,
			typeof(Search<INItemClass.itemClassID>),
			typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr))]
		public virtual int? OriginalItemClassID	{ get; set;	}
		#endregion

		#region Original Item
		public abstract class originalInventoryID : Data.BQL.BqlInt.Field<originalInventoryID> { }

		[AnyInventory(DisplayName = "Original Item")]
		[PXRestrictor(typeof(Where<
			Current<originalItemClassID>, IsNull,
			Or<InventoryItem.itemClassID, Equal<Current<originalItemClassID>>>>), null)]
		public virtual int? OriginalInventoryID { get; set; }
		#endregion

		#region Cross-Sell Item
		public abstract class crossSellInventoryID : Data.BQL.BqlInt.Field<crossSellInventoryID> { }

		[AnyInventory(DisplayName = "Cross-Sell Item")]
		public virtual int? CrossSellInventoryID { get; set; }
		#endregion
	}
}

#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Accumulator
{
	/// <summary>
	/// Accumulator DAC for <see cref="AMProdItem"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMProdItem))]
	public class ProdItemUpdate : PXBqlTable, IBqlTable, IProdOrder
	{
		// Keys
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[AMOrderTypeField(IsKey = true)]
		public virtual string? OrderType { get; set; }

		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[ProductionNbr(IsKey = true)]
		public virtual string? ProdOrdID { get; set; }

		#endregion

		// Accumulate
		#region QtyComplete
		public abstract class qtyComplete : PX.Data.BQL.BqlDecimal.Field<qtyComplete> { }


		[PXUIField(DisplayName = "Qty. Complete", Enabled = false)]
		[PXDBQuantity(typeof(AMProdItem.uOM), typeof(AMProdItem.baseQtyComplete), HandleEmptyKey = true)]
		public virtual Decimal? QtyComplete { get; set; }
		#endregion
		#region BaseQtyComplete
		public abstract class baseQtyComplete : PX.Data.BQL.BqlDecimal.Field<baseQtyComplete> { }

		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Qty Complete")]
		public virtual Decimal? BaseQtyComplete { get; set; }
		#endregion
		#region QtyScrapped
		public abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }

		[PXUIField(DisplayName = "Qty. Scrapped", Enabled = false)]
		[PXDBQuantity(typeof(AMProdItem.uOM), typeof(AMProdItem.baseQtyScrapped), HandleEmptyKey = true)]
		public virtual Decimal? QtyScrapped { get; set; }
		#endregion
		#region BaseQtyScrapped
		public abstract class baseQtyScrapped : PX.Data.BQL.BqlDecimal.Field<baseQtyScrapped> { }

		[PXDBDecimal(6)]
		public virtual Decimal? BaseQtyScrapped { get; set; }
		#endregion
		#region WIPComp
		public abstract class wIPComp : PX.Data.BQL.BqlDecimal.Field<wIPComp> { }

		protected Decimal? _WIPComp;
		[PXDBBaseCury]
		[PXUIField(DisplayName = "MFG to Inventory", Enabled = false)]
		public virtual Decimal? WIPComp
		{
			get
			{
				return this._WIPComp;
			}
			set
			{
				this._WIPComp = value;
			}
		}
		#endregion
		#region WIPTotal
		/// <inheritdoc cref="AMProdItem.WIPTotal"/>
		public abstract class wIPTotal : PX.Data.BQL.BqlDecimal.Field<wIPTotal> { }

		/// <inheritdoc cref="AMProdItem.WIPTotal"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "WIP Total", Enabled = false)]
		public virtual Decimal? WIPTotal { get; set; }
		#endregion

		#region LineCntrEvnt
		public abstract class lineCntrEvnt : PX.Data.BQL.BqlInt.Field<lineCntrEvnt> { }

		protected int? _LineCntrEvnt;
		[PXDBInt]
		[PXUIField(DisplayName = "Event Line Cntr", Enabled = false, Visible = false)]
		public virtual int? LineCntrEvnt { get; set; }
		#endregion

		// Update
		#region StatusID
		public abstract class statusID : PX.Data.BQL.BqlString.Field<statusID> { }

		[PXDBString(1, IsFixed = true)]
		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public virtual string? StatusID { get; set; }
		#endregion
		#region HasTransactions
		public abstract class hasTransactions : PX.Data.BQL.BqlBool.Field<hasTransactions> { }


		[PXDBBool]
		[PXUIField(DisplayName = "HasTransactions", Visible = false, Enabled = false)]
		public virtual Boolean? HasTransactions { get; set; }
		#endregion
		#region Completed
		public abstract class completed : PX.Data.BQL.BqlBool.Field<completed> { }
		//TODO: add comments and protected properties

		[PXDBBool]
		[PXUIField(DisplayName = "Completed", Visible = false, Enabled = false)]
		public virtual Boolean? Completed { get; set; }
		#endregion
		#region LastModifiedByID

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }

		#endregion
		#region LastModifiedByScreenID

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID()]
		public virtual string? LastModifiedByScreenID { get; set; }

		#endregion
		#region LastModifiedDateTime

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }

		#endregion

		public class AccumulatorAttribute : PXAccumulatorAttribute
		{
			public AccumulatorAttribute()
			{
				SingleRecord = true;
			}

			protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
			{
				if (!base.PrepareInsert(cache, row, columns))
					return false;

				var prodItem = (ProdItemUpdate)row;

				if (prodItem.LineCntrEvnt.HasValue)
				{
					columns.Update<lineCntrEvnt>(prodItem.LineCntrEvnt, PXDataFieldAssign.AssignBehavior.Maximize);
				}

				if (!string.IsNullOrWhiteSpace(prodItem.StatusID))
				{
					columns.Update<statusID>(PXDataFieldAssign.AssignBehavior.Replace); 
				}

				columns.UpdateOnly = true;
				columns.Update<hasTransactions>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedByID>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedDateTime>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedByScreenID>(PXDataFieldAssign.AssignBehavior.Replace);

				return true;
			}
		}
	}
}

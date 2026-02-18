using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM
{
	/// <summary>
	/// Aggregate of <see cref="AMProdItem"/> child orders which have the same product production order.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(Select4<AMProdItem,
		Aggregate<Min<AMProdItem.startDate,
			Max<AMProdItem.endDate,
			GroupBy<AMProdItem.productOrderType,
			GroupBy<AMProdItem.productOrdID>>>>>>), Persistent = false)]
    public class AMProductItemDates : PXBqlTable, IBqlTable
    {
        #region OrderType
		/// <inheritdoc cref="AMProdItem.productOrderType"/>
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> {}

		/// <inheritdoc cref="AMProdItem.ProductOrderType"/>
        [AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdItem.productOrderType))]
        public virtual String OrderType { get; set; }
        #endregion
        #region ProdOrdID
		/// <inheritdoc cref="AMProdItem.productOrdID"/>
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> {}

		/// <inheritdoc cref="AMProdItem.ProductOrdID"/>
        [ProductionNbr(IsKey = true, Required = true, BqlField = typeof(AMProdItem.productOrdID))]
		[ProductionOrderSelector(typeof(AMProductItemDates.orderType), true)]
        public virtual String ProdOrdID { get; set; }
        #endregion
		#region StartDate
		/// <inheritdoc cref="StartDate"/>
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }

		/// <inheritdoc cref="AMProdItem.StartDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMProdItem.startDate), PreserveTime = true)]
		[PXUIField(DisplayName = "Start Date")]
        public virtual DateTime? StartDate { get; set; }
		#endregion
		#region EndDate
		/// <inheritdoc cref="EndDate"/>
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }

		/// <inheritdoc cref="AMProdItem.EndDate"/>
		[PXDBDateAndTime(BqlField = typeof(AMProdItem.endDate), PreserveTime = true)]
		[PXUIField(DisplayName = "End Date")]
        public virtual DateTime? EndDate { get; set; }
		#endregion
	}
}

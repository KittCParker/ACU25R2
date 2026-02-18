using PX.Data;
using PX.Objects.AM.Attributes;

namespace PX.Objects.AM
{
	/// <summary>
	/// Aggregate of <see cref="AMProdItem"/> child orders which have the same product production order.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(Select<AMProdItem>))]
    public class AMProdItemProduct : AMProdItem
    {
		#region OrderType
        public new abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
        #endregion
        #region ProdOrdID
        public new abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
        #endregion
        #region ScheduleStatus
        public new abstract class scheduleStatus : PX.Data.BQL.BqlString.Field<scheduleStatus> { }

		/// <inheritdoc cref="AMProdItem.ScheduleStatus"/>
		[PXDBString(BqlField = typeof(AMProdItem.scheduleStatus))]
        public override string ScheduleStatus { get; set; }
        #endregion
	}
}

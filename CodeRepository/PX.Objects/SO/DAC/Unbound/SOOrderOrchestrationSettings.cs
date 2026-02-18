using System;
using PX.Data;

namespace PX.Objects.SO
{
	/// <summary>
	/// The orchestration settings that are displayed in the Orchestrate Order dialog box.
	/// </summary>
	[PXCacheName(Messages.OrderOrchestrationSettings)]
	public class SOOrderOrchestrationSettings : PXBqlTable, IBqlTable
	{
		#region OrchestrationStrategy
		/// <inheritdoc cref="SOOrderType.orchestrationStrategy"/>
		[PXString]
		[PXUIField(DisplayName = "Fulfillment Strategy", Enabled = false)]
		[OrchestrationStrategies.List]
		public string OrchestrationStrategy { get; set; }
		public abstract class orchestrationStrategy : PX.Data.BQL.BqlString.Field<orchestrationStrategy> { }
		#endregion

		#region LimitWarehouse
		/// <inheritdoc cref="SOOrderType.LimitWarehouse"/>
		[PXBool]
		[PXUIField(DisplayName = "Limit Number Of Fulfillment Warehouses", Enabled = false)]
		public bool? LimitWarehouse { get; set; }
		public abstract class limitWarehouse : PX.Data.BQL.BqlBool.Field<limitWarehouse> { }
		#endregion

		#region NumberOfWarehouses
		/// <inheritdoc cref="SOOrderType.NumberOfWarehouses"/>
		[PXInt]
		[PXUIField(DisplayName = "Number of Fulfillment Warehouses", Enabled = false)]
		[PXUIVisible(typeof(Where<limitWarehouse, Equal<True>>))]
		public Int32? NumberOfWarehouses { get; set; }
		public abstract class numberOfWarehouses : PX.Data.BQL.BqlInt.Field<numberOfWarehouses> { }
		#endregion

		#region ShippingZoneID
		/// <summary>
		/// The <see cref="CS.ShippingZone.ZoneID">shipping zone</see> that is used to found the <see cref="SOOrchestrationPlan"/> record.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Shipping Zone", Enabled = false)]
		[PXUIVisible(typeof(Where<orchestrationStrategy, Equal<OrchestrationStrategies.destinationPriority>>))]
		public virtual String ShippingZoneID { get; set; }
		public abstract class shippingZoneID : PX.Data.BQL.BqlString.Field<shippingZoneID> { }
		#endregion
	}
}

using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	/// <summary>
	/// An order orchestration plan.
	/// </summary>
	[Serializable]
	[PXCacheName(Messages.OrchestrationPlan)]
	[PXPrimaryGraph(typeof(SOOrchestrationPlanMaint))]
	public class SOOrchestrationPlan : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SOOrchestrationPlan>.By<planID>
		{
			public static SOOrchestrationPlan Find(PXGraph graph, string planID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, planID, options);
		}

		public static class FK
		{
			public class INSite : IN.INSite.PK.ForeignKeyOf<SOOrchestrationPlan>.By<sourceSiteID> { }
			public class ShippingZone : CS.ShippingZone.PK.ForeignKeyOf<SOOrchestrationPlan>.By<shippingZoneID> { }
		}
		#endregion

		#region PlanID
		/// <summary>
		/// The ID of the order orchestration plan.
		/// </summary>
		[PXDefault]
		[PXSelector(
			typeof(SelectFrom<SOOrchestrationPlan>.SearchFor<planID>),
			typeof(SOOrchestrationPlan.planID),
			typeof(SOOrchestrationPlan.planDescription))]
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask = ">aaaaaaaaaaaaaaa")]
		[PXUIField(DisplayName = "Plan ID")]
		public virtual string PlanID { get; set; }
		public abstract class planID : PX.Data.BQL.BqlString.Field<planID> { }
		#endregion

		#region PlanDescription
		/// <summary>
		/// A description of the <see cref="SOOrchestrationPlan"/> record.
		/// </summary>
		[PXDBString(256, IsUnicode = true)]
		[PXUIField(DisplayName = "Description")]
		public virtual string PlanDescription { get; set; }
		public abstract class planDescription : PX.Data.BQL.BqlString.Field<planDescription> { }
		#endregion

		#region Strategy
		/// <summary>
		/// The order orchestration fulfillment strategy for the orchestration plan.
		/// </summary>
		[PXDefault(OrchestrationStrategies.DestinationPriority)]
		[OrchestrationStrategies.ShortList]
		[PXDBString(2)]
		[PXUIField(DisplayName = "Fulfillment Strategy")]
		public string Strategy { get; set; }
		public abstract class strategy : PX.Data.BQL.BqlString.Field<strategy> { }
		#endregion

		#region ShippingZoneID
		/// <summary>
		/// The shipping zone (which is identified by <see cref="CS.ShippingZone.ZoneID"/>) that helps to find
		/// a correct <see cref="SOOrchestrationPlan"/> record for the <see cref="SOOrder"/> record.
		/// </summary>
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXForeignReference(typeof(FK.ShippingZone))]
		[PXFormula(typeof(Default<strategy>))]
		[PXUIVisible(typeof(Where<strategy, Equal<OrchestrationStrategies.destinationPriority>>))]
		[PXUIRequired(typeof(Where<strategy, Equal<OrchestrationStrategies.destinationPriority>>))]
		[PXSelector(typeof(SelectFrom<CS.ShippingZone>.SearchFor<CS.ShippingZone.zoneID>),
			DescriptionField = typeof(CS.ShippingZone.description))]
		[PXDBString(15, IsUnicode = true, InputMask = ">aaaaaaaaaaaaaaa")]
		[PXUIField(DisplayName = "Shipping Zone", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ShippingZoneID { get; set; }
		public abstract class shippingZoneID : PX.Data.BQL.BqlString.Field<shippingZoneID> { }
		#endregion

		#region SourceSiteID
		/// <summary>
		/// The warehouse (which is identified by <see cref="INSite.SiteID"/>) that helps to find a
		/// correct <see cref="SOOrchestrationPlan"/> record for the <see cref="SOLine"/> record.
		/// </summary>
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXForeignReference(typeof(FK.INSite))]
		[PXFormula(typeof(Default<strategy>))]
		[PXUIVisible(typeof(Where<strategy, Equal<OrchestrationStrategies.warehousePriority>>))]
		[PXUIRequired(typeof(Where<strategy, Equal<OrchestrationStrategies.warehousePriority>>))]
		[Site(DisplayName = "Source Warehouse",
				DescriptionField = typeof(INSite.descr),
				BqlField = typeof(SOOrchestrationPlan.sourceSiteID))]
		public virtual Int32? SourceSiteID { get; set; }
		public abstract class sourceSiteID : PX.Data.BQL.BqlInt.Field<sourceSiteID> { }
		#endregion

		#region IncludeSourceWarehouse
		/// <summary>
		/// When this value is <see langword="true" />, a new line will be added to the top of the grid
		/// on the Orchestration Plans (SO304600) form. The Warehouse field in this line will display the
		/// current source warehouse (which is defined by the <see cref="sourceSiteID"/> field).
		/// </summary>
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXFormula(typeof(Default<strategy>))]
		[PXUIVisible(typeof(Where<strategy, Equal<OrchestrationStrategies.warehousePriority>>))]
		[PXDBBool]
		[PXUIField(DisplayName = "Include Source Warehouse")]
		public bool? IncludeSourceWarehouse { get; set; }
		public abstract class includeSourceWarehouse : PX.Data.BQL.BqlBool.Field<includeSourceWarehouse> { }
		#endregion

		#region IsActive
		/// <summary>
		/// A Boolean value that indicates whether the orchestration plan has active status.
		/// </summary>
		[PXDefault(true)]
		[PXDBBool]
		[PXUIField(DisplayName = "Active")]
		public bool? IsActive { get; set; }
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		#endregion

		#region LineCntr
		/// <summary>
		/// The line counter for <see cref="SOOrchestrationPlanLine"/> detail lines.
		/// </summary>
		[PXDefault(0)]
		[PXDBInt]
		public virtual Int32? LineCntr { get; set; }
		public abstract class lineCntr : PX.Data.BQL.BqlInt.Field<lineCntr> { }
		#endregion

		#region Audit Fields
		#region CreatedByID
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime 
		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#endregion

		#region tstamp 
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		#endregion
	}
}

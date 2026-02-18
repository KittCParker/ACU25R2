using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	/// <summary>
	/// A detail line of an orchestration plan (<see cref="SOOrchestrationPlan"/>).
	/// </summary>
	[PXCacheName(Messages.OrchestrationPlanLine)]
	public class SOOrchestrationPlanLine : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SOOrchestrationPlanLine>.By<planID, lineNbr>
		{
			public static SOOrchestrationPlanLine Find(PXGraph graph, string planID, int? lineNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, planID, lineNbr, options);
		}
		public static class FK
		{
			public class SOOrchestrationPlan : PX.Objects.SO.SOOrchestrationPlan.PK.ForeignKeyOf<SOOrchestrationPlanLine>.By<planID> { }
			public class INSite : IN.INSite.PK.ForeignKeyOf<SOOrchestrationPlanLine>.By<targetSiteID> { }
		}
		#endregion

		#region PlanID
		/// <summary>
		/// The ID of the parent order orchestration plan.
		/// </summary>
		[PXDBDefault(typeof(SOOrchestrationPlan.planID))]
		[PXParent(typeof(SOOrchestrationPlanLine.FK.SOOrchestrationPlan))]
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask = ">aaaaaaaaaaaaaaa")]
		[PXUIField(DisplayName = "Plan ID")]
		public virtual string PlanID { get; set; }
		public abstract class planID : PX.Data.BQL.BqlString.Field<planID> { }
		#endregion

		#region LineNbr
		/// <summary>
		/// The sequence number of the <see cref="SOOrchestrationPlanLine"/> detail line.
		/// </summary>
		[PXLineNbr(typeof(SOOrchestrationPlan.lineCntr))]
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false)]
		public virtual Int32? LineNbr { get; set; }
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
		#endregion

		#region TargetSiteID
		/// <summary>
		/// The alternative warehouse (which is identified by <see cref="INSite.SiteID"/>) that
		/// can be assigned to a <see cref="SOLine"/> record during the orchestration.
		/// </summary>
		[PXDefault]
		[PXForeignReference(typeof(FK.INSite))]
		[PXCheckUnique(typeof(targetSiteID),
			Where = typeof(Where<targetSiteID.IsEqual<targetSiteID.FromCurrent>.And<planID.IsEqual<planID.FromCurrent>>>),
			ErrorMessage = Messages.WarehouseAlreadyExist,
			ClearOnDuplicate = true)]
		[PXUIEnabled(typeof(Where<SOOrchestrationPlan.strategy.FromCurrent.IsNotEqual<OrchestrationStrategies.warehousePriority>
				.Or<SOOrchestrationPlanLine.targetSiteID.IsNull> 
						.Or<SOOrchestrationPlan.sourceSiteID.FromCurrent.IsNull>
					.Or<SOOrchestrationPlanLine.targetSiteID.IsNotEqual<SOOrchestrationPlan.sourceSiteID.FromCurrent>>>))]
		[Site(DisplayName = "Warehouse", DescriptionField = typeof(INSite.descr), Required = true)]
		public virtual Int32? TargetSiteID { get; set; }
		public abstract class targetSiteID : PX.Data.BQL.BqlInt.Field<targetSiteID> { }
		#endregion

		#region Priority
		/// <summary>
		///  The priority of the warehouse when the system checks available quantity for shipping.
		/// </summary>
		[PXDefault]
		[PXUIEnabled(typeof(Where<SOOrchestrationPlan.strategy.FromCurrent.IsNotEqual<OrchestrationStrategies.warehousePriority>
				.Or<SOOrchestrationPlanLine.targetSiteID.IsNull>
						.Or<SOOrchestrationPlan.sourceSiteID.FromCurrent.IsNull>
					.Or<SOOrchestrationPlanLine.targetSiteID.IsNotEqual<SOOrchestrationPlan.sourceSiteID.FromCurrent>>>))]
		[PXDBInt]
		[PXUIField(DisplayName = "Priority", Required = true)]
		public virtual Int32? Priority { get; set; }
		public abstract class priority : PX.Data.BQL.BqlInt.Field<priority> { }
		#endregion

		#region MaintainSaftyStock
		/// <summary>
		/// A Boolean value that indicates whether the safety stock
		/// should be maintained during the order orchestration.
		/// </summary>
		[PXDefault(false)]
		[PXDBBool]
		[PXUIField(DisplayName = "Maintain Safety Stock")]
		public bool? MaintainSaftyStock { get; set; }
		public abstract class maintainSaftyStock : PX.Data.BQL.BqlBool.Field<maintainSaftyStock> { }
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

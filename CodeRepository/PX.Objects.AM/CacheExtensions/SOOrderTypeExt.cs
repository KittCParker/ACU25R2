using System;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.SO;

namespace PX.Objects.AM.CacheExtensions
{
    /// <summary>
    /// Manufacturing Cache Extension for <see cref="PX.Objects.SO.SOOrderType"/>
    /// </summary>
    [Serializable]
    public sealed class SOOrderTypeExt : PXCacheExtension<SOOrderType>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.manufacturing>() || Features.MRPOrDRPEnabled();
        }

        #region AMConfigurationEntry
        public abstract class aMConfigurationEntry : PX.Data.BQL.BqlString.Field<aMConfigurationEntry> { }
        /// <summary>
        /// Indicates if the Order Type allows the user to launch the configuration entry page.
        /// </summary>
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Allow Configuration Entry")]
        public bool? AMConfigurationEntry { get; set; }
        #endregion
        #region AMEstimateEntry
        public abstract class aMEstimateEntry : PX.Data.BQL.BqlBool.Field<aMEstimateEntry> { }

        /// <summary>
        /// Indicates if the Order Type allows the user to enter estimates on a sales order.
        /// </summary>
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Allow Estimating")]
        public bool? AMEstimateEntry { get; set; }
        #endregion
        #region AMEnableWarehouseLinkedProduction
        public abstract class aMEnableWarehouseLinkedProduction : PX.Data.BQL.BqlBool.Field<aMEnableWarehouseLinkedProduction> { }

        /// <summary>
        /// Indicates if Warehouse should be enabled with Linked Production 
        /// </summary>
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = Messages.EnableWarehouseLines, FieldClass = Features.MANUFACTURINGFIELDCLASS)]
        public bool? AMEnableWarehouseLinkedProduction { get; set; }
        #endregion
        #region AMMTOOrder
        public abstract class aMMTOOrder : PX.Data.BQL.BqlBool.Field<aMMTOOrder> { }

        /// <summary>
        /// Indicates if the Order Type when selected on a sales order
        /// allows the user to click the ACtions > Production Orders button to create 
        /// production orders for the given sales order number
        /// </summary>
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "MTO Order", FieldClass = Features.MANUFACTURINGFIELDCLASS)]
        public bool? AMMTOOrder { get; set; }
		#endregion
		#region AMIncludeSupplyPlan
		public abstract class aMIncludeSupplyPlan : PX.Data.BQL.BqlBool.Field<aMIncludeSupplyPlan> { }

		/// <summary>
		/// Will RMA supply lines be included in MRP
		/// </summary>
		[PXDBBool]
		[PXDefault(typeof(True.When<SOOrderType.behavior.IsNotEqual<SOBehavior.rM>>.Else<False>),PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Include Returns in Inventory Planning Supply", FieldClass = Features.MRPDRP)]
		public bool? AMIncludeSupplyPlan { get; set; }
		#endregion
		#region AMEnableLinkingProdOrders
        public abstract class aMEnableLinkingProdOrders : PX.Data.BQL.BqlBool.Field<aMEnableLinkingProdOrders> { }

        /// <summary>
        /// Allow linking to production orders
        /// </summary>
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = Messages.EnableLinkingProdOrders, FieldClass = Features.MANUFACTURINGFIELDCLASS)]
        public bool? AMEnableLinkingProdOrders { get; set; }
        #endregion
		#region AMLinkableSOStatuses
        public abstract class aMLinkableSOStatuses : PX.Data.BQL.BqlString.Field<aMLinkableSOStatuses> { }

        /// <summary>
        /// Valid order statuses to enable creation of production orders
        /// </summary>
        [PXDBString]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = Messages.LinkableSOStatuses, FieldClass = Features.MANUFACTURINGFIELDCLASS)]
		[AMListWithLinkableStatuses]
        public String AMLinkableSOStatuses { get; set; }
        #endregion
	}
}

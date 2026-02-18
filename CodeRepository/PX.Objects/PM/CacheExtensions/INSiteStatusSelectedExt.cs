using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PM.CacheExtensions
{
	/// <summary>
	/// DAC Extension of INSiteStatusSelected to add additional attributes
	/// </summary>
	public sealed class INSiteStatusSelectedExt : PXCacheExtension<INSiteStatusSelected>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();

		#region ProjectID

		public abstract class projectID : Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// Project
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = "Project")]
		[PXFormula(typeof(
			INCostCenter.projectID.FromSelectorOf<INSiteStatusSelected.costCenterID.FromCurrent>.
				When<INSiteStatusSelected.costCenterID.FromCurrent.IsNotEqual<CostCenter.freeStock>>.
			Else<INLocation.projectID.FromSelectorOf<INSiteStatusSelected.locationID.FromCurrent>>
			))]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD))]
		public int? ProjectID { get; set; }

		#endregion

		#region TaskID

		public abstract class taskID : Data.BQL.BqlInt.Field<taskID> { }

		/// <summary>
		/// Project Task
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = "Project Task")]
		[PXFormula(typeof(
			INCostCenter.taskID.FromSelectorOf<INSiteStatusSelected.costCenterID.FromCurrent>.
				When<INSiteStatusSelected.costCenterID.FromCurrent.IsNotEqual<CostCenter.freeStock>>.
			Else<INLocation.taskID.FromSelectorOf<INSiteStatusSelected.locationID.FromCurrent>>))]
		[PXSelector(typeof(SelectFrom<PMTask>.Where<PMTask.projectID.IsEqual<projectID.FromCurrent>.And<PMTask.taskID.IsEqual<taskID.FromCurrent>>>.SearchFor<PMTask.taskID>),
			SubstituteKey = typeof(PMTask.taskCD))]
		public int? TaskID { get; set; }

		#endregion

		#region InventorySource
		public abstract class inventorySource : Data.BQL.BqlString.Field<inventorySource> { }

		/// <summary>
		/// Inventory Source
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Inventory Source")]
		[PXFormula(typeof(
			InventorySourceType.projectStock
				.When<projectID.FromCurrent.IsNotNull>.
			Else<InventorySourceType.freeStock>))]
		[InventorySourceType.List()]
		public string InventorySource { get; set; }

		#endregion

		#region CostLayerType

		public abstract class costLayerType : Data.BQL.BqlString.Field<costLayerType> { }

		/// <inheritdoc cref="INCostCenter.CostLayerType"/>
		[PXDBString(BqlField = typeof(INCostCenter.costLayerType))]
		[CostLayerType.List]
		public string CostLayerType
		{
			get;
			set;
		}

		#endregion

	}
}

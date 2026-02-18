using PX.Data;
using PX.Objects.IN;
using PX.Data.BQL.Fluent;
using PX.Objects.PM;

namespace PX.Objects.AM
{
	public class ProdMaintBaseProjectExt<TGraph> : PXGraphExtension<ProdMaintBase<TGraph>>
		where TGraph : ProdMaintBase<TGraph>, new()
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();

		#region AMProdMatl CacheAttaches
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXUnboundDefault(typeof(SearchFor<AMProdItem.updateProject>.In<SelectFrom<AMProdItem>
		.Where<AMProdItem.orderType.IsEqual<AMProdItem.orderType.FromCurrent>
			.And<AMProdItem.prodOrdID.IsEqual<AMProdItem.prodOrdID.FromCurrent>>>>))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.updateProject> e) { }

		[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(AMProdItem.taskID), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Task", Visible = true, Enabled = false)]
		[BaseProjectTask(typeof(AMProdMatl.projectID))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.taskID> e) { }
		#endregion

		#region AMProdItem
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(Search<PMTask.taskID, Where<PMTask.projectID, Equal<Current<AMProdItem.projectID>>,
			And<PMTask.isDefault, Equal<True>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXFormula(typeof(Default<AMProdItem.projectID>))]
		protected virtual void _(Events.CacheAttached<AMProdItem.taskID> e) { }
		#endregion

		#region AMVendorShipLine
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Default<AMVendorShipLine.prodOrdID>))]
		[PXUnboundDefault(typeof(SearchFor<AMProdItem.updateProject>.In<SelectFrom<AMProdItem>
		  .Where<AMProdItem.orderType.IsEqual<AMVendorShipLine.orderType.FromCurrent>
		  .And<AMProdItem.prodOrdID.IsEqual<AMVendorShipLine.prodOrdID.FromCurrent>>>>))]
		protected virtual void _(Events.CacheAttached<AMVendorShipLine.updateProject> e) { } 
		#endregion
	}

	/// <summary>
	/// Project accounting extension for VendorShipments
	/// </summary>
	public class VendorShipmentEntryProjectExt : PXGraphExtension<VendorShipmentEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();

		#region AMVendorShipLine
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Default<AMVendorShipLine.prodOrdID>))]
		[PXUnboundDefault(typeof(SearchFor<AMProdItem.updateProject>.In<SelectFrom<AMProdItem>
		  .Where<AMProdItem.orderType.IsEqual<AMVendorShipLine.orderType.FromCurrent>
		  .And<AMProdItem.prodOrdID.IsEqual<AMVendorShipLine.prodOrdID.FromCurrent>>>>))]
		protected virtual void _(Events.CacheAttached<AMVendorShipLine.updateProject> e) { } 
		#endregion
	}
}

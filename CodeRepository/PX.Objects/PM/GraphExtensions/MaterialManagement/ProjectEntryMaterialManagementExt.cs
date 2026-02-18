using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;

namespace PX.Objects.PM.GraphExtensions
{
	public class ProjectEntryMaterialManagementExt : PXGraphExtension<ProjectEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();

		public virtual void _(Events.FieldVerifying<PMProject.accountingMode> e)
		{
			ValidateAccountingModeChange(e.OldValue as string, e.NewValue as string);
		}

		protected virtual void ValidateAccountingModeChange(string oldValue, string newValue)
		{
			// Track by Qty/Track by Qty and Cost -> Track by Location
			if (oldValue != ProjectAccountingModes.Linked && newValue == ProjectAccountingModes.Linked)
			{
				if (!HasNoQtyOnHand() || !HasNoNonClosedInventoryDocuments())
					RaiseError(Messages.ProjectAccountingModeCantBeChangedDueToNonClosedINDocsOrItemWithSpecificCostOnHand);
			}
			// Track by Location -> Track by Qty/Track by Qty and Cost
			else if (oldValue == ProjectAccountingModes.Linked && newValue != ProjectAccountingModes.Linked)
			{
				if (!HasNoNonClosedInventoryDocuments() || !HasNoLinkedInventoryLocations())
					RaiseError(Messages.ProjectAccountingModeCantBeChangedDueToNonClosedINDocsOrLinkedLocations);
			}
			// Track by Qty -> Track by Qty and Cost
			else if (oldValue == ProjectAccountingModes.Valuated && newValue == ProjectAccountingModes.ProjectSpecific)
			{
				if (!HasNoQtyOnHand() || !HasNoNonClosedInventoryDocuments())
					RaiseError(Messages.ProjectAccountingModeCantBeChangedDueToNonClosedINDocsOrItemsOnHand);
			}
			// Track by Qty and Cost -> Track by Qty
			else if (oldValue == ProjectAccountingModes.ProjectSpecific && newValue == ProjectAccountingModes.Valuated)
			{
				if (!HasNoNonClosedInventoryDocuments())
					RaiseError(Messages.ProjectAccountingModeCantBeChangedDueToNonClosedINDocs);
			}
		}

		protected virtual bool HasNoQtyOnHand()
		{
			INSiteStatusByCostCenter costCenterStatus = SelectFrom<INSiteStatusByCostCenter>
				.InnerJoin<INCostCenter>.On<INSiteStatusByCostCenter.costCenterID.IsEqual<INCostCenter.costCenterID>>
				.Where<INCostCenter.projectID.IsEqual<PMProject.contractID.FromCurrent>>
				.AggregateTo<
					GroupBy<INCostCenter.projectID>,
					Sum<INSiteStatusByCostCenter.qtyOnHand>>					
				.View.Select(Base);

			return costCenterStatus == null || costCenterStatus.QtyOnHand == decimal.Zero;
		}

		protected virtual bool HasNoNonClosedInventoryDocuments()
		{
			INPIHeader notCompletedPIHeader = SelectFrom<INPIHeader>
				.Where<INPIHeader.status.IsNotIn<INPIHdrStatus.completed, INPIHdrStatus.cancelled>>
				.View.SelectWindowed(Base, 0, 1);

			if (notCompletedPIHeader != null)
				return false;

			INTran notReleasedINTran = SelectFrom<INTran>
				.Where<INTran.projectID.IsEqual<PMProject.contractID.FromCurrent>
				.And<INTran.released.IsNotEqual<True>>>
				.View.SelectWindowed(Base, 0, 1);

			if (notReleasedINTran != null)
				return false;

			SOOrder notCompletedSOOrder = SelectFrom<SOOrder>
				.InnerJoin<SOLine>.On<SOLine.FK.Order>
				.Where<SOLine.projectID.IsEqual<PMProject.contractID.FromCurrent>
					.And<SOOrder.status.IsNotIn<SOOrderStatus.completed, SOOrderStatus.cancelled>>>
				.View.SelectWindowed(Base, 0, 1);

			if (notCompletedSOOrder != null)
				return false;

			POOrder notCompletedPOOrder = SelectFrom<POOrder>
				.InnerJoin<POLine>.On<POLine.FK.Order>
				.Where<POLine.projectID.IsEqual<PMProject.contractID.FromCurrent>
					.And<POOrder.status.IsNotIn<POOrderStatus.closed, POOrderStatus.completed, POOrderStatus.cancelled>>>
				.View.SelectWindowed(Base, 0, 1);

			if (notCompletedPOOrder != null)
				return false;

			SOShipment notCompletedSOShipment = SelectFrom<SOShipment>
				.InnerJoin<SOShipLine>.On<SOShipLine.FK.Shipment>
				.Where<SOShipLine.projectID.IsEqual<PMProject.contractID.FromCurrent>
					.And<SOShipment.status.IsNotIn<SOShipmentStatus.completed, SOShipmentStatus.cancelled>>>
				.View.SelectWindowed(Base, 0, 1);

			if (notCompletedSOShipment != null)
				return false;

			POReceipt notCompletedPOReceipt = SelectFrom<POReceipt>
				.InnerJoin<POReceiptLine>.On<POReceiptLine.FK.Receipt>
				.Where<POReceiptLine.projectID.IsEqual<PMProject.contractID.FromCurrent>
					.And<POReceipt.status.IsNotIn<POReceiptStatus.released, POReceiptStatus.canceled>>>
				.View.SelectWindowed(Base, 0, 1);

			if (notCompletedPOReceipt != null)
				return false;

			return true;
		}

		protected virtual bool HasNoLinkedInventoryLocations()
		{
			INLocation projectLocation = SelectFrom<INLocation>
				.Where<INLocation.projectID.IsEqual<PMProject.contractID.FromCurrent>>
				.View.SelectWindowed(Base, 0, 1);

			return projectLocation == null;
		}

		protected virtual void RaiseError(string message)
		{
			var cache = Base.Project.Cache;
			var exception = new PXSetPropertyException<PMProject.accountingMode>(message, PXErrorLevel.Error);

			if (!cache.RaiseExceptionHandling<PMProject.accountingMode>(
				cache.Current,
				false,
				exception))
				throw exception;
		}
	}
}

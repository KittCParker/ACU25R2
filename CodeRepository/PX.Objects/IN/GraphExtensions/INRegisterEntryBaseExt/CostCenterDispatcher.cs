using System;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.IN.Attributes;
using PX.Objects.PM;

namespace PX.Objects.IN.GraphExtensions.INRegisterEntryBaseExt
{
	public class CostCenterDispatcher : CostCenterDispatcher<INRegisterEntryBase, INTran, INTran.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>()
				|| PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<INTran.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<INTran.toCostCenterID> e) { }


		protected override void SubscribeToFieldsDependOn()
		{
			base.SubscribeToFieldsDependOn();

			Base.FieldUpdated.AddHandler(typeof(INTran), typeof(INTran.inventorySource).Name, FieldDependOnUpdated);

			foreach (Type field in Base.FindAllImplementations<IINTranCostCenterSupport>()
				.SelectMany(ext => ext.GetDestinationFieldsDependOn())
				.Append(typeof(INTran.toInventorySource)))
			{
				if (!typeof(IBqlField).IsAssignableFrom(field) || BqlCommand.GetItemType(field) != typeof(INTran))
				{
					throw new PXArgumentException();
				}
				Base.FieldUpdated.AddHandler(typeof(INTran), field.Name, FieldDestinationDependOnUpdated);
			}
		}

		private IINTranCostCenterSupport GetCostCenterSupportByINTran(INTran tran)
		{
			return Base.FindAllImplementations<IINTranCostCenterSupport>()
				.OrderBy(e => e.SortOrder)
				.FirstOrDefault(e => e.IsSupported(tran));
		}

		private IINTranCostCenterSupport GetCostCenterSupportByInventorySource(string inventorySource)
		{
			return Base.FindAllImplementations<IINTranCostCenterSupport>()
				.SingleOrDefault(e => e.IsSupported(inventorySource));
		}

		public void SetInventorySource(INTran tran)
		{
			var ext = GetCostCenterSupportByINTran(tran);
			if (ext == null) return;

			tran.InventorySource ??= ext.GetInventorySource(tran);
			tran.ToInventorySource ??= ext.GetDestinationInventorySource(tran);
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.inventorySource> e)
		{
			if (e.Row == null || e.NewValue == null) return;

			var oldInventorySource = (string)e.OldValue;
			var newInventorySource = (string)e.NewValue;
			if (oldInventorySource == newInventorySource) return;

			var ext = GetCostCenterSupportByInventorySource(oldInventorySource);
			ext?.OnInventorySourceChanged(e.Row, newInventorySource, e.ExternalCall);
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.toInventorySource> e)
		{
			if (e.Row == null || e.NewValue == null) return;

			var oldInventorySource = (string)e.OldValue;
			var newInventorySource = (string)e.NewValue;
			if (oldInventorySource == newInventorySource) return;

			var ext = GetCostCenterSupportByInventorySource(oldInventorySource);
			ext?.OnDestinationInventorySourceChanged(e.Row, newInventorySource, e.ExternalCall);
		}

		protected virtual void _(Events.RowPersisting<INTran> e)
		{
			if (e.Operation.Command().IsIn(PXDBOperation.Insert, PXDBOperation.Update))
			{
				var srcExt = GetCostCenterSupportByInventorySource(e.Row.InventorySource);
				if (srcExt == null && e.Row.InventorySource != InventorySourceType.FreeStock)
				{
					throw new InvalidOperationException($"Needed graph extension for Inventory Source = '{e.Row.InventorySource}' was not found.");
				}
				srcExt?.ValidateForPersisting(e.Row);

				var destExt = GetCostCenterSupportByInventorySource(e.Row.ToInventorySource);
				if (destExt == null && e.Row.ToInventorySource != InventorySourceType.FreeStock)
				{
					throw new InvalidOperationException($"Needed graph extension for Inventory Source = '{e.Row.ToInventorySource}' was not found.");
				}
				destExt?.ValidateDestinationForPersisting(e.Row);
			}
		}

		protected override void FieldDependOnUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = (INTran)e.Row;
			var costCenterSupport = GetCostCenterSupportByInventorySource(row.InventorySource);

			var isSpecificCostCenter = costCenterSupport?.IsSpecificCostCenter(row) == true;
			var newCostCenter = isSpecificCostCenter ? costCenterSupport.GetCostCenter(row) : null;
			int newCostCenterID = newCostCenter?.CostCenterID ?? CostCenter.FreeStock;

			if (row.CostCenterID != newCostCenterID)
			{
				cache.SetValueExt<INTran.costCenterID>(row, newCostCenterID);
			}

			var costLayerType = newCostCenter?.CostLayerType ?? CostLayerType.Normal;
			if (row.CostLayerType != costLayerType)
			{
				cache.SetValueExt<INTran.costLayerType>(row, costLayerType);
			}
		}

		protected virtual void FieldDestinationDependOnUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			var row = (INTran)e.Row;
			var costCenterSupport = GetCostCenterSupportByInventorySource(row.ToInventorySource);

			var isSpecificCostCenter = costCenterSupport?.IsDestinationSpecificCostCenter(row) == true;
			var newCostCenter = isSpecificCostCenter ? costCenterSupport.GetDestinationCostCenter(row) : null;
			int newCostCenterID = newCostCenter?.CostCenterID ?? CostCenter.FreeStock;

			if (row.ToCostCenterID != newCostCenterID)
			{
				cache.SetValueExt<INTran.toCostCenterID>(row, newCostCenterID);
			}

			var costLayerType = newCostCenter?.CostLayerType ?? CostLayerType.Normal;
			if (row.ToCostLayerType != costLayerType)
			{
				cache.SetValueExt<INTran.toCostLayerType>(row, costLayerType);
			}
		}
	}
}

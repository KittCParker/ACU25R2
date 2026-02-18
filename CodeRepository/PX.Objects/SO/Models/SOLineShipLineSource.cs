using System;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.SO.Interfaces;

namespace PX.Objects.SO.Models
{
	public class SOLineShipLineSource : IShipLineSource
	{
		private readonly SOShipmentPlan _plan;
		private readonly SOLineSplit _linesplit;
		private readonly SOLine _line;

		public SOLineShipLineSource(PXResult<SOShipmentPlan, SOLineSplit, SOLine, InventoryItem, INLotSerClass, INSite> details) : this(details, details, details, details, details, details)
		{
		}

		public SOLineShipLineSource(SOShipmentPlan plan, SOLineSplit lineSplit, SOLine line, InventoryItem inventoryItem, INLotSerClass lotSerClass, INSite site)
		{
			_plan = plan;
			_linesplit = lineSplit;
			_line = line;

			INLotSerClass = lotSerClass;
			InventoryItem = inventoryItem;
			INSite = site;
		}

		public decimal? PlanQty
		{
			get => _plan.PlanQty;
			set => _plan.PlanQty = value;
		}

		public long? PlanID => _plan.PlanID;

		public string PlanType => _plan.PlanType;

		public string LotSerialNbr => _plan.LotSerialNbr;

		public bool Selected => _plan.Selected ?? false;

		public string NewPlanType => _linesplit.PlanType;

		public bool RequireAllocationUnallocated => _plan.RequireAllocation == true && _linesplit.LineType != SOLineType.NonInventory && _linesplit.Operation != SOOperation.Receipt && _plan.InclQtySOShipping != 1 && _plan.InclQtySOShipped != 1;

		public bool RequireINItemPlanUpdate => _plan.PlanType != _linesplit.PlanType && _linesplit.POCreate != true && _linesplit.IsAllocated != true;

		public INLotSerClass INLotSerClass { get; }

		public InventoryItem InventoryItem { get; }

		public INSite INSite { get; }

		public DateTime? ExpireDate => _linesplit.ExpireDate;

		public object FilesAndNotesSource => _line;

		public decimal? MinRequiredBaseShippedQty => _plan.PlanQty * _line.CompleteQtyMin / 100m;

		public string ShippingRule => _line.ShipComplete;

		public bool? IsStockItem =>_line.IsStockItem;

		public int? InventoryID => _line.InventoryID;

		public int? SubItemID => _line.SubItemID;

		public int? SiteID => _line.SiteID;

		public int? CostCenterID => _line.CostCenterID;

		public string TranDesc => _line.TranDesc;

		public int? ProjectID => _line.ProjectID;

		public int? TaskID => _line.TaskID;

		public int? CostCodeID => _line.CostCodeID;

		public string UOM => _linesplit.UOM;

		public object Clone()
		{
			return new SOLineShipLineSource(PXCache<SOShipmentPlan>.CreateCopy(_plan), _linesplit, _line, InventoryItem, INLotSerClass, INSite);
		}

		public SOLine SOLine => _line;
		public SOLineSplit SOLineSplit => _linesplit;

		public int? LineNbr => _line.LineNbr;
	}
}

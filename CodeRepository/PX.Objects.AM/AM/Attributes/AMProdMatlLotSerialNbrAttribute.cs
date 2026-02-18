using System;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Production Material lot/serial number attribute
    /// </summary>
    public class AMProdMatlLotSerialNbrAttribute : INLotSerialNbrAttribute
    {
		[Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
        public AMProdMatlLotSerialNbrAttribute(Type InventoryType, Type SubItemType, Type LocationType) : base(InventoryType, SubItemType, LocationType, typeof(CostCenter.freeStock))
        {
        }

        public AMProdMatlLotSerialNbrAttribute(Type InventoryType, Type SubItemType, Type LocationType, Type CostCenterType, bool hasCostCenter = false) : base(InventoryType, SubItemType, LocationType, CostCenterType)
        {
        }

		[Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
        public AMProdMatlLotSerialNbrAttribute(Type InventoryType, Type SubItemType, Type LocationType, Type ParentLotSerialNbrType) : base(InventoryType, SubItemType, LocationType, ParentLotSerialNbrType, typeof(CostCenter.freeStock))
        {
        }

        public AMProdMatlLotSerialNbrAttribute(Type InventoryType, Type SubItemType, Type LocationType, Type ParentLotSerialNbrType, Type CostCenterType) : base(InventoryType, SubItemType, LocationType, ParentLotSerialNbrType, CostCenterType)
        {
        }

        public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
        {
            AMProdMatlSplit split = e.Row as AMProdMatlSplit;

            if (split != null)
            {
                bool isAllocated = split.IsAllocated == true;

                PXResult<InventoryItem, INLotSerClass> item = this.ReadInventoryItem(sender, ((ILSMaster)e.Row).InventoryID);
                ((PXUIFieldAttribute)_Attributes[_UIAttrIndex]).Enabled = isAllocated;
            }
        }
    }
}


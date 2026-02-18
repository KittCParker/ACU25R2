using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Attributes
{
    public class AMMoveLotSerialNbrAttribute : AMLotSerialNbrAttribute
    {
        [Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
        public AMMoveLotSerialNbrAttribute(Type OrderTypeType, Type ProdOrderType, Type InventoryType, Type SubItemType, Type LocationType) : base(InventoryType, SubItemType, LocationType, typeof(CostCenter.freeStock), false)
        {

            BuildCommand(OrderTypeType, ProdOrderType, typeof(CostCenter.freeStock));
		}

        public AMMoveLotSerialNbrAttribute(Type OrderTypeType, Type ProdOrderType, Type InventoryType, Type SubItemType, Type LocationType, Type CostCenterType) : base(InventoryType, SubItemType, LocationType, CostCenterType, false)
		{
			BuildCommand(OrderTypeType, ProdOrderType, CostCenterType);
		}

		protected virtual void BuildCommand(Type OrderTypeType, Type ProdOrderType, Type CostCenterType)
		{
            Type selType = typeof(Search2<,,>);
            Type field = typeof(INLotSerialStatusByCostCenter.lotSerialNbr);
            Type join = typeof(InnerJoin<AMProdItem, On<INLotSerialStatusByCostCenter.inventoryID, Equal<AMProdItem.inventoryID>>,
				LeftJoin<AMProdItemSplit, On<AMProdItem.orderType, Equal<AMProdItemSplit.orderType>,
                And<AMProdItem.prodOrdID, Equal<AMProdItemSplit.prodOrdID>
                ,And<Sub<AMProdItemSplit.qty, AMProdItemSplit.qtyComplete>, Greater<decimal0>
                ,And<AMProdItemSplit.lotSerialNbr, Equal<INLotSerialStatusByCostCenter.lotSerialNbr>>
				>
                >>>>);
            //Type where = BqlCommand.Compose(typeof(Where<,,>), typeof(AMProdItem.orderType), typeof(Equal<>), typeof(Optional<>), OrderTypeType
            //    ,typeof(And<,,>), typeof(AMProdItem.prodOrdID), typeof(Equal<>), typeof(Optional<>), ProdOrderType
            //    , typeof(And2<Where<AMProdItem.preassignLotSerial, Equal<boolFalse>>, Or<AMProdItemSplit.lotSerialNbr, IsNotNull>>)
            //    );
            Type where = BqlCommand.Compose(typeof(Where<,,>), typeof(AMProdItem.orderType), typeof(Equal<>), typeof(Optional<>), OrderTypeType
            , typeof(And<,,>), typeof(AMProdItem.prodOrdID), typeof(Equal<>), typeof(Optional<>), ProdOrderType
            , typeof(And<,,>), typeof(INLotSerialStatusByCostCenter.costCenterID), typeof(Equal<>), typeof(Optional<>), CostCenterType
            , typeof(And<Where2<Where<AMProdItem.preassignLotSerial, Equal<boolFalse>>, Or<AMProdItemSplit.lotSerialNbr, IsNotNull>>>)
            );

            var SearchType = BqlCommand.Compose(selType, field, join, where);

            PXSelectorAttribute attr = new PXSelectorAttribute(SearchType,
                                                    typeof(INLotSerialStatusByCostCenter.inventoryID),
                                                     typeof(INLotSerialStatusByCostCenter.lotSerialNbr),
                                                     typeof(INLotSerialStatusByCostCenter.siteID),
                                                     typeof(INLotSerialStatusByCostCenter.locationID),
                                                     typeof(INLotSerialStatusByCostCenter.qtyOnHand),
                                                     typeof(INLotSerialStatusByCostCenter.qtyAvail),
                                                     typeof(INLotSerialStatusByCostCenter.expireDate));
            _Attributes.Add(attr);
            _SelAttrIndex = _Attributes.Count - 1;
        }
    }
}

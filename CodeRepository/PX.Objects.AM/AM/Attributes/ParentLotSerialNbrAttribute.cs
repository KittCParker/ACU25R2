using PX.Common;
using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Attributes
{
    [PXDBString(INLotSerialStatusByCostCenter.lotSerialNbr.Length, IsUnicode =true, InputMask ="")]
    [PXUIField(DisplayName = "Parent Lot/Serial Nbr.", FieldClass ="LotSerial")]
    [PXDefault("")]
    public class ParentLotSerialNbrAttribute : PXEntityAttribute//, IPXFieldVerifyingSubscriber
    {
        public ParentLotSerialNbrAttribute(Type ProdOrderType, Type ProdOrdIDType) : base()
        {
            var prodOrderType = BqlCommand.GetItemType(ProdOrderType);
            if (!typeof(ILSMaster).IsAssignableFrom(prodOrderType))
            {
                throw new PXArgumentException(nameof(itemType), IN.Messages.TypeMustImplementInterface, prodOrderType.GetLongName(), typeof(ILSMaster).GetLongName());
            }

            Type SearchType = BqlCommand.Compose(
                typeof(Search<,>),
                typeof(AMProdItemSplit.lotSerialNbr),
                typeof(Where<,,>),
                typeof(AMProdItemSplit.orderType),
                typeof(Equal<>),
                typeof(Optional<>),
                ProdOrderType,
                typeof(And<,>),
                typeof(AMProdItemSplit.prodOrdID),
                typeof(Equal<>),
                typeof(Optional<>),
                ProdOrdIDType
                );

            {
                PXSelectorAttribute attr = new PXSelectorAttribute(SearchType,
                                                                     typeof(AMProdItemSplit.lotSerialNbr),
                                                                     typeof(AMProdItemSplit.qty),
                                                                     typeof(AMProdItemSplit.qtyComplete),
                                                                     typeof(AMProdItemSplit.qtyScrapped),
                                                                     typeof(AMProdItemSplit.qtyRemaining));
                _Attributes.Add(attr);
                _SelAttrIndex = _Attributes.Count - 1;
            }
        }
    }
}

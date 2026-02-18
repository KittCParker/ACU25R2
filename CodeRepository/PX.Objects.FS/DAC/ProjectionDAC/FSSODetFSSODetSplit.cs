using PX.Data;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using CRLocation = PX.Objects.CR.Standalone.Location;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.FS
{
    [Serializable]
    [PXProjection(typeof(Select2<FSSODet,
                    LeftJoin<FSSODetSplit,
                        On<FSSODetSplit.srvOrdType, Equal<FSSODet.srvOrdType>,
                            And<FSSODetSplit.refNbr, Equal<FSSODet.refNbr>,
                            And<FSSODetSplit.lineNbr, Equal<FSSODet.lineNbr>>>>>>))]
    public class FSSODetFSSODetSplit : PXBqlTable, IBqlTable
    {
        #region Keys
        public class PK : PrimaryKeyOf<FSSODetFSSODetSplit>.By<srvOrdType, refNbr, lineNbr>
        {
            public static FSSODetFSSODetSplit Find(PXGraph graph, string srvOrdType, string refNbr, int? lineNbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, srvOrdType, refNbr, lineNbr, options);
        }

        public static class FK
        {
            public class ServiceOrderType : FSSrvOrdType.PK.ForeignKeyOf<FSSODetFSSODetSplit>.By<srvOrdType> { }
            public class ServiceOrder : FSServiceOrder.PK.ForeignKeyOf<FSSODetFSSODetSplit>.By<srvOrdType, refNbr> { }
            public class ServiceOrderLine : FSSODet.PK.ForeignKeyOf<FSSODetFSSODetSplit>.By<srvOrdType, refNbr, lineNbr> { }
            public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<FSSODetFSSODetSplit>.By<inventoryID> { }
            public class ItemPlan : INItemPlan.PK.ForeignKeyOf<FSSODetFSSODetSplit>.By<planID> { }
        }
        #endregion

        #region SrvOrdType
        public abstract class srvOrdType : PX.Data.BQL.BqlString.Field<srvOrdType> { }

        [PXDBString(4, IsKey = true, IsFixed = true, BqlField = typeof(FSSODet.srvOrdType))]
        [PXUIField(DisplayName = "Service Order Type")]
        public virtual string SrvOrdType { get; set; }
        #endregion
        #region RefNbr
        public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

        [PXDBString(15, IsKey = true, IsUnicode = true, InputMask = "", BqlField = typeof(FSSODet.refNbr))]
        [PXUIField(DisplayName = "Service Order Nbr.")]
        public virtual string RefNbr { get; set; }
        #endregion
        #region LineNbr
        public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

        [PXDBInt(IsKey = true, BqlField = typeof(FSSODet.lineNbr))]
        [PXUIField(DisplayName = "Line Nbr.")]
        public virtual int? LineNbr { get; set; }
		#endregion
		#region SplitLineNbr
		public abstract class splitLineNbr : PX.Data.BQL.BqlLong.Field<splitLineNbr> { }

		/// <exclude/>
		[PXDBInt(IsKey = true, BqlField = typeof(FSSODetSplit.splitLineNbr))]
		[PXUIField(DisplayName = "Allocation ID")]
		public virtual Int32? SplitLineNbr { get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

        [PXDBInt(BqlField = typeof(FSSODetSplit.inventoryID))]
        [PXUIField(DisplayName = "Inventory ID")]
        public virtual int? InventoryID { get; set; }
        #endregion
        #region PlanID
        public abstract class planID : PX.Data.BQL.BqlLong.Field<planID> { }

        [PXDBLong(IsImmutable = true, BqlField = typeof(FSSODetSplit.planID))]
        [PXUIField(DisplayName = "Plan ID")]
        public virtual Int64? PlanID { get; set; }
		#endregion
		#region POType
		public abstract class pOType : PX.Data.BQL.BqlString.Field<pOType> { }

		/// <exclude/>
		[PXDBString(2, IsFixed = true, BqlField = typeof(FSSODetSplit.pOType))]
		[PXUIField(DisplayName = "PO Type", Enabled = false)]
		public virtual String POType { get; set; }
		#endregion
		#region PONbr
		public abstract class pONbr : PX.Data.BQL.BqlString.Field<pONbr> { }

		/// <exclude/>
		[PXDBString(15, IsUnicode = true, BqlField = typeof(FSSODetSplit.pONbr))]
		[PXDBDefault(typeof(POOrder.orderNbr), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "PO Nbr.", Enabled = false)]
		public virtual String PONbr { get; set; }
		#endregion
		#region POLineNbr
		public abstract class pOLineNbr : PX.Data.BQL.BqlInt.Field<pOLineNbr> { }

		/// <exclude/>
		[PXDBInt(BqlField = typeof(FSSODetSplit.pOLineNbr))]
		[PXUIField(DisplayName = "PO Line Nbr.")]
		public virtual Int32? POLineNbr { get; set; }
		#endregion
		#region UnitPrice
		public abstract class unitPrice : PX.Data.BQL.BqlDecimal.Field<unitPrice> { }

        [PXDBPriceCost(BqlField = typeof(FSSODet.unitPrice))]
        [PXUIField(DisplayName = "Base Unit Price")]
        public virtual Decimal? UnitPrice { get; set; }
        #endregion
        #region UOM
        public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

        [PXDBString(BqlField = typeof(FSSODet.uOM))]
        [PXUIField(DisplayName = "UOM")]
        public virtual string UOM { get; set; }
        #endregion
    }

}

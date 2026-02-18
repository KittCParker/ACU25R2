using System;
using PX.Data;

namespace PX.Objects.IN
{
    [PXProjection(typeof(
		Select5<INLocationStatusInTransit,
        InnerJoin<INTransitLine, On<INTransitLine.costSiteID, Equal<INLocationStatusInTransit.locationID>>>,
		Aggregate<
			GroupBy<INTransitLine.transferNbr,
			GroupBy<INTransitLine.transferLineNbr,
			Sum<INLocationStatusInTransit.qtyOnHand,
			Sum<INLocationStatusInTransit.qtyInTransit,
			Sum<INLocationStatusInTransit.qtyInTransitToSO>>>>>>>),
		Persistent = false)]
    public partial class INTransitLineStatus : PXBqlTable, PX.Data.IBqlTable
    {
        #region InventoryID
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
        protected Int32? _InventoryID;

        /// <inheritdoc cref="INLocationStatusByCostCenter.InventoryID"/>
        [StockItem(BqlField = typeof(INLocationStatusInTransit.inventoryID))]
        [PXDefault()]
        public virtual Int32? InventoryID
        {
            get
            {
                return this._InventoryID;
            }
            set
            {
                this._InventoryID = value;
            }
        }
        #endregion
        #region SiteID
        public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
        protected Int32? _SiteID;

        /// <inheritdoc cref="INLocationStatusByCostCenter.SiteID"/>
        [Site(BqlField = typeof(INLocationStatusInTransit.siteID))]
        [PXDefault()]
        public virtual Int32? SiteID
        {
            get
            {
                return this._SiteID;
            }
            set
            {
                this._SiteID = value;
            }
        }
        #endregion
        #region CostSiteID
        public abstract class costSiteID : PX.Data.BQL.BqlInt.Field<costSiteID> { }
        protected Int32? _CostSiteID;

        /// <inheritdoc cref="INTransitLine.CostSiteID"/>
        [PXDBInt(BqlField = typeof(INTransitLine.costSiteID))]
        public virtual Int32? CostSiteID
        {
            get
            {
                return this._CostSiteID;
            }
            set
            {
                this._CostSiteID = value;
            }
        }
        #endregion

        #region FromSiteID
        public abstract class fromSiteID : PX.Data.BQL.BqlInt.Field<fromSiteID> { }
        protected Int32? _FromSiteID;

        /// <inheritdoc cref="INTransitLine.SiteID"/>
        [IN.Site(DisplayName = "From Warehouse ID", DescriptionField = typeof(INSite.descr), BqlField = typeof(INTransitLine.siteID))]
        public virtual Int32? FromSiteID
        {
            get
            {
                return this._FromSiteID;
            }
            set
            {
                this._FromSiteID = value;
            }
        }
        #endregion
        #region ToSiteID
        public abstract class toSiteID : PX.Data.BQL.BqlInt.Field<toSiteID> { }
        protected Int32? _ToSiteID;

        /// <inheritdoc cref="INTransitLine.ToSiteID"/>
        [IN.ToSite(DisplayName = "To Warehouse ID", DescriptionField = typeof(INSite.descr), BqlField = typeof(INTransitLine.toSiteID))]
        public virtual Int32? ToSiteID
        {
            get
            {
                return this._ToSiteID;
            }
            set
            {
                this._ToSiteID = value;
            }
        }
        #endregion

        #region OrigModule
        public abstract class origModule : PX.Data.BQL.BqlString.Field<origModule>
		{
            public const string PI = "PI";

            public class List : PXStringListAttribute
            {
				public List() : base(
					new[]
                {
						Pair(GL.BatchModule.SO, GL.Messages.ModuleSO),
						Pair(GL.BatchModule.PO, GL.Messages.ModulePO),
						Pair(GL.BatchModule.IN, GL.Messages.ModuleIN),
						Pair(PI, Messages.ModulePI),
						Pair(GL.BatchModule.AP, GL.Messages.ModuleAP),
					}) {}
            }
        }
        protected String _OrigModule;

        /// <inheritdoc cref="INTransitLine.OrigModule"/>
        [PXDBString(2, IsFixed = true, BqlField = typeof(INTransitLine.origModule))]
        [PXDefault(GL.BatchModule.IN)]
        [PXUIField(DisplayName = "Source", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        [origModule.List]
        public virtual String OrigModule
        {
            get
            {
                return this._OrigModule;
            }
            set
            {
                this._OrigModule = value;
            }
        }
        #endregion

        #region ToLocationID
        public abstract class toLocationID : PX.Data.BQL.BqlInt.Field<toLocationID> { }
        protected Int32? _ToLocationID;

        /// <inheritdoc cref="INTransitLine.ToLocationID"/>
        [IN.Location(typeof(toSiteID), DisplayName = "To Location ID", BqlField = typeof(INTransitLine.toLocationID))]
        public virtual Int32? ToLocationID
        {
            get
            {
                return this._ToLocationID;
            }
            set
            {
                this._ToLocationID = value;
            }
        }
        #endregion

        #region NoteID
        public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
        protected Guid? _NoteID;

        /// <inheritdoc cref="INTransitLine.NoteID"/>
        [PXNote(BqlField = typeof(INTransitLine.noteID))]
        public virtual Guid? NoteID
        {
            get
            {
                return this._NoteID;
            }
            set
            {
                this._NoteID = value;
            }
        }
        #endregion

        #region RefNoteID
        public abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
        protected Guid? _RefNoteID;

        /// <inheritdoc cref="INTransitLine.RefNoteID"/>
        [PXDBGuid(BqlField = typeof(INTransitLine.refNoteID))]
        public virtual Guid? RefNoteID
        {
            get
            {
                return this._RefNoteID;
            }
            set
            {
                this._RefNoteID = value;
            }
        }
        #endregion

        #region TransferNbr
        public abstract class transferNbr : PX.Data.BQL.BqlString.Field<transferNbr> { }
        protected String _TransferNbr;

        /// <inheritdoc cref="INTransitLine.TransferNbr"/>
        [PXDBString(15, IsUnicode = true, BqlField = typeof(INTransitLine.transferNbr), IsKey = true)]
        public virtual String TransferNbr
        {
            get
            {
                return this._TransferNbr;
            }
            set
            {
                this._TransferNbr = value;
            }
        }
        #endregion
        #region TransferLineNbr
        public abstract class transferLineNbr : PX.Data.BQL.BqlInt.Field<transferLineNbr> { }
        protected Int32? _TransferLineNbr;

        /// <inheritdoc cref="INTransitLine.TransferLineNbr"/>
        [PXDBInt(BqlField = typeof(INTransitLine.transferLineNbr), IsKey = true)]
        public virtual Int32? TransferLineNbr
        {
            get
            {
                return this._TransferLineNbr;
            }
            set
            {
                this._TransferLineNbr = value;
            }
        }
        #endregion

        #region SOOrderType
        public abstract class sOOrderType : PX.Data.BQL.BqlString.Field<sOOrderType> { }
        protected String _SOOrderType;

        /// <inheritdoc cref="INTransitLine.SOOrderType"/>
        [PXDBString(2, IsFixed = true, BqlField = typeof(INTransitLine.sOOrderType))]
        public virtual String SOOrderType
        {
            get
            {
                return this._SOOrderType;
            }
            set
            {
                this._SOOrderType = value;
            }
        }
        #endregion
        #region SOOrderNbr
        public abstract class sOOrderNbr : PX.Data.BQL.BqlString.Field<sOOrderNbr> { }
        protected String _SOOrderNbr;

        /// <inheritdoc cref="INTransitLine.SOOrderNbr"/>
        [PXDBString(15, InputMask = "", IsUnicode = true, BqlField = typeof(INTransitLine.sOOrderNbr))]
        public virtual String SOOrderNbr
        {
            get
            {
                return this._SOOrderNbr;
            }
            set
            {
                this._SOOrderNbr = value;
            }
        }
        #endregion

        #region SOOrderLineNbr
        public abstract class sOOrderLineNbr : PX.Data.BQL.BqlInt.Field<sOOrderLineNbr> { }
        protected Int32? _SOOrderLineNbr;

        /// <inheritdoc cref="INTransitLine.SOOrderLineNbr"/>
        [PXDBInt(BqlField = typeof(INTransitLine.sOOrderLineNbr))]
        public virtual Int32? SOOrderLineNbr
        {
            get
            {
                return this._SOOrderLineNbr;
            }
            set
            {
                this._SOOrderLineNbr = value;
            }
        }
        #endregion

        #region SOShipmentType
        public abstract class sOShipmentType : PX.Data.BQL.BqlString.Field<sOShipmentType> { }
        protected String _SOShipmentType;

        /// <inheritdoc cref="INTransitLine.SOShipmentType"/>
        [PXDBString(1, IsFixed = true, BqlField = typeof(INTransitLine.sOShipmentType))]
        public virtual String SOShipmentType
        {
            get
            {
                return this._SOShipmentType;
            }
            set
            {
                this._SOShipmentType = value;
            }
        }
        #endregion
        #region SOShipmentNbr
        public abstract class sOShipmentNbr : PX.Data.BQL.BqlString.Field<sOShipmentNbr> { }
        protected String _SOShipmentNbr;

        /// <inheritdoc cref="INTransitLine.SOShipmentNbr"/>
        [PXDBString(15, InputMask = "", IsUnicode = true, BqlField = typeof(INTransitLine.sOShipmentNbr))]
        public virtual String SOShipmentNbr
        {
            get
            {
                return this._SOShipmentNbr;
            }
            set
            {
                this._SOShipmentNbr = value;
            }
        }
        #endregion

        #region SOShipmentLineNbr
        public abstract class sOShipmentLineNbr : PX.Data.BQL.BqlInt.Field<sOShipmentLineNbr> { }
        protected Int32? _SOShipmentLineNbr;

        /// <inheritdoc cref="INTransitLine.SOShipmentLineNbr"/>
        [PXDBInt(BqlField = typeof(INTransitLine.sOShipmentLineNbr))]
        public virtual Int32? SOShipmentLineNbr
        {
            get
            {
                return this._SOShipmentLineNbr;
            }
            set
            {
                this._SOShipmentLineNbr = value;
            }
        }
        #endregion

        #region QtyOnHand
        public abstract class qtyOnHand : PX.Data.BQL.BqlDecimal.Field<qtyOnHand> { }
        protected Decimal? _QtyOnHand;

        /// <inheritdoc cref="INLocationStatusByCostCenter.QtyOnHand"/>
        [PXDBQuantity(BqlField = typeof(INLocationStatusInTransit.qtyOnHand))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Qty. On Hand")]
        public virtual Decimal? QtyOnHand
        {
            get
            {
                return this._QtyOnHand;
            }
            set
            {
                this._QtyOnHand = value;
            }
        }
        #endregion
       
        #region QtyInTransit
        public abstract class qtyInTransit : PX.Data.BQL.BqlDecimal.Field<qtyInTransit> { }
        protected Decimal? _QtyInTransit;

        /// <inheritdoc cref="INLocationStatusByCostCenter.QtyInTransit"/>
        [PXDBQuantity(BqlField = typeof(INLocationStatusInTransit.qtyInTransit))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        public virtual Decimal? QtyInTransit
        {
            get
            {
                return this._QtyInTransit;
            }
            set
            {
                this._QtyInTransit = value;
            }
        }
        #endregion
        #region QtyInTransitToSO
        public abstract class qtyInTransitToSO : PX.Data.BQL.BqlDecimal.Field<qtyInTransitToSO> { }
        protected Decimal? _QtyInTransitToSO;

        /// <inheritdoc cref="INLocationStatusByCostCenter.QtyInTransitToSO"/>
        [PXDBQuantity(BqlField = typeof(INLocationStatusInTransit.qtyInTransitToSO))]
        [PXDefault(TypeCode.Decimal, "0.0")]
        public virtual Decimal? QtyInTransitToSO
        {
            get
            {
                return this._QtyInTransitToSO;
            }
            set
            {
                this._QtyInTransitToSO = value;
            }
        }
        #endregion

        #region TranDate
        public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

        /// <inheritdoc cref="INTransitLine.TranDate"/>
        [PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
        [PXDBDate(BqlField = typeof (INTransitLine.tranDate))]
        public virtual DateTime? TranDate
        {
            get;
            set;
        }
        #endregion 
    }
}

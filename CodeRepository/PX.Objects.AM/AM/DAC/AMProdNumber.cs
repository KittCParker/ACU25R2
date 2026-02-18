using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AM.Attributes;

namespace PX.Objects.AM
{
	/// <summary>
    /// Optional Manufacturing production data for use in child suffix numbering.
    /// </summary>
    [PXCacheName("Production Number")]
	[Serializable]
    public class AMProdNumber : PXBqlTable, IBqlTable, IProdOrder
    {
        #region Keys
        public class PK : PrimaryKeyOf<AMProdNumber>.By<orderType, prodOrdID>
        {
            public static AMProdNumber Find(PXGraph graph, string orderType, string prodOrdID, PKFindOptions options = PKFindOptions.None)
                => FindBy(graph, orderType, prodOrdID, options);
        }
 
        public static class FK
        {
            public class OrderType : AMOrderType.PK.ForeignKeyOf<AMProdItem>.By<orderType> { }
            public class ProdItem : AMProdItem.PK.ForeignKeyOf<AMProdItem>.By<orderType, prodOrdID> { }
        }
        #endregion
 
        #region OrderType
		/// <inheritdoc cref="AMProdItem.orderType"/>
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
 
		/// <inheritdoc cref="AMProdItem.OrderType"/>
        [AMOrderTypeField(IsKey = true, Enabled = false)]
        [PXDBDefault(typeof(AMProdItem.orderType))]
        public virtual String OrderType { get; set; }
        #endregion
        #region ProdOrdID
		/// <inheritdoc cref="AMProdItem.prodOrdID"/>
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
   
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
        [ProductionNbr(IsKey = true, Enabled = false)]
        [PXDBDefault(typeof(AMProdItem.prodOrdID))]
        [PXParent(typeof(Select<AMProdItem,
            Where<AMProdItem.prodOrdID, Equal<Current<AMProdNumber.prodOrdID>>,
                And<AMProdItem.orderType, Equal<Current<AMProdNumber.orderType>>>>>))]
        public virtual String ProdOrdID { get; set; }
        #endregion
        #region ChildOrderCntr
		/// <inheritdoc cref="ChildOrderCntr"/>
        public abstract class childOrderCntr : PX.Data.BQL.BqlInt.Field<childOrderCntr> { }

		/// <summary>
        /// Counter for child orders linked to this production order.
		/// </summary>
        [PXDBInt]
        [PXDefault(0)]
        public virtual Int32? ChildOrderCntr { get; set; }
        #endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		protected Byte[] _tstamp;
		[PXDBTimestamp]
		public virtual Byte[] tstamp
		{
			get
			{
				return this._tstamp;
			}
			set
			{
				this._tstamp = value;
			}
		}
		#endregion
        #region CreatedByID

        public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

        protected Guid? _CreatedByID;
        [PXDBCreatedByID]
        public virtual Guid? CreatedByID
        {
            get
            {
                return this._CreatedByID;
            }
            set
            {
                this._CreatedByID = value;
            }
        }
        #endregion
        #region CreatedByScreenID

        public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

        protected String _CreatedByScreenID;
        [PXDBCreatedByScreenID]
        public virtual String CreatedByScreenID
        {
            get
            {
                return this._CreatedByScreenID;
            }
            set
            {
                this._CreatedByScreenID = value;
            }
        }
        #endregion
        #region CreatedDateTime

        public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

        protected DateTime? _CreatedDateTime;
        [PXDBCreatedDateTime]
        public virtual DateTime? CreatedDateTime
        {
            get
            {
                return this._CreatedDateTime;
            }
            set
            {
                this._CreatedDateTime = value;
            }
        }
        #endregion
        #region LastModifiedByID

        public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

        protected Guid? _LastModifiedByID;
        [PXDBLastModifiedByID]
        public virtual Guid? LastModifiedByID
        {
            get
            {
                return this._LastModifiedByID;
            }
            set
            {
                this._LastModifiedByID = value;
            }
        }
        #endregion
        #region LastModifiedByScreenID

        public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

        protected String _LastModifiedByScreenID;
        [PXDBLastModifiedByScreenID]
        public virtual String LastModifiedByScreenID
        {
            get
            {
                return this._LastModifiedByScreenID;
            }
            set
            {
                this._LastModifiedByScreenID = value;
            }
        }
        #endregion
        #region LastModifiedDateTime

        public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

        protected DateTime? _LastModifiedDateTime;
        [PXDBLastModifiedDateTime]
        public virtual DateTime? LastModifiedDateTime
        {
            get
            {
                return this._LastModifiedDateTime;
            }
            set
            {
                this._LastModifiedDateTime = value;
            }
        }
        #endregion
    }
}

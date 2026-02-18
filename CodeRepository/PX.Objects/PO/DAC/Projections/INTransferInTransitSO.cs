using System;
using PX.Data;

namespace PX.Objects.PO
{
	[PXProjection(typeof(Select4<INTransitLineStatusSO,
	  Where<INTransitLineStatusSO.qtyOnHand, Greater<Zero>>,
	  Aggregate<GroupBy<INTransitLineStatusSO.sOShipmentNbr,
		GroupBy<INTransitLineStatusSO.sOOrderType,
		  GroupBy<INTransitLineStatusSO.sOOrderNbr,
			GroupBy<INTransitLineStatusSO.fromSiteID,
			  GroupBy<INTransitLineStatusSO.toSiteID,
				GroupBy<INTransitLineStatusSO.origModule>>>>>>>>))]
	[Serializable]
	[PXHidden]
	public partial class INTransferInTransitSO : PXBqlTable, IBqlTable
	{
		#region SOShipmentNbr
		public abstract class sOShipmentNbr : PX.Data.BQL.BqlString.Field<sOShipmentNbr>
		{
		}
		protected String _SOShipmentNbr;
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INTransitLineStatusSO.sOShipmentNbr))]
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

		#region SOOrderType
		public abstract class sOOrderType : PX.Data.BQL.BqlString.Field<sOOrderType>
		{
		}
		protected String _SOOrderType;
		[PXDBString(2, IsKey = true, BqlField = typeof(INTransitLineStatusSO.sOOrderType))]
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
		public abstract class sOOrderNbr : PX.Data.BQL.BqlString.Field<sOOrderNbr>
		{
		}
		protected String _SOOrderNbr;
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INTransitLineStatusSO.sOOrderNbr))]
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

		#region RefNoteID
		public abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID>
		{
		}
		protected Guid? _RefNoteID;
		[PXNote(BqlField = typeof(INTransitLineStatusSO.refNoteID))]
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

		#region FromSiteID
		public abstract class fromSiteID : PX.Data.BQL.BqlInt.Field<fromSiteID> { }
		[IN.Site(DisplayName = "From Warehouse", DescriptionField = typeof(IN.INSite.descr), BqlField = typeof(INTransitLineStatusSO.fromSiteID))]
		public virtual int? FromSiteID
		{
			get;
			set;
		}
		#endregion

		#region ToSiteID
		public abstract class toSiteID : PX.Data.BQL.BqlInt.Field<toSiteID> { }
		[IN.ToSite(DisplayName = "To Warehouse", DescriptionField = typeof(IN.INSite.descr), BqlField = typeof(INTransitLineStatusSO.toSiteID))]
		public virtual int? ToSiteID
		{
			get;
			set;
		}
		#endregion

		#region OrigModule
		public abstract class origModule : PX.Data.BQL.BqlString.Field<origModule> { }
		[PXDBString(2, IsFixed = true, BqlField = typeof(INTransitLineStatusSO.origModule))]
		public virtual string OrigModule
		{
			get;
			set;
		}
		#endregion

		#region TranDate
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }
		/// <summary>
		/// The date of the transaction.
		/// </summary>
		[PXDBDate(BqlField = typeof(INTransitLineStatusSO.tranDate))]
		[PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? TranDate { get; set; }
		#endregion
	}
}

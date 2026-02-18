using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.PO;
using System;

namespace PX.Objects.PM
{
	/// <exclude/>
	[PXCacheName(AR.Messages.ARTran)]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<ARTran>
		.AggregateTo<
			GroupBy<ARTran.tranType>,
			GroupBy<ARTran.refNbr>,
			GroupBy<ARTran.projectID>,
			Sum<ARTran.curyTranAmt>,
			Sum<ARTran.curyTranBal>>))]
	public class ProjectARTran : PXBqlTable, IBqlTable
	{
		#region TranType
		public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

		[PXDBString(3, IsKey = true, IsFixed = true, BqlField = typeof(ARTran.tranType))]
		[PXUIField(DisplayName = "Tran. Type", Enabled = false)]
		public virtual string TranType
		{
			get;
			set;
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(ARTran.refNbr))]
		[PXUIField(DisplayName = "Reference Nbr.", Enabled = false)]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(ARTran.projectID))]
		[PXUIField(DisplayName = "Project", Enabled = false)]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD), ValidateValue = false)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region CuryTranAmt
		public abstract class curyTranAmt : PX.Data.BQL.BqlDecimal.Field<curyTranAmt> { }

		[PXDBDecimal(BqlField = typeof(ARTran.curyTranAmt))]
		[PXUIField(DisplayName = "Total Amount", Enabled = false)]
		public virtual Decimal? CuryTranAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryTranBal
		public abstract class curyTranBal : PX.Data.BQL.BqlDecimal.Field<curyTranBal> { }

		[PXDBDecimal(BqlField = typeof(ARTran.curyTranBal))]
		[PXUIField(DisplayName = "Balance", Enabled = false)]
		public virtual Decimal? CuryTranBal
		{
			get;
			set;
		}
		#endregion
	}

	/// <exclude/>
	[PXCacheName(AP.Messages.APTran)]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<APTran>
		.AggregateTo<
			GroupBy<APTran.tranType>,
			GroupBy<APTran.refNbr>,
			GroupBy<APTran.projectID>,
			Sum<APTran.curyTranAmt>,
			Sum<APTran.curyTranBal>>))]
	public class ProjectAPTran : PXBqlTable, IBqlTable
	{
		#region TranType
		public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

		[PXDBString(3, IsKey = true, IsFixed = true, BqlField = typeof(APTran.tranType))]
		[PXUIField(DisplayName = "Tran. Type", Enabled = false)]
		public virtual string TranType
		{
			get;
			set;
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(APTran.refNbr))]
		[PXUIField(DisplayName = "Reference Nbr.", Enabled = false)]
		public virtual string RefNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(APTran.projectID))]
		[PXUIField(DisplayName = "Project", Enabled = false)]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD), ValidateValue = false)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region CuryTranAmt
		public abstract class curyTranAmt : PX.Data.BQL.BqlDecimal.Field<curyTranAmt> { }

		[PXDBDecimal(BqlField = typeof(APTran.curyTranAmt))]
		[PXUIField(DisplayName = "Total Amount", Enabled = false)]
		public virtual Decimal? CuryTranAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryTranBal
		public abstract class curyTranBal : PX.Data.BQL.BqlDecimal.Field<curyTranBal> { }

		[PXDBDecimal(BqlField = typeof(APTran.curyTranBal))]
		[PXUIField(DisplayName = "Balance", Enabled = false)]
		public virtual Decimal? CuryTranBal
		{
			get;
			set;
		}
		#endregion
	}

	/// <exclude/>
	[PXHidden]
	[Serializable]
	[PXProjection(typeof(
		SelectFrom<POLine>
		.AggregateTo<
			GroupBy<POLine.orderType>,
			GroupBy<POLine.orderNbr>,
			GroupBy<POLine.projectID>,
			Sum<POLine.curyLineAmt>>))]
	public class ProjectPOLine : PXBqlTable, IBqlTable
	{
		#region OrderType
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		[PXDBString(2, IsKey = true, IsFixed = true, BqlField = typeof(POLine.orderType))]
		[PXUIField(DisplayName = "Order Type", Enabled = false)]
		public virtual string OrderType
		{
			get;
			set;
		}

		#endregion
		#region OrderNbr
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(POLine.orderNbr))]
		[PXUIField(DisplayName = "Order Nbr.", Enabled = false)]
		public virtual string OrderNbr
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(POLine.projectID))]
		[PXUIField(DisplayName = "Project", Enabled = false)]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD), ValidateValue = false)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region CuryLineAmt
		public abstract class curyLineAmt : PX.Data.BQL.BqlDecimal.Field<curyLineAmt> { }

		[PXDBDecimal(BqlField = typeof(POLine.curyLineAmt))]
		[PXUIField(DisplayName = "Ext. Cost", Enabled = false)]
		public virtual decimal? CuryLineAmt
		{
			get;
			set;
		}
		#endregion
	}
}

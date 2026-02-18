using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	[Serializable()]
	public partial class AddSOFilter : PXBqlTable, IBqlTable
	{
		#region Operation
		public abstract class operation : PX.Data.BQL.BqlString.Field<operation> { }
		protected String _Operation;
		[PXDBString(1, IsFixed = true, InputMask = ">a")]
		[PXUIField(DisplayName = "Operation")]
		[PXDefault(SOOperation.Issue, typeof(SOShipment.operation))]
		[SOOperation.List]
		public virtual String Operation
		{
			get
			{
				return this._Operation;
			}
			set
			{
				this._Operation = value;
			}
		}
		#endregion
		#region OrderType
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		protected String _OrderType;
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXSelector(typeof(Search2<SOOrderType.orderType,
			InnerJoin<SOOrderTypeOperation, On<SOOrderTypeOperation.FK.OrderType>>,
			Where<SOOrderType.active, Equal<True>, And<SOOrderType.requireShipping, Equal<True>, And<SOOrderTypeOperation.active, Equal<True>,
				And<SOOrderTypeOperation.operation, Equal<Current<AddSOFilter.operation>>,
				And<Where<SOOrderTypeOperation.iNDocType, Equal<INTranType.transfer>, And<Current<SOShipment.shipmentType>, Equal<SOShipmentType.transfer>,
				Or<SOOrderTypeOperation.iNDocType, NotEqual<INTranType.transfer>, And<Current<SOShipment.shipmentType>, Equal<SOShipmentType.issue>>>>>>>>>>>))]
		[PXRestrictor(typeof(Where<Current<SOShipment.createARDoc>, IsNull,
			Or<Current<SOShipment.createARDoc>, Equal<IIf<Where<SOOrderType.aRDocType, Equal<ARDocType.noUpdate>>, False, True>>>>),
			Messages.OrderTypeCantSelectBecauseARDocType, typeof(SOOrderType.orderType))]
		[PXDefault(typeof(Search2<SOOrderType.orderType,
			InnerJoin<SOOrderTypeOperation, On<SOOrderTypeOperation.FK.OrderType>,
			LeftJoin<SOSetup, On<SOSetup.defaultOrderType, Equal<SOOrderType.orderType>>>>,
			Where<SOOrderType.active, Equal<True>, And<SOOrderType.requireShipping, Equal<True>, And<SOOrderTypeOperation.active, Equal<True>,
				And<SOOrderTypeOperation.operation, Equal<Current<AddSOFilter.operation>>,
				And2<Where<SOOrderTypeOperation.iNDocType, Equal<INTranType.transfer>, And<Current<SOShipment.shipmentType>, Equal<SOShipmentType.transfer>,
					Or<SOOrderTypeOperation.iNDocType, NotEqual<INTranType.transfer>, And<Current<SOShipment.shipmentType>, Equal<SOShipmentType.issue>>>>>,
				And<Where<Current<SOShipment.createARDoc>, IsNull,
					Or<Current<SOShipment.createARDoc>, Equal<IIf<Where<SOOrderType.aRDocType, Equal<ARDocType.noUpdate>>, False, True>>>>>>>>>>,
			OrderBy<Desc<SOSetup.defaultOrderType, Asc<SOOrderType.orderType>>>>))]
		[PXUIField(DisplayName = "Order Type")]
		[PXFormula(typeof(Default<AddSOFilter.operation>))]
		public virtual String OrderType
		{
			get
			{
				return this._OrderType;
			}
			set
			{
				this._OrderType = value;
			}
		}
		#endregion
		#region OrderNbr
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		protected String _OrderNbr;
		[PXDBString(15, IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "Order Nbr.")]
		[PXDefault]
		[SO.RefNbr(typeof(Search<SOOrder.orderNbr,
			Where<SOOrder.orderType, Equal<Current<AddSOFilter.orderType>>,
			And<SOOrder.customerID, Equal<Current<SOShipment.customerID>>,
			And2<Where<SOOrder.customerLocationID, Equal<Current<SOShipment.customerLocationID>>, Or<Current<SOShipment.orderCntr>, Equal<int0>>>,
			And<SOOrder.cancelled, Equal<False>,
			And<SOOrder.completed, Equal<False>,
			And<SOOrder.hold, Equal<False>,
			And<SOOrder.creditHold, Equal<False>,
			And<SOOrder.approved, Equal<True>>>>>>>>>>), Filterable = true)]
		[PXFormula(typeof(Default<AddSOFilter.orderType>))]
		public virtual String OrderNbr
		{
			get
			{
				return this._OrderNbr;
			}
			set
			{
				this._OrderNbr = value;
			}
		}
		#endregion

		#region OrderLineNbr
		/// <exclude/>
		public abstract class orderLineNbr : PX.Data.BQL.BqlInt.Field<orderLineNbr> { }
		/// <exclude/>
		[PXDBInt()]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false)]
		public virtual Int32? OrderLineNbr
		{
			get;
			set;
		}
		#endregion

		#region FreightAmountSource
		public abstract class freightAmountSource : PX.Data.BQL.BqlString.Field<freightAmountSource> { }
		[PXDBString(1, IsFixed = true)]
		[FreightAmountSource]
		[PXFormula(typeof(Selector<AddSOFilter.orderNbr, SOOrder.freightAmountSource>))]
		public virtual string FreightAmountSource
		{
			get;
			set;
		}
		#endregion
		#region AddAllLines
		public abstract class addAllLines : PX.Data.BQL.BqlBool.Field<addAllLines> { }
		protected Boolean? _AddAllLines;
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual Boolean? AddAllLines
		{
			get
			{
				return this._AddAllLines;
			}
			set
			{
				this._AddAllLines = value;
			}
		}
		#endregion
	}
}

using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.SO;
using System;

namespace PX.Objects.CR.Extensions.CRCreateReturnOrder
{
	[Serializable]
	[PXHidden]
	public class CreateReturnOrderFilter : PXBqlTable, IBqlTable
	{
		#region OrderType
		public abstract class orderType : BqlString.Field<orderType> { }

		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXDefault(typeof(Search<SOSetup.defaultReturnOrderType>))]
		[PXSelector(typeof(Search<SOOrderType.orderType>), DescriptionField = typeof(SOOrderType.descr))]
		[PXRestrictor(typeof(Where<SOOrderType.active, Equal<boolTrue>>), Messages.OrderTypeIsNotActive, typeof(SOOrderType.descr))]
		[PXRestrictor(typeof(Where<SOOrderType.behavior.IsEqual<SOBehavior.rM>>), Messages.OrderTypeOfWrongType)]
		[PXUIField(DisplayName = "Return Order Type")]
		public virtual string OrderType { get; set; }
		#endregion

		#region OrderNbr
		public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }

		[PXString(15, IsUnicode = true, InputMask = "")]
		[PXUnboundDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[PXUIField(DisplayName = "Order Nbr.", TabOrder = 1)]
		public virtual String OrderNbr { get; set; }

		#endregion
	}
}

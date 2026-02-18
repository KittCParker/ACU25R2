using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using System;

namespace PX.Objects.SO
{
	/// <exclude/>
	[PXCacheName(Messages.SOSetupCrossSellExcludedOrderTypes, PXDacType.Config)]
	public class SOSetupCrossSellExcludedOrderType : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SOSetupCrossSellExcludedOrderType>.By<orderType>
		{
			public static SOSetupCrossSellExcludedOrderType Find(PXGraph graph, string orderType, PKFindOptions options = PKFindOptions.None) => FindBy(graph, orderType, options);
		}

		public static class FK
		{
			public class OrderType : SOOrderType.PK.ForeignKeyOf<SOSetupCrossSellExcludedOrderType>.By<orderType> { }

		}
		#endregion

		#region OrderType
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		[PXDBString(2, IsKey = true, IsFixed = true, InputMask = ">aa")]
		[PXUIField(DisplayName = "Order Type", Visibility = PXUIVisibility.SelectorVisible)]
		[PXDefault]
		[PXSelector(typeof(Search<SOOrderType.orderType, Where<SOOrderType.aRDocType, In3<ARDocType.invoiceOrCreditMemo, ARDocType.cashSaleOrReturn, ARDocType.invoice, ARDocType.cashSale>>>))]
		public virtual String OrderType { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID()]
		public virtual String CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
	}
}


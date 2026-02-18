using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using static PX.Objects.SO.SOOrderStatus;

namespace PX.Objects.Portals.SP.DAC
{
	/// <summary>
	/// SOOrder entity for portals
	/// </summary>
	[PXCacheName(SPMessages.SOOrder)]
	[PXPrimaryGraph(typeof(SPOrderMaint))]
	public sealed class SPSOOrder : SOOrder, IPXSelectable
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region Selected
		public abstract new class selected : BqlBool.Field<selected> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXParent(typeof(Select<SPDocumentsFilter>), UseCurrent = true)]
		[PXUnboundFormula(typeof(Switch<Case<Where<selected, Equal<True>>, SOOrder.curyUnpaidBalance>, decimal0>), typeof(SumCalc<SPDocumentsFilter.selectedTotal>))]
		[PXUnboundFormula(typeof(Switch<Case<Where<selected, Equal<True>>, decimal1>, decimal0>), typeof(SumCalc<SPDocumentsFilter.documentsSelected>))]
		[PXUIField(DisplayName = "Selected")]
		[PXUIEnabled(typeof(Where<SOOrder.status.IsNotIn<
			SOOrderStatus.completed,
			SOOrderStatus.cancelled,
			SOOrderStatus.pendingProcessing,
			SOOrderStatus.voided,
			SOOrderStatus.expired,
			SOOrderStatus.pendingApproval
			>
			.And<SOOrder.cancelled.IsNotEqual<True>>
			.And<SOOrder.rejected.IsNotEqual<True>>
			.And<SOOrder.completed.IsNotEqual<True>
			.And<SOOrder.unpaidBalance.IsGreater<decimal0>>>>))]
		public override bool? Selected
		{
			get;
			set;
		}
		#endregion

		#region OrderType
		public abstract new class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		/// <inheritdoc cref="OrderType"/>
		[PXDBString(2, IsKey = true, IsFixed = true, InputMask = ">aa")]
		[PXDefault(SOOrderTypeConstants.SalesOrder, typeof(SOSetup.defaultOrderType))]
		[PXUIField(DisplayName = "Order Type", Visibility = PXUIVisibility.SelectorVisible)]
		[PX.Data.EP.PXFieldDescription]
		public override string OrderType { get; set; }
		#endregion

		#region OrderNbr
		public abstract new class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		/// <inheritdoc cref="OrderNbr"/>
		[PXDBString(15, IsKey = true, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = "Ref.Number", Visible = true, IsReadOnly = true)]
		public override string OrderNbr { get; set; }
		#endregion

		public abstract new class orderDate : PX.Data.BQL.BqlDateTime.Field<orderDate> { }
		public abstract new class curyOrderTotal : PX.Data.BQL.BqlDecimal.Field<curyOrderTotal> { }
		public abstract new class curyUnpaidBalance : PX.Data.BQL.BqlDecimal.Field<curyUnpaidBalance> { }
		public abstract new class curyUnbilledOrderTotal : PX.Data.BQL.BqlDecimal.Field<curyUnbilledOrderTotal> { }
		public abstract new class curyOpenOrderTotal : PX.Data.BQL.BqlDecimal.Field<curyOpenOrderTotal> { }
		public abstract new class curyPaidAmt : Data.BQL.BqlDecimal.Field<curyPaidAmt> { }
		public abstract new class shipDate : PX.Data.BQL.BqlDateTime.Field<shipDate> { }
		public abstract new class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
		public abstract new class customerLocationID : PX.Data.BQL.BqlInt.Field<customerLocationID> { }
		public abstract new class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }
		public abstract new class status : PX.Data.BQL.BqlString.Field<status> { }
		public abstract new class behavior : PX.Data.BQL.BqlString.Field<behavior> { }
		public abstract new class cancelled : PX.Data.BQL.BqlBool.Field<cancelled> { }
		public abstract new class completed : PX.Data.BQL.BqlBool.Field<completed> { }
		public abstract new class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		public abstract new class unpaidBalance : PX.Data.BQL.BqlDecimal.Field<unpaidBalance> { }
		public abstract new class openOrderQty : PX.Data.BQL.BqlDecimal.Field<openOrderQty> { }
		public abstract new class unbilledOrderQty : PX.Data.BQL.BqlDecimal.Field<unbilledOrderQty> { }
	}
}

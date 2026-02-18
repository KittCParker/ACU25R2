using PX.Data;
using PX.Objects.AR;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
    public class MobileCreatePaymentExt : PXGraphExtension<CreatePaymentExt, SOOrderEntry>
    {
        #region Buttons

        public PXAction<SOOrder> mobileCreatePayment;
		[PXUIField(DisplayName = "Create Payment", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Update)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.AddNew, Tooltip = "Create Payment", DisplayOnMainToolbar = false, OnClosingPopup = PXSpecialButtonType.Cancel)]
		protected virtual void MobileCreatePayment()
		{
			if (Base.Document.Current != null)
			{
				Base1.CheckTermsInstallmentType();

				Base.Save.Press();

				PXGraph target;
				MobileCreatePaymentProc(Base.Document.Current, out target);

				throw new PXPopupRedirectException(target, "New Payment", true);
			}
		}

		public PXAction<SOOrder> mobileCreatePrepayment;
		[PXUIField(DisplayName = "Create Prepayment", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Update)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.AddNew, Tooltip = "Create Prepayment", DisplayOnMainToolbar = false, OnClosingPopup = PXSpecialButtonType.Cancel)]
		protected virtual void MobileCreatePrepayment()
		{
			if (Base.Document.Current != null)
			{
				Base1.CheckTermsInstallmentType();

				Base.Save.Press();

				PXGraph target;
				MobileCreatePaymentProc(Base.Document.Current, out target, ARPaymentType.Prepayment);

				throw new PXPopupRedirectException(target, "New Payment", true);
			}
		}

        #endregion // Buttons

        #region SOOrder events

		protected virtual void _(Events.RowSelected<SOOrder> eventArgs)
        {
			if (eventArgs.Row == null)
				return;

			var orderType = Base.soordertype.Current;
			bool paymentsEnabled = (orderType.CanHavePayments == true) && Base.IsAddingPaymentsAllowed(eventArgs.Row, Base.soordertype.Current);
			mobileCreatePayment.SetEnabled(paymentsEnabled && eventArgs.Cache.GetStatus(eventArgs.Row) != PXEntryStatus.Inserted);
			mobileCreatePrepayment.SetEnabled(paymentsEnabled && eventArgs.Cache.GetStatus(eventArgs.Row) != PXEntryStatus.Inserted);
		}

        #endregion // SOOrder events

        #region Methods

		public virtual void MobileCreatePaymentProc(SOOrder order, out PXGraph target, string paymentType = ARPaymentType.Payment)
		{
			ARPaymentEntry docgraph = PXGraph.CreateInstance<ARPaymentEntry>();
			target = docgraph;

			docgraph.Clear();
			ARPayment payment = new ARPayment()
			{
				DocType = paymentType,
			};
			docgraph.arsetup.Current.HoldEntry = false;

			AROpenPeriodAttribute.SetThrowErrorExternal<ARPayment.adjFinPeriodID>(docgraph.Document.Cache, true);
			payment = PXCache<ARPayment>.CreateCopy(docgraph.Document.Insert(payment));
			AROpenPeriodAttribute.SetThrowErrorExternal<ARPayment.adjFinPeriodID>(docgraph.Document.Cache, false);

			payment.CustomerID = order.CustomerID;
			payment.CustomerLocationID = order.CustomerLocationID;
			payment.PaymentMethodID = order.PaymentMethodID;
			payment.PMInstanceID = order.PMInstanceID;
			payment.CuryOrigDocAmt = 0m;
			payment.DocDesc = order.OrderDesc;
			payment.CashAccountID = order.CashAccountID;
			payment = docgraph.Document.Update(payment);

			MobileInsertSOAdjustments(order, docgraph, payment);

			if (payment.CuryOrigDocAmt == 0m)
			{
				payment.CuryOrigDocAmt = payment.CurySOApplAmt;
				payment = docgraph.Document.Update(payment);
			}
		}

		protected virtual void MobileInsertSOAdjustments(SOOrder order, ARPaymentEntry docgraph, ARPayment payment)
		{
			SOAdjust adj = new SOAdjust()
			{
				AdjdOrderType = order.OrderType,
				AdjdOrderNbr = order.OrderNbr
			};

			try
			{
				docgraph.GetOrdersToApplyTabExtension(true).SOAdjustments.Insert(adj);
			}
			catch (PXSetPropertyException)
			{
				payment.CuryOrigDocAmt = 0m;
			}
		}

		#endregion Methods
	}
}

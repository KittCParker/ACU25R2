using PX.Data;
using PX.Objects.CS;
using System;
using System.Collections;
using System.Linq;

namespace PX.Objects.PM
{
	/// <summary>
	/// This class implements graph extension to use common logic for change orders
	/// </summary>
	/// <typeparam name="TGraph">The entry <see cref="PX.Data.PXGraph" /> type.</typeparam>
	/// <typeparam name="TPrimary">The primary DAC (a <see cref="PX.Data.IBqlTable" /> type) of the <typeparam name="TGraph" />graph.</typeparam>
	public abstract class ChangeOrderExt<TGraph, TPrimary> : PXGraphExtension<TGraph>
	where TGraph : PXGraph
	where TPrimary : class, IBqlTable, new()
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeOrder>();
		}

		public abstract PXSelectBase<PMChangeOrder> ChangeOrder { get; }

		public abstract PMChangeOrder CurrentChangeOrder { get; }

		[PXCopyPasteHiddenView]
		public PXSelect<ReversingChangeOrder, Where<ReversingChangeOrder.origRefNbr, Equal<Optional<PMChangeOrder.refNbr>>>> ReversingChangeOrders;

		public PXSetup<PMSetup> Setup;

		public PXAction<TPrimary> viewChangeOrder;
		[PXUIField(DisplayName = PM.Messages.ViewChangeOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Enabled = true)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.Inquiry)]
		public virtual IEnumerable ViewChangeOrder(PXAdapter adapter)
		{
			if (CurrentChangeOrder != null && !string.IsNullOrEmpty(CurrentChangeOrder.RefNbr))
			{
				ProjectAccountingService.NavigateToChangeOrderScreen(CurrentChangeOrder.RefNbr, Messages.ViewChangeOrder);
			}

			return adapter.Get();
		}

		public PXAction<PMProject> viewOrigChangeOrder;
		[PXUIField(DisplayName = Messages.ViewChangeOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public virtual IEnumerable ViewOrigChangeOrder(PXAdapter adapter)
		{
			if (CurrentChangeOrder != null && !string.IsNullOrEmpty(CurrentChangeOrder.OrigRefNbr))
			{
				ProjectAccountingService.NavigateToChangeOrderScreen(CurrentChangeOrder.OrigRefNbr, Messages.ViewChangeOrder);
			}

			return adapter.Get();
		}

		public PXAction<PMChangeOrder> viewCurrentReversingChangeOrder;
		[PXUIField(DisplayName = Messages.ViewReversingChangeOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public virtual IEnumerable ViewCurrentReversingChangeOrder(PXAdapter adapter)
		{
			if (ReversingChangeOrders.Current != null && !string.IsNullOrEmpty(ReversingChangeOrders.Current.OrigRefNbr))
			{
				ProjectAccountingService.NavigateToChangeOrderScreen(ReversingChangeOrders.Current.RefNbr, Messages.ViewReversingChangeOrder);
			}

			return adapter.Get();
		}

		public PXAction<PMChangeOrder> viewReversingChangeOrders;
		[PXUIField(DisplayName = Messages.ViewReversingChangeOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public virtual IEnumerable ViewReversingChangeOrders(PXAdapter adapter)
		{
			if (CurrentChangeOrder == null)
				return adapter.Get();

			var reveresingOrderRefs = GetReversingOrderRefs(CurrentChangeOrder);

			if (reveresingOrderRefs.Length == 0)
				return adapter.Get();

			if (reveresingOrderRefs.Length == 1 && !string.IsNullOrEmpty(reveresingOrderRefs[0]))
			{
				ProjectAccountingService.NavigateToChangeOrderScreen(reveresingOrderRefs[0], Messages.ViewReversingChangeOrder);
			}
			else
			{
				ChangeOrder.Current = ChangeOrder.Select();
				ReversingChangeOrders.AskExt();
			}

			return adapter.Get();
		}

		protected virtual string[] GetReversingOrderRefs(PMChangeOrder changeOrder)
			=> ReversingChangeOrders
				.Select(changeOrder.RefNbr)
				.RowCast<ReversingChangeOrder>()
				.Select(x => x.RefNbr)
				.ToArray();

		protected virtual void _(Events.FieldSelecting<PMChangeOrder.reversingRefNbr> e)
		{
			if (!(e.Row is PMChangeOrder changeOrder))
				return;

			var reversingOrderRefs = GetReversingOrderRefs(changeOrder);

			e.ReturnValue = reversingOrderRefs.Length == 0 ? null : reversingOrderRefs.Length == 1 ? reversingOrderRefs[0] : "<LIST>";
		}

		public virtual bool ChangeOrderEnabled()
		{
			return ChangeOrderFeatureEnabled();
		}

		public virtual bool ChangeOrderVisible()
		{
			return ChangeOrderFeatureEnabled()
				&& !IsChangeOrderUserNumberingOn();
		}

		public virtual bool ChangeOrderFeatureEnabled()
		{
			return IsActive();
		}

		public bool IsChangeOrderUserNumberingOn()
		{
			if (string.IsNullOrWhiteSpace(Setup.Current?.ChangeOrderNumbering))
			{
				return false;
			}

			var numbering = Numbering.PK.Find(Base, Setup.Current?.ChangeOrderNumbering);

			return numbering?.UserNumbering ?? false;
		}
	}
}

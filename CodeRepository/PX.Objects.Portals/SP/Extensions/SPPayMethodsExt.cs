using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using static PX.Objects.AR.CustomerPaymentMethodMaint;

namespace PX.Objects.Portals.SP.Extensions;

#nullable disable

public abstract class SPPayMethodsExt<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
{
	[PXHidden]
	public PXSetup<SPPortal>
		.Where<SPPortal.portalID.IsEqual<AccessInfo.portalID.FromCurrent>> PortalSettings;

	[PXHidden]
	public class DeletePayMethodFilter : PXBqlTable, IBqlTable
	{
	}

	[PXFilterable]
	public SelectFrom<CustomerPaymentMethod>
		.Where<CustomerPaymentMethod.isActive.IsEqual<True>
			.And<CustomerPaymentMethod.availableOnPortals.IsEqual<True>
			.And<CustomerPaymentMethod.bAccountID.IsEqual<AccessInfo.bAccountID.FromCurrent>>>>
		.View.ReadOnly PaymentMethods;

	public PXFilter<DeletePayMethodFilter> DeletePayMethod = null!;

	#region Actions
	public PXAction<CustomerPaymentMethod> AddNewCard;

	[PXUIField(DisplayName = "Add New Card", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton(CommitChanges = false, ImageKey = PX.Web.UI.Sprite.Main.AddNew)]
	public virtual IEnumerable addNewCard(PXAdapter adapter)
	{
		var graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();

		var newPaymentMethod = new CustomerPaymentMethod()
		{
			BAccountID = Base.Accessinfo.BAccountID
		};

		newPaymentMethod = PXCache<CustomerPaymentMethod>.CreateCopy(graph.CustomerPaymentMethod.Insert(newPaymentMethod));

		newPaymentMethod.PaymentMethodID = PortalSettings.Current.CCPaymentMethodID;
		newPaymentMethod.CCProcessingCenterID = PortalSettings.Current.ProcessingCenterID;
		newPaymentMethod.IsActive = true;
		newPaymentMethod.AvailableOnPortals = true;
		newPaymentMethod.CashAccountID = PortalSettings.Current.CCCashAccountID;

		graph.CustomerPaymentMethod.Update(newPaymentMethod);

		PaymentProfileHostedForm extension = graph.GetExtension<PaymentProfileHostedForm>();

		try
		{
			extension.createCCPaymentMethodHF.Press();
		}
		catch (PXPluginRedirectException)
		{
			PaymentMethods.Cache.SetStatus(graph.CustomerPaymentMethod.Current, PXEntryStatus.Held);
			throw; // This is normal redirection flow to showing "Create New Card" dialog
		}

		return PaymentMethods.Select();
	}

	public PXAction<CustomerPaymentMethod> AddNewBankAccount;

	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void addNewBankAccount()
	{
	}

	public PXAction<CustomerPaymentMethod> SyncCCPaymentMethods;

	[PXUIField(DisplayName = "Sync", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton(DisplayOnMainToolbar = false)]
	public virtual IEnumerable syncCCPaymentMethods(PXAdapter adapter)
	{
		CustomerPaymentMethodMaint graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();

		var paymentMethod = PaymentMethods.Cache.Cached.RowCast<CustomerPaymentMethod>().FirstOrDefault(
			cpm => PaymentMethods.Cache.GetStatus(cpm) == PXEntryStatus.Held)
			?? throw new PXException(SPMessages.PaymentError);

		PaymentMethods.Cache.Remove(paymentMethod); // Removing temporary stored entry

		// Recreating the graph state
		var newPaymentMethod = new CustomerPaymentMethod
		{
			BAccountID = paymentMethod.BAccountID
		};

		// Do not remove Insert() call as underlying code breaks without it
		graph.CustomerPaymentMethod.Insert(newPaymentMethod);
		graph.CustomerPaymentMethod.Update(paymentMethod); // Running all internal handlers

		PaymentProfileHostedForm extension = graph.GetExtension<PaymentProfileHostedForm>();

		PXAdapter intAdapter = new PXAdapter(
			new PXView.Dummy(graph,
				graph.CustomerPaymentMethod.View.BqlSelect,
				new List<object> { graph.CustomerPaymentMethod.Cache.Current }))
		{
			ExternalCall = adapter.ExternalCall,
			CommandArguments = adapter.CommandArguments
		};

		foreach (object record in extension.syncCCPaymentMethods.Press(intAdapter))
		{
		}
		PaymentMethods.View.Clear();
		PaymentMethods.View.RequestRefresh();
		return adapter.Get();
	}

	public PXAction<CustomerPaymentMethod> DeletePayMenthod = null!;
	[PXButton(CommitChanges = false, ImageKey = PX.Web.UI.Sprite.Main.Remove)]
	[PXUIField(DisplayName = "Delete")]
	protected void deletePayMenthod()
	{
		DeletePayMethod.AskExt();
	}

	public PXAction<CustomerPaymentMethod> DeletePayMethodOK = null!;

	[PXUIField(DisplayName = "Delete", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update, Visible = false)]
	[PXButton]
	public void deletePayMethodOK()
	{
		var graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();
		CustomerPaymentMethod method = graph.CustomerPaymentMethod.Search<CustomerPaymentMethod.pMInstanceID>(
			PaymentMethods.Current.PMInstanceID,
			PaymentMethods.Current.BAccountID);
		if (method != null)
		{
			method.IsActive = false;
			graph.CustomerPaymentMethod.Update(method);
			graph.Persist();
			PaymentMethods.View.RequestRefresh();
		}
	}

	public PXAction<CustomerPaymentMethod> SetDefaultPayMethod = null!;

	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update, Visible = false)]
	[PXButton]
	public void setDefaultPayMethod()
	{
		CustomerPaymentMethodMaint graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();

		CustomerPaymentMethod prevDefault = SelectFrom<CustomerPaymentMethod>
			.Where<CustomerPaymentMethod.isActive.IsEqual<True>
			.And<CustomerPaymentMethod.availableOnPortals.IsEqual<True>
			.And<CustomerPaymentMethod.isPortalDefault.IsEqual<True>>>>
			.View.ReadOnly.SelectSingleBound(graph, null, null);
		if (prevDefault != null)
		{
			prevDefault.IsPortalDefault = false;
			graph.CustomerPaymentMethod.Update(prevDefault);
		}

		graph.CustomerPaymentMethod.Current = PaymentMethods.Current;
		graph.CustomerPaymentMethod.Current.IsPortalDefault = true;
		graph.CustomerPaymentMethod.Update(graph.CustomerPaymentMethod.Current);
		graph.Persist();

		PaymentMethods.View.RequestRefresh();
	}

	#endregion

	#region Events
	#endregion

	public void ShowActions(bool visible = true)
	{
		AddNewCard.SetVisible(visible);
		AddNewBankAccount.SetVisible(visible);
	}
}
#nullable restore


#nullable enable
using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Common;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Commerce.Objects;
using PX.Commerce.Amazon.DAC;
using Messages = PX.Commerce.Amazon.AmazonMessages;

namespace PX.Commerce.Amazon.Extension;

/// <summary>
/// The graph extension of <see cref="CABankTransactionsImport"/> to provide additional processing for bank transactions imported from Amazon.
/// </summary>
public class CABankTransactionsImportConnectorExtension : PXGraphExtension<CABankTransactionsImport>
{
	public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

	public PXAction<CABankTranHeader> lockStatement;

	/// <summary>
	/// Locks the current bank statement for manual matching, preventing further modifications to the transactions.
	/// </summary>
	/// <param name="adapter">The PXAdapter.</param>
	/// <returns>Returns the non-generic list of records that are being processed.</returns>
	[PXUIField(DisplayName = AmazonCaptions.DisableManualMatching, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual IEnumerable LockStatement(PXAdapter adapter)
	{
		Base.Save.Press();
		var headerRef = Base.Header.Current.RefNbr;
		PXLongOperation.StartOperation(Base, () =>
		{
			var graph = InitializeNewGraphInstance(headerRef);
			graph.GetExtension<CABankTransactionsImportConnectorExtension>().LockStatementProcess();
		});

		return adapter.Get();
	}

	public PXAction<CABankTranHeader> unlockStatement;

	/// <summary>
	/// Unlocks the current bank statement for manual matching, preventing further modifications to the transactions.
	/// </summary>
	/// <param name="adapter">The PXAdapter.</param>
	/// <returns>Returns the non-generic list of records that are being processed.</returns>
	[PXUIField(DisplayName = AmazonCaptions.AllowManualMatching, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable UnlockStatement(PXAdapter adapter)
	{
		if (Base.Header.Ask(PX.Objects.CA.Messages.ImportConfirmationTitle, Messages.CurrentBankStatementWillBeUnlockedForManualMatchingConfirmation, MessageButtons.YesNo) != WebDialogResult.Yes)
		{
			return adapter.Get();
		}

		Base.Save.Press();
		var headerRef = Base.Header.Current.RefNbr;
		PXLongOperation.StartOperation(Base, () =>
		{
			var graph = InitializeNewGraphInstance(headerRef);
			graph.GetExtension<CABankTransactionsImportConnectorExtension>().UnlockStatementProcess();
		});

		return adapter.Get();
	}

	private static CABankTransactionsImport InitializeNewGraphInstance(string headerRef)
	{
		CABankTransactionsImport graph = PXGraph.CreateInstance<CABankTransactionsImport>();

		CABankTranHeader header = SelectFrom<CABankTranHeader>
				.Where<CABankTranHeader.refNbr.IsEqual<@P.AsString>>.View.Select(graph, headerRef);

		graph.Header.Current = header;
		return graph;
	}

	/// <summary>
	/// Locks the current bank statement for manual matching, preventing further modifications to the transactions.
	/// </summary>
	public virtual void LockStatementProcess() => SetManualMatchingAllowed(false);

	/// <summary>
	/// Unlocks the current bank statement for manual matching, preventing further modifications to the transactions.
	/// </summary>
	public virtual void UnlockStatementProcess() => SetManualMatchingAllowed(true);

	/// <summary>
	/// Sets the manual matching allowed status for the bank transactions.
	/// </summary>
	/// <param name="allowManualMatching">The value that defines if the manual matching should be allowed or not.</param>
	protected virtual void SetManualMatchingAllowed(bool allowManualMatching)
	{
		string detailsStatus = GetCorrespondingDetailsStatus(allowManualMatching);
		bool isDataChanged = false;

		foreach (CABankTran transaction in SelectFrom<CABankTran>
							.Where<CABankTran.headerRefNbr.IsEqual<CABankTranHeader.refNbr.FromCurrent>
								.And<CABankTran.tranType.IsEqual<CABankTranHeader.tranType.FromCurrent>
								.And<CABankTran.allowedOperations.IsNotEqual<@P.AsString>>>>.View.Select(Base, detailsStatus))
		{
			transaction.AllowedOperations = detailsStatus;
			Base.Details.Update(transaction);
			isDataChanged = true;
		}

		CABankTranHeader header = Base.Header.Current;
		if (header.ManualMatchingAllowed != allowManualMatching)
		{
			header.ManualMatchingAllowed = allowManualMatching;
			header = Base.Header.Update(header);
			isDataChanged = true;
		}

		if (isDataChanged)
		{
			Base.Save.Press();
		}
	}

	/// <summary>
	/// Gets the corresponding details status based on whether manual matching is allowed or not.
	/// </summary>
	/// <param name="allowManualMatching">The value that defines if the manual matching should be allowed or not.</param>
	/// <returns>The bank transaction operations status.</returns>
	protected virtual string GetCorrespondingDetailsStatus(bool allowManualMatching)
	{
		if(allowManualMatching)
		{
			return CABankTranOperations.All;
		}
		else
		{
			return CABankTranOperations.AutoMatchPaymentsOnly;
		}
	}

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
	protected virtual void _(Events.CacheAttached<CABankTranConnectorExtension.isAutoMatchOnly> e) { }

	protected virtual void _(Events.RowSelected<CABankTranHeader> e)
	{
		if (e.Row?.CashAccountID == null)
		{
			return;
		}

		bool amazonExtensionsVisibility = GetAmazonExtensionsVisibility();
		bool enableUnlock = e.Row.ManualMatchingAllowed != true;
		bool isFinSuperviser = !string.IsNullOrEmpty(PredefinedRoles.FinancialSupervisor)
			&& PXContext.PXIdentity.User.IsInRole(PredefinedRoles.FinancialSupervisor);
		unlockStatement.SetVisible(amazonExtensionsVisibility && isFinSuperviser);
		unlockStatement.SetEnabled(enableUnlock);

		PXUIFieldAttribute.SetVisible<CABankTranHeader.manualMatchingAllowed>(e.Cache, e.Row, amazonExtensionsVisibility);
	}

	private bool GetAmazonExtensionsVisibility() => SelectFrom<BCPaymentMethods>
			.InnerJoin<BCBindingAmazon>
				.On<BCBindingAmazon.bindingID.IsEqual<BCPaymentMethods.bindingID>>
			.Where<BCPaymentMethods.cashAccountID.IsEqual<CABankTranHeader.cashAccountID.FromCurrent>
				.And<BCPaymentMethods.active.IsEqual<True>>>.View.Select(Base).Any();

	protected virtual void _(Events.RowSelected<CABankTran> e)
	{
		PXUIFieldAttribute.SetEnabled<CABankTranConnectorExtension.isAutoMatchOnly>(e.Cache, null, false);
	}
}

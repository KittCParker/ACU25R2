#nullable enable
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Commerce.Objects;

namespace PX.Commerce.Amazon.DAC;

/// <summary>
/// The cache-extension of <see cref="CABankTran"/> to provide additional field for the bank transactions header imported from Amazon.
/// </summary>
public sealed class CABankTranConnectorExtension : PXCacheExtension<CABankTran>
{
	public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

	#region IsAutoMatchOnly
	/// <inheritdoc cref="IsAutoMatchOnly"/>
	public abstract class isAutoMatchOnly : PX.Data.BQL.BqlBool.Field<isAutoMatchOnly> { }

	/// <summary>
	/// Specifies (if set to <c>true</c>) that the bank transaction is locked by the external system for manual matching
	/// and auto-matching with documents on Match to Invoices, Match to Expence Receipt and Create Document tabs.
	/// The value corresponds to the opposite value of the parent record field <see cref="CABankTranHeader.ManualMatchingAllowed"/>.
	/// </summary>
	[PXBool]
	[PXUIField(DisplayName = "Auto-Match Only", Enabled = false, Visible = true, Visibility = PXUIVisibility.SelectorVisible)]
	[PXFormula(typeof(Switch<Case<Where<CABankTran.allowedOperations, Equal<CABankTranOperations.autoMatchPaymentsOnly>>, True>, False>))]
	public bool? IsAutoMatchOnly
	{
		get;
		set;
	}
	#endregion
}

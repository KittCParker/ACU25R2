#nullable enable
using PX.Data;
using PX.Data.EP;
using PX.Objects.AP;
using PX.Objects.CA;
using PX.Objects.CS;

namespace PX.Commerce.Amazon.Amazon.DAC;

/// <summary>
/// Extends or overrides the base DAC <see cref="CABankTran"/> functionality for Amazon Settlement report.
/// </summary>
public sealed class CABankTranSettlementReportExt : PXCacheExtension<CABankTran>
{
	/// <summary>
	/// Defines if the extension is active.
	/// </summary>
	/// <returns>True if the extension is active; otherwise - false.</returns>
	public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

	#region DocType
	/// <inheritdoc cref="CABankTran.docType"/>
	public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
	/// <inheritdoc cref="CABankTran.docType"/>
	[PXMergeAttributes(Method = MergeMethod.Replace)]
	[PXString(3, IsFixed = true)]
	[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
	[APPaymentType.List]
	public string? DocType { get; set; }
	#endregion

	#region TranID
	/// <inheritdoc cref="CABankTran.TranID"/>
	public abstract class tranID : PX.Data.BQL.BqlInt.Field<tranID> { }
	/// <inheritdoc cref="CABankTran.TranID"/>
	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXFieldDescription]
	public int? TranID { get; set; }
	#endregion
}

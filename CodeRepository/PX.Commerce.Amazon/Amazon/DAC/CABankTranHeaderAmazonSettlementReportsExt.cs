#nullable enable
using PX.Data;
using PX.Data.EP;
using PX.Objects.CA;
using PX.Objects.CS;
using System;

namespace PX.Commerce.Amazon.Amazon.DAC;

/// <summary>
/// Extends or overrides the base DAC <see cref="CABankTranHeader"/> functionality for Amazon Settlement report.
/// </summary>
[Serializable]
[PXPrimaryGraph(typeof(CABankTransactionsImport))]
public sealed class CABankTranHeaderAmazonSettlementReportsExt : PXCacheExtension<CABankTranHeader>
{
	/// <summary>
	/// Defines if the extension is active.
	/// </summary>
	/// <returns>True if the extension is active; otherwise - false.</returns>
	public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>();

	#region ExternalTranOrigin
	/// <summary>
	/// The external bank statement origin.
	/// </summary>
	[PXDBInt()]
	public int? ExternalTranOrigin { get; set; }
	/// <inheritdoc cref="ExternalTranOrigin"/>
	public abstract class externalTranOrigin : PX.Data.BQL.BqlInt.Field<externalTranOrigin> { }
	#endregion

	#region ExternalReference
	/// <summary>
	/// The external reference to the bank statement.
	/// </summary>
	[PXDBString(50, IsUnicode = true)]
	[PXDBDefault(PersistingCheck = PXPersistingCheck.Nothing)]
	public string? ExternalReference { get; set; }
	/// <inheritdoc cref="ExternalReference"/>
	public abstract class externalReference : PX.Data.BQL.BqlString.Field<externalReference> { }
	#endregion

	#region RefNbr	
	/// <inheritdoc cref="CABankTranHeader.RefNbr"/>
	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXFieldDescription]
	public string? RefNbr { get; set; }
	/// <inheritdoc cref="CABankTranHeader.RefNbr"/>
	public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
	#endregion
}

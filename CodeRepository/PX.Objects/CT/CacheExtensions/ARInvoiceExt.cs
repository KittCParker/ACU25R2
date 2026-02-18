using PX.Data;
using System;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.CT.CacheExtensions
{
	/// <summary>
	/// Extension that activates Project-related functionality for the <see cref="ARInvoice"/> when Project accounting module is enabled.
	/// </summary>
	public sealed class ARInvoiceExt : PXCacheExtension<ARInvoice>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.contractManagement>() && !PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		#region ProjectID
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		// Acuminator disable once PX1030 PXDefaultIncorrectUse as smart defaulting attribute is used.
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(NonProjectBaseAttribute))]
		[CT.ActiveContractBase]
		public Int32? ProjectID { get; set; }
		#endregion
	}
}

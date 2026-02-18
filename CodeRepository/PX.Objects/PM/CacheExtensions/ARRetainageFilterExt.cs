using PX.Data;
using System;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.PM.CacheExtensions
{
	/// <summary>
	/// Extension that activates Project-related functionality for the <see cref="ARRetainageFilter"/> when Project accounting module is enabled.
	/// </summary>
	public sealed class ARRetainageFilterExtProject : PXCacheExtension<ARRetainageFilter>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive() => !PXAccess.FeatureInstalled<FeaturesSet.contractManagement>() && PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		#region ProjectID
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(NonProjectBaseAttribute))]
		[PM.ActiveProjectBaseAttribute(typeof(ARRetainageFilter.customerID), FieldClass = PM.ProjectAttribute.DimensionName)]
		public Int32? ProjectID { get; set; }
		#endregion
	}
	/// <summary>
	/// Extension that activates Project-related functionality for the <see cref="ARRetainageFilter"/> when Project accounting module is enabled.
	/// </summary>
	public sealed class ARRetainageFilterExtProjectContract : PXCacheExtension<ARRetainageFilter>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.contractManagement>() && PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		#region ProjectID
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(NonProjectBaseAttribute))]
		[PM.ActiveProjectOrContractBaseAttribute(typeof(ARRetainageFilter.customerID), FieldClass = PM.ProjectAttribute.DimensionName)]
		public Int32? ProjectID { get; set; }
		#endregion
	}
}

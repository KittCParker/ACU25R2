using PX.Data;
using System;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.CR;

namespace PX.Objects.PM.CacheExtensions
{
	/// <summary>
	/// Extension that activates Project-related functionality for the <see cref="ARInvoice"/> when Project accounting module is enabled.
	/// </summary>
	public sealed class ARInvoiceExtProject : PXCacheExtension<ARInvoice>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive() => !PXAccess.FeatureInstalled<FeaturesSet.contractManagement>() && PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		#region ProjectID
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		// Acuminator disable once PX1030 PXDefaultIncorrectUse as smart defaulting attribute is used.
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(NonProjectBaseAttribute))]
		[ActiveProjectBase(typeof(ARInvoice.customerID))]
		[PXRestrictor(typeof(Where<PMProject.visibleInAR, Equal<True>, Or<PMProject.nonProject, Equal<True>>>), Messages.ProjectInvisibleInModule, typeof(PMProject.contractCD))]
		[PXRestrictor(typeof(Where<PMSetup.visibleInAR, Equal<True>, Or<PMProject.nonProject, Equal<True>, Or<PMProject.contractID, Equal<Current<ARInvoice.projectID>>>>>), Messages.ProjectInvisibleInModule, typeof(PMProject.contractCD))]
		[PXRemoveBaseAttribute(typeof(ProjectDefaultAttribute))]
		[ProjectDefault(BatchModule.AR, typeof(Search<Location.cDefProjectID,
			Where<Location.bAccountID, Equal<Current<ARInvoice.customerID>>,
				And<Location.locationID, Equal<Current<ARInvoice.customerLocationID>>>>>))]
		public Int32? ProjectID { get; set; }
		#endregion
	}

	/// <summary>
	/// Extension that activates Project-related functionality for the <see cref="ARInvoice"/> when Project accounting module is enabled.
	/// </summary>
	public sealed class ARInvoiceExtProjectContract : PXCacheExtension<ARInvoice>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.contractManagement>() && PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		#region ProjectID
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		/// <inheritdoc cref="ARInvoice.ProjectID"/>
		// Acuminator disable once PX1030 PXDefaultIncorrectUse as smart defaulting attribute is used.
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(NonProjectBaseAttribute))]
		[ActiveProjectOrContractBase(typeof(ARInvoice.customerID))]
		[PXRestrictor(typeof(Where<PMProject.visibleInAR, Equal<True>, Or<PMProject.nonProject, Equal<True>>>), Messages.ProjectInvisibleInModule, typeof(PMProject.contractCD))]
		[PXRestrictor(typeof(Where<PMSetup.visibleInAR, Equal<True>, Or<PMProject.nonProject, Equal<True>, Or<PMProject.baseType, Equal<CT.CTPRType.contract>, Or<PMProject.contractID, Equal<Current<ARInvoice.projectID>>>>>>), Messages.ProjectInvisibleInModule, typeof(PMProject.contractCD))]
		[PXRemoveBaseAttribute(typeof(ProjectDefaultAttribute))]
		[ProjectDefault(BatchModule.AR, typeof(Search<Location.cDefProjectID,
			Where<Location.bAccountID, Equal<Current<ARInvoice.customerID>>,
				And<Location.locationID, Equal<Current<ARInvoice.customerLocationID>>>>>))]
		public Int32? ProjectID { get; set; }
		#endregion
	}
}

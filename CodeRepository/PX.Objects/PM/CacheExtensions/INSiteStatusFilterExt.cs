using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PM.CacheExtensions
{
	/// <summary>
	/// DAC extension of INSiteStatusFilter to add additional attributes
	/// </summary>
	public sealed class INSiteStatusFilterExt : PXCacheExtension<INSiteStatusFilter>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();

		#region Project Information
		public abstract class projectInformation : PX.Data.BQL.BqlBool.Field<projectInformation> { }

		/// <summary>
		/// Show Project Information
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Show Project Information")]
		public bool? ProjectInformation { get; set; }

		#endregion
	}
}

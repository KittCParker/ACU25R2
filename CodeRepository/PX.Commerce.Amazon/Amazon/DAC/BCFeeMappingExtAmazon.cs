using PX.Commerce.Objects;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;

namespace PX.Commerce.Amazon.Amazon.DAC
{
	/// <summary>
	/// The Amazon extension for the <seealso cref="BCFeeMapping"/> DAC.
	/// </summary>
	public sealed class BCFeeMappingExtAmazon : PXCacheExtension<BCFeeMapping>
	{
		public static bool IsActive() { return PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>(); }

		#region FeeDescription
		/// <summary>
		/// Gets or sets the Fee type description.
		/// </summary>
		// Acuminator disable once PX1030 PXDefaultIncorrectUse [The field have PXDBStringAttribute]
		[PXDBString(100, IsUnicode = true)]
		[PXUIField(DisplayName = "Fee Description")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public string FeeDescription { get; set; }
		public abstract class feeDescription : BqlString.Field<feeDescription> { }
		#endregion
	}
}

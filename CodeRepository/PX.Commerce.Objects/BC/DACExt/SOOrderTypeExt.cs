using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC extension of SOOrderType to add additional properties.
	/// </summary>
	[Serializable]
	public sealed class SOOrderTypeExt : PXCacheExtension<SOOrderType>
	{
		public static bool IsActive() { return PXAccess.FeatureInstalled<FeaturesSet.commerceIntegration>(); }

		#region EncryptAndPseudonymizePII
		/// <summary>
		/// Indicates whether to encrypt personal identifying information.
		/// </summary>
		[PXDBBool]
		[PXUIVisible(typeof(Where<Current<SOOrderType.behavior>, Equal<SOBehavior.iN>, Or<Current<SOOrderType.behavior>,Equal<SOBehavior.sO>>>))]
		[PXUIField(DisplayName = "Protect Personal Data", Visible = true)]
		public  bool? EncryptAndPseudonymizePII { get; set; }
		/// <inheritdoc cref="EncryptAndPseudonymizePII"/>
		public abstract class encryptAndPseudonymizePII : PX.Data.BQL.BqlBool.Field<encryptAndPseudonymizePII> { }
		#endregion

	}
}

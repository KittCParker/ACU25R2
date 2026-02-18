using PX.Data;
using System;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// An extension for <see cref="APPayment"/> that is used in Canadian Localization.
	/// </summary>
	/// <see cref="APPayment" />
	[Serializable]
	public sealed class APPaymentExt : PXCacheExtension<APPayment>
    {
        #region IsActive
        
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
        }

		#endregion

		/// <summary>
		/// The amount that is spelled out.
		/// </summary>
		[PXRemoveBaseAttribute(typeof(PX.Objects.AP.ToWordsAttribute))]
        [PXMergeAttributes(Method = MergeMethod.Append)]
        [FrenchToWords(typeof(APPayment.curyOrigDocAmt))]		
        public string AmountToWords
        {
            get;
            set;
        }

		#region IncludeInT5018Report
		public abstract class includeInT5018Report : PX.Data.BQL.BqlBool.Field<includeInT5018Report> { }
		protected bool? _IncludeInT5018Report;

		/// <summary>
		/// Flag that indicates that the Prepayment should be included into T5018 Report
		/// even if the Prepayment is not applied in full.
		/// </summary>
		[PXDBBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Include in T5018 Report")]
		public bool? IncludeInT5018Report
		{
			get;
			set;
		}
		#endregion
	}
}

using System;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// An extension for <see cref="INItemClass"/> that is used in Canadian Localization.
	/// </summary>
	[Serializable]
	public sealed class INItemClassExt : PXCacheExtension<INItemClass>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region T5018Service
		public abstract class t5018Service : PX.Data.BQL.BqlBool.Field<t5018Service> { }
		protected bool? _T5018Service;

		/// <summary>
		/// Flag the indicates that items created from this Item Class should be considered a construction service for the purpose of
		/// T5018 report generation.
		/// </summary>
		[PXDBBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "T5018 Service")]
		public bool? T5018Service
		{
			get
			{
				return this._T5018Service;
			}
			set
			{
				this._T5018Service = value;
			}
		}
		#endregion
	}
}

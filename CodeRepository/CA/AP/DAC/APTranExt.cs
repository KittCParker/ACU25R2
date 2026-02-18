using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// An extension for <see cref="APTran"/> that is used in Canadian Localization.
	/// </summary>
	[Serializable]
	public sealed class APTranExt : PXCacheExtension<APTran>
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
		/// Flag the indicates that this line should be considered a construction service for the purpose of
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

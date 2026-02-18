using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.Localizations.CA.Messages;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// Extention of <see cref="APSetup"/> with settings used in Canadian Localization
	/// </summary>
	[PXTable(IsOptional = true)]
	public sealed class CanadianAPSetup : PXCacheExtension<APSetup>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		public abstract class t5018ThresholdAmount : BqlDecimal.Field<t5018ThresholdAmount> { }
		/// <summary>
		/// Decimal value for the default threshold amount on T5018 forms.
		/// </summary>
		[PXDBDecimal(2)]
		[PXDefault(TypeCode.Decimal, "500.00", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = T5018Messages.ThresholdAmount)]
		public decimal? T5018ThresholdAmount
		{
			get;
			set;
		}

		public abstract class t4AThresholdAmount : BqlDecimal.Field<t4AThresholdAmount> { }
		/// <summary>
		/// A decimal value that defines the default threshold amount on T4A forms.
		/// </summary>
		[PXDBDecimal(2)]
		[PXDefault(TypeCode.Decimal, "500.00", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = T4AMessages.ThresholdAmount)]
		public decimal? T4AThresholdAmount
		{
			get;
			set;
		}
	}
}

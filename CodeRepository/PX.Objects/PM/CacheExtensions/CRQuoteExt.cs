using System;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.CR.Standalone;

namespace PX.Objects.PM.CacheExtensions
{
	[Serializable]
	public sealed class CRQuoteExt : PXCacheExtension<PX.Objects.CR.CRQuote>
	{
		/// <summary>
		/// Specifies (if set to <see langword="true" />) that the extension is active.
		/// </summary>
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectQuotes>();
		}

		#region CostTotal

		public abstract class costTotal : PX.Data.BQL.BqlDecimal.Field<costTotal> { }
		/// <summary>
		/// A pointer to <see cref="CROpportunityRevision.CostTotal"/>.
		/// </summary>
		[PXDBDecimal(4, BqlField = typeof(CROpportunityRevision.costTotal))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public Decimal? CostTotal { get; set; }
		#endregion

		#region CuryCostTotal
		public abstract class curyCostTotal : PX.Data.BQL.BqlDecimal.Field<curyCostTotal> { }
		/// <summary>
		/// A pointer to <see cref="CROpportunityRevision.CuryCostTotal"/>.
		/// </summary>
		[PXDBCurrency(typeof(PX.Objects.CR.CRQuote.curyInfoID), typeof(costTotal), BqlField = typeof(CROpportunityRevision.curyCostTotal))]
		[PXUIField(DisplayName = "Cost", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public Decimal? CuryCostTotal { get; set; }
		#endregion

		#region GrossMarginAmount
		public abstract class grossMarginAmount : PX.Data.BQL.BqlDecimal.Field<grossMarginAmount> { }
		/// <summary>
		/// The gross margin amount, which is calculated from <see cref="PX.Objects.CR.CRQuote.LineTotal"/> and <see cref="CostTotal"/>.
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Gross Margin")]
		public Decimal? GrossMarginAmount
		{
			[PXDependsOnFields(typeof(PX.Objects.CR.CRQuote.lineTotal), typeof(costTotal))]
			get
			{
				return base.Base.LineTotal - CostTotal;
			}

		}
		#endregion

		#region CuryGrossMarginAmount
		public abstract class curyGrossMarginAmount : PX.Data.BQL.BqlDecimal.Field<curyGrossMarginAmount> { }
		/// <summary>
		/// The gross margin amount in the base currency. The amount is calculated from <see cref="PX.Objects.CR.CRQuote.CuryLineTotal"/> and <see cref="CuryCostTotal"/>.
		/// </summary>
		[PXCurrency(typeof(PX.Objects.CR.CRQuote.curyInfoID), typeof(grossMarginAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Gross Margin Amount")]
		public Decimal? CuryGrossMarginAmount
		{
			[PXDependsOnFields(typeof(PX.Objects.CR.CRQuote.curyLineTotal), typeof(curyCostTotal))]
			get
			{
				return base.Base.CuryLineTotal - CuryCostTotal;
			}

		}
		#endregion

		#region GrossMarginPct
		public abstract class grossMarginPct : PX.Data.BQL.BqlDecimal.Field<grossMarginPct> { }
		/// <summary>
		/// The percentage of the gross margin.
		/// </summary>
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Gross Margin (%)")]
		public Decimal? GrossMarginPct
		{
			[PXDependsOnFields(typeof(PX.Objects.CR.CRQuote.lineTotal), typeof(costTotal))]
			get
			{
				if (base.Base.LineTotal != 0)
				{
					return 100 * (base.Base.LineTotal - CostTotal) / base.Base.LineTotal;
				}
				else
					return 0;
			}
		}
		#endregion

	}
}

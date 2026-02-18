using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.EP;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Projection for PRPaymentEarning with a grouping by Earning Type Code regardless of LocationID.
	/// This DAC is needed for reports.
	/// </summary>
	[Serializable]
	[PXProjection(typeof(SelectFrom<PRPaymentEarning>
		.AggregateTo<
			GroupBy<PRPaymentEarning.docType>,
			GroupBy<PRPaymentEarning.refNbr>,
			GroupBy<PRPaymentEarning.typeCD>,
			Sum<PRPaymentEarning.hours>,
			Sum<PRPaymentEarning.roundedHours>,
			Sum<PRPaymentEarning.amount>,
			Sum<PRPaymentEarning.mtdAmount>,
			Sum<PRPaymentEarning.qtdAmount>,
			Sum<PRPaymentEarning.ytdAmount>>))]
	[PXCacheName(Messages.PRPaymentEarningAggregatedByCode)]
	public class PRPaymentEarningAggregatedByCode : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PRPaymentEarningAggregatedByCode>.By<docType, refNbr, typeCD>
		{
			public static PRPaymentEarningAggregatedByCode Find(PXGraph graph, string docType, string refNbr, string typeCD, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, docType, refNbr, typeCD, options);
		}
		#endregion

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		/// <inheritdoc cref="PRPaymentEarning.DocType"/>
		[PXDBString(3, IsFixed = true, IsKey = true, BqlField = typeof(PRPaymentEarning.docType))]
		[PXUIField(DisplayName = "Payment Doc. Type")]
		public virtual string DocType { get; set; }
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		/// <inheritdoc cref="PRPaymentEarning.RefNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(PRPaymentEarning.refNbr))]
		[PXUIField(DisplayName = "Payment Ref. Number")]
		public virtual string RefNbr { get; set; }
		#endregion

		#region TypeCD
		public abstract class typeCD : PX.Data.BQL.BqlString.Field<typeCD> { }

		/// <inheritdoc cref="PRPaymentEarning.TypeCD"/>
		[PXDBString(EPEarningType.typeCD.Length, IsUnicode = true, IsKey = true, BqlField = typeof(PRPaymentEarning.typeCD))]
		[PXUIField(DisplayName = "Code")]
		public virtual string TypeCD { get; set; }
		#endregion

		#region Hours
		public abstract class hours : PX.Data.BQL.BqlDecimal.Field<hours> { }

		/// <inheritdoc cref="PRPaymentEarning.Hours"/>
		[PXDBDecimal(6, BqlField = typeof(PRPaymentEarning.hours))]
		[PXUIField(DisplayName = "Hours")]
		public virtual Decimal? Hours { get; set; }
		#endregion

		#region RoundedHours
		public abstract class roundedHours : PX.Data.BQL.BqlDecimal.Field<roundedHours> { }

		/// <inheritdoc cref="PRPaymentEarning.RoundedHours"/>
		[PXDBDecimal(BqlField = typeof(PRPaymentEarning.roundedHours))]
		[PXUIField(DisplayName = "Hours", Enabled = false)]
		public virtual Decimal? RoundedHours { get; set; }
		#endregion

		#region Amount
		public abstract class amount : PX.Data.BQL.BqlDecimal.Field<amount> { }

		/// <inheritdoc cref="PRPaymentEarning.Amount"/>
		[PXDBDecimal(BqlField = typeof(PRPaymentEarning.amount))]
		[PXUIField(DisplayName = "Ext Amount", Enabled = false)]
		public virtual Decimal? Amount { get; set; }
		#endregion

		#region MTDAmount
		public abstract class mtdAmount : PX.Data.BQL.BqlDecimal.Field<mtdAmount> { }

		/// <inheritdoc cref="PRPaymentEarning.MTDAmount"/>
		[PXDBDecimal(BqlField = typeof(PRPaymentEarning.mtdAmount))]
		[PXUIField(DisplayName = "MTD Amount", Enabled = false)]
		public virtual Decimal? MTDAmount { get; set; }
		#endregion

		#region QTDAmount
		public abstract class qtdAmount : PX.Data.BQL.BqlDecimal.Field<qtdAmount> { }

		/// <inheritdoc cref="PRPaymentEarning.QTDAmount"/>
		[PXDBDecimal(BqlField = typeof(PRPaymentEarning.qtdAmount))]
		[PXUIField(DisplayName = "QTD Amount", Enabled = false)]
		public virtual Decimal? QTDAmount { get; set; }
		#endregion

		#region YTDAmount
		public abstract class ytdAmount : PX.Data.BQL.BqlDecimal.Field<ytdAmount> { }

		/// <inheritdoc cref="PRPaymentEarning.YTDAmount"/>
		[PXDBDecimal(BqlField = typeof(PRPaymentEarning.ytdAmount))]
		[PXUIField(DisplayName = "YTD Amount", Enabled = false)]
		public virtual Decimal? YTDAmount { get; set; }
		#endregion
	}
}

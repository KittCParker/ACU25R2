using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.EP;
using System;
using System.Linq;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the information about the earnings related to a paycheck. The information will be displayed on the Paychecks and Adjustments (PR302000) form.
	/// </summary>
	[PXCacheName(Messages.PRPaymentEarning)]
	[Serializable]
	public class PRPaymentEarning : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PRPaymentEarning>.By<docType, refNbr, typeCD, locationID>
		{
			public static PRPaymentEarning Find(PXGraph graph, string docType, string refNbr, string typeCD, int? locationID, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, docType, refNbr, typeCD, locationID, options);
		}

		public static class FK
		{
			public class Payment : PRPayment.PK.ForeignKeyOf<PRPaymentEarning>.By<docType, refNbr> { }
			public class EarningType : EPEarningType.PK.ForeignKeyOf<PRPaymentEarning>.By<typeCD> { }
			public class Location : PRLocation.PK.ForeignKeyOf<PRPaymentEarning>.By<locationID> { }
		}
		#endregion

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		/// <summary>
		/// The type of the payment.
		/// The field is included in <see cref="PRPaymentEarning.FK.Payment"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PRPayment.DocType"/> field.
		/// </value>
		[PXDBString(3, IsFixed = true, IsKey = true)]
		[PXUIField(DisplayName = "Payment Doc. Type")]
		[PXDBDefault(typeof(PRPayment.docType))]
		public virtual string DocType { get; set; }
		#endregion
		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		/// <summary>
		/// The unique identifier of the payment.
		/// The field is included in <see cref="PRPaymentEarning.FK.Payment"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PRPayment.RefNbr"/> field.
		/// </value>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Payment Ref. Number")]
		[PXDBDefault(typeof(PRPayment.refNbr))]
		[PXParent(typeof(Select<PRPayment, Where<PRPayment.docType, Equal<Current<docType>>, And<PRPayment.refNbr, Equal<Current<refNbr>>>>>))]
		public virtual String RefNbr { get; set; }
		#endregion
		#region TypeCD
		public abstract class typeCD : BqlString.Field<typeCD> { }
		/// <summary>
		/// The user-friendly unique identifier of the earning type code.
		/// The field is included in <see cref="PRPaymentEarning.FK.EarningType"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="EPEarningType.TypeCD"/> field.
		/// </value>
		[PXDBString(EPEarningType.typeCD.Length, IsUnicode = true, IsKey = true, InputMask = EPEarningType.typeCD.InputMask)]
		[PXUIField(DisplayName = "Code")]
		[PXSelector(typeof(SearchFor<EPEarningType.typeCD>), DescriptionField = typeof(EPEarningType.description))]
		[PXForeignReference(typeof(Field<typeCD>.IsRelatedTo<EPEarningType.typeCD>))] //ToDo: AC-142439 Ensure PXForeignReference attribute works correctly with PXCacheExtension DACs.
		public virtual string TypeCD { get; set; }
		#endregion
		#region LocationID
		public abstract class locationID : BqlInt.Field<locationID> { }
		/// <summary>
		/// The unique identifier of the work location.
		/// The field is included in <see cref="FK.Location"/>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PRLocation.LocationID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Location")]
		[PXSelector(typeof(PRLocation.locationID), SubstituteKey = typeof(PRLocation.locationCD))]
		//[PXFormula(typeof(Switch<Case<Where<PRPaymentEarning.jobID, IsNotNull>, Selector<PRPaymentEarning.jobID, PRJobCode.locationID>>, Selector<PRPaymentEarning.bAccountID, PREmployee.locationID>>))]
		public virtual int? LocationID { get; set; }
		#endregion
		#region Hours
		public abstract class hours : BqlDecimal.Field<hours> { }
		/// <summary>
		/// The number of earned hours for the current earning type code (<see cref="TypeCD"/>).
		/// </summary>
		[PXDBDecimal(6)]
		[PXUIField(DisplayName = "Hours")]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? Hours { get; set; }
		#endregion
		#region RoundedHours
		public abstract class roundedHours : BqlDecimal.Field<roundedHours> { }
		/// <summary>
		/// The number of earned hours for the current earning type code (<see cref="TypeCD"/>) rounded to two digits.
		/// </summary>
		[PXDecimal]
		[PXUIField(DisplayName = "Hours", Enabled = false)]
		[PXFormula(typeof(PRPaymentEarning.hours))]
		public virtual Decimal? RoundedHours { get; set; }
		#endregion
		#region Rate
		public abstract class rate : BqlDecimal.Field<rate> { }
		/// <summary>
		/// The rate to be multiplied by the units (or pieces, depending on the selected unit type) and any additional factors to determine the gross pay.
		/// </summary>
		[PRCurrency]
		[PXUIField(DisplayName = "Rate")]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PaymentEarningRate]
		[PayRatePrecision]
		public virtual Decimal? Rate { get; set; }
		#endregion
		#region Amount
		public abstract class amount : BqlDecimal.Field<amount> { }
		/// <summary>
		/// The rate for the current earning type code (<see cref="TypeCD"/>).
		/// </summary>
		[PRCurrency]
		[PXUIField(DisplayName = "Ext Amount", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? Amount { get; set; }
		#endregion
		#region MTDAmount
		public abstract class mtdAmount : BqlDecimal.Field<mtdAmount> { }
		/// <summary>
		/// The month-to-date amount earned for the current earning type code (<see cref="TypeCD"/>).
		/// </summary>
		[PRCurrency]
		[PXUIField(DisplayName = "MTD Amount", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? MTDAmount { get; set; }
		#endregion
		#region QTDAmount
		public abstract class qtdAmount : BqlDecimal.Field<qtdAmount> { }
		/// <summary>
		/// The quarter-to-date amount earned for the current earning type code (<see cref="TypeCD"/>).
		/// </summary>
		[PRCurrency]
		[PXUIField(DisplayName = "QTD Amount", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? QTDAmount { get; set; }
		#endregion
		#region YTDAmount
		public abstract class ytdAmount : BqlDecimal.Field<ytdAmount> { }
		/// <summary>
		/// The year-to-date amount earned for the current earning type code (<see cref="TypeCD"/>).
		/// </summary>
		[PRCurrency]
		[PXUIField(DisplayName = "YTD Amount", Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? YTDAmount { get; set; }
		#endregion
		#region System Columns
		#region TStamp
		public abstract class tStamp : BqlByteArray.Field<tStamp> { }
		[PXDBTimestamp]
		public virtual byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}

	public class PaymentEarningRateAttribute : PXEventSubscriberAttribute
	{
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			sender.Graph.FieldUpdated.AddHandler<PRPaymentEarning.hours>(HoursOrAmountUpdated);
			sender.Graph.FieldUpdated.AddHandler<PRPaymentEarning.amount>(HoursOrAmountUpdated);
		}

		public void HoursOrAmountUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			PRPaymentEarning row = e.Row as PRPaymentEarning;
			if (row == null)
			{
				return;
			}

			PREarningDetail[] childrenEarningDetails =
				PXParentAttribute.SelectChildren(cache.Graph.Caches[typeof(PREarningDetail)], row, typeof(PRPaymentEarning)).Cast<PREarningDetail>().ToArray();
			row.Rate = GetPaymentEarningRate(row, childrenEarningDetails);
		}

		public static decimal GetPaymentEarningRate(PRPaymentEarning paymentEarning, PREarningDetail[] childrenEarningDetails)
		{
			decimal preciseEarningAmount = 0m;
			foreach (PREarningDetail earningDetail in childrenEarningDetails)
			{
				decimal preciseEarningDetailAmount = 0m;

				if (earningDetail.IsAmountBased != true)
				{
					if (earningDetail.IsRegularRate == true)
					{
						preciseEarningDetailAmount = earningDetail.Amount.GetValueOrDefault();
					}
					else
					{
						decimal hours = earningDetail.Hours.GetValueOrDefault();
						decimal units = earningDetail.Units.GetValueOrDefault();
						decimal rate = earningDetail.Rate.GetValueOrDefault();

						preciseEarningDetailAmount = (earningDetail.UnitType == UnitType.Hour ? hours : units) * rate;
					}
				}

				preciseEarningAmount += preciseEarningDetailAmount;
			}

			return paymentEarning.Hours != 0 ? preciseEarningAmount / paymentEarning.Hours.GetValueOrDefault() : 0m;
		}
	}
}

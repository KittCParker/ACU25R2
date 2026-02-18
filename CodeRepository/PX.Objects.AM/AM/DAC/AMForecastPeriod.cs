using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.AM
{
	/// <summary>
	/// The table use to maintain time period records for forecast interval and display in Forecast vs. Sales (AM404100) and Forecast vs. Sales Details (AM404200)
	/// </summary>
	[Serializable]
	[PXCacheName("Forecast Period")]
	public class AMForecastPeriod : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<AMForecastPeriod>.By<forecastID,periodStart,periodEnd,timePeriod>
        {
            public static AMForecastPeriod Find(PXGraph graph, String forecastID, DateTime periodStart,DateTime periodEnd,String timePeriod, PKFindOptions options = PKFindOptions.None) => FindBy(graph, forecastID, periodStart, periodEnd, timePeriod, options);
        }

		public static class FK
        {
			public class AMForecast : AM.AMForecast.PK.ForeignKeyOf<AMForecastPeriod>.By<forecastID> { }
        }
		#endregion

		#region ForecastID
        public abstract class forecastID : PX.Data.BQL.BqlString.Field<forecastID> { }

		/// <inheritdoc cref="AMForecast.ForecastID"/>
        [PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Forecast ID")]
		[PXDBDefault(typeof(AMForecast.forecastID))]
		[PXParent(typeof(Select<AMForecast,
            Where<AMForecast.forecastID, Equal<Current<AMForecastPeriod.forecastID>>>>))]
		[PXSelector(typeof(Search2<AMForecast.forecastID,
			InnerJoin<InventoryItem, On<AMForecast.FK.InventoryItem>,
			LeftJoin<Customer, On<AMForecast.FK.Customer>>>>),
			new Type[]
			{
				typeof(AMForecast.forecastID),
				typeof(AMForecast.inventoryID),
				typeof(AMForecast.siteID),
				typeof(InventoryItem.descr),
				typeof(AMForecast.interval),
				typeof(AMForecast.qty),
				typeof(AMForecast.uOM),
				typeof(AMForecast.beginDate),
				typeof(AMForecast.endDate),
				typeof(AMForecast.dependent),
				typeof(AMForecast.activeFlg),
				typeof(AMForecast.customerID),
				typeof(Customer.acctName)
			}, DescriptionField = typeof(AMForecast.inventoryID))]
        public virtual String ForecastID { get; set; }
        #endregion
		#region PeriodStart
        public abstract class periodStart : PX.Data.BQL.BqlDateTime.Field<periodStart> { }

		/// <summary>
		/// Forecast Period Start Date
		/// </summary>
        [PXDBDate(DisplayMask = "d", PreserveTime = false, IsKey = true)]
		[PXUIField(DisplayName = "Start Date")]
        public virtual DateTime? PeriodStart { get; set; }
        #endregion
		#region PeriodEnd
        public abstract class periodEnd : PX.Data.BQL.BqlDateTime.Field<periodEnd> { }

		/// <summary>
		/// Forecast Period End Date
		/// </summary>
        [PXDBDate(DisplayMask = "d", PreserveTime = false, IsKey = true)]
		[PXUIField(DisplayName = "End Date")]
        public virtual DateTime? PeriodEnd { get; set; }
        #endregion
		#region TimePeriod
        public abstract class timePeriod : PX.Data.BQL.BqlString.Field<timePeriod> { }

		/// <summary>
		/// Natural key to select a forecast period
		/// </summary>
        [PXDBString(21, IsKey = true, IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "Time Period")]
		[PXDBDefault(typeof(AMForecastPeriod.timePeriod))]
		[PXSelector(typeof(Search<AMForecastPeriod.timePeriod,
			Where<AMForecastPeriod.forecastID, Equal<Current<forecastID>>>,
			OrderBy<Asc<AMForecastPeriod.periodStart>>>),
			new Type[]
			{
				typeof(AMForecastPeriod.periodStart),
				typeof(AMForecastPeriod.periodEnd)
			})]
        public virtual String TimePeriod { get; set; }
        #endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual Byte[] tstamp { get; set; }
		#endregion
        #region CreatedByID

        public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

        [PXDBCreatedByID]
        public virtual Guid? CreatedByID { get; set; }
        #endregion
        #region CreatedByScreenID

        public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

        [PXDBCreatedByScreenID]
        public virtual String CreatedByScreenID { get; set; }
        #endregion
        #region CreatedDateTime

        public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

        [PXDBCreatedDateTime]
        public virtual DateTime? CreatedDateTime { get; set; }
        #endregion
        #region LastModifiedByID

        public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

        [PXDBLastModifiedByID]
        public virtual Guid? LastModifiedByID { get; set; }
        #endregion
        #region LastModifiedByScreenID

        public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

        [PXDBLastModifiedByScreenID]
        public virtual String LastModifiedByScreenID { get; set; }
        #endregion
        #region LastModifiedDateTime

        public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

        [PXDBLastModifiedDateTime]
        public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
	}
}

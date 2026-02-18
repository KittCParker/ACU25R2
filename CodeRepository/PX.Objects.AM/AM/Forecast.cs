using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Common;
using PX.Objects.Common;
using PX.Objects.CS;
using System.Collections;
using PX.Objects.GL;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Data.WorkflowAPI;
using System.Linq;

namespace PX.Objects.AM
{
    /// <summary>
    /// MRP Forecast Graph
    /// </summary>
    public class Forecast : PXGraph<Forecast>, PXImportAttribute.IPXPrepareItems
    {
        public PXSave<AMForecast> Save;
        public PXCancel<AMForecast> Cancel;
        public PXCopyPasteAction<AMForecast> CopyPaste;

        [PXFilterable]
        [PXImport(typeof(AMForecast))]
        public PXSelectJoin<AMForecast,
			InnerJoin<Branch, On<AMForecast.branchID, Equal<Branch.branchID>>>,
			Where<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>> ForecastRecords;
        public PXSetup<AMRPSetup> setup;
        [PXHidden]
        public PXSetup<Numbering>.Where<Numbering.numberingID.IsEqual<AMRPSetup.forecastNumberingID.FromCurrent>> ForecastNumbering;

		[PXHidden]
		public SelectFrom<AMForecastPeriod>.View ForecastPeriod;

        public Forecast()
        {
            var mrpSetup = setup.Current;

            // Forecast numbering id is optional unless you want to use forecast you must have a value entered
            if (mrpSetup == null || string.IsNullOrWhiteSpace(mrpSetup.ForecastNumberingID))
            {
                throw new PXSetupNotEnteredException(AM.Messages.GetLocal(AM.Messages.ForecastNumberSequenceSetupNotEntered), typeof(AMRPSetup), AM.Messages.GetLocal(AM.Messages.MrpSetup));
            }

            PXUIFieldAttribute.SetVisible<AMForecast.forecastID>(ForecastRecords.Cache, null, IsForecastIdEnabled);
        }

		public class Conditions : BoundedTo<Forecast, AMForecast>.Condition.Pack
		{
			public BoundedTo<Forecast, AMForecast>.Condition IsMRPOrDRPEnabled => GetOrCreate(c =>
				PXAccess.FeatureInstalled<FeaturesSet.manufacturingMRP>()
					|| PXAccess.FeatureInstalled<FeaturesSet.distributionReqPlan>()
				? c.FromBql<True.IsEqual<True>>()
				: c.FromBql<True.IsEqual<False>>());
		}
		public sealed override void Configure(PXScreenConfiguration config)
		{
			var context = config.GetScreenConfigurationContext<Forecast, AMForecast>();
			var conditions = context.Conditions.GetPack<Conditions>();

			context.UpdateScreenConfigurationFor(screen =>
				screen.WithActions(actions =>
				{
					actions.AddNew("ShowForecastVsSales", a => a
						.DisplayName("Forecast vs. Sales")
						.IsHiddenWhen(!conditions.IsMRPOrDRPEnabled)
						.IsSidePanelScreen(sp => sp
							.NavigateToScreen("AM404100")
							.WithIcon("visibility")
							.WithAssignments(ass =>
							{
								ass.Add(nameof(AMForecast.ForecastID), e => e.SetFromField<AMForecast.forecastID>());
							})));

					actions.AddNew("ShowForecastVsSalesDetails", a => a
						.DisplayName("Forecast vs. Sales Details")
						.IsHiddenWhen(!conditions.IsMRPOrDRPEnabled)
						.IsSidePanelScreen(sp => sp
							.NavigateToScreen<ForecastSalesInq>()
							.WithIcon("flow")
							.WithAssignments(ass =>
							{
								ass.Add(nameof(ForecastSalesFilter.ForecastID) , e => e.SetFromField<AMForecast.forecastID>());
							})));
				})
			);
		}

		public override void Persist()
		{
			SyncForecastIntervals();
			base.Persist();
		}

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		protected virtual void _(Events.CacheAttached<AMForecastPeriod.forecastID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		protected virtual void _(Events.CacheAttached<AMForecastPeriod.timePeriod> e) { }
		#endregion

		/// <summary>
		/// IS the forecast id field enabled for the user? (Linked to manual numbering for the forecast numbering sequence)
		/// </summary>
		public bool IsForecastIdEnabled
        {
            get
            {
                if (ForecastNumbering == null)
                {
                    return false;
                }

                if (ForecastNumbering.Current == null)
                {
                    ForecastNumbering.Current = ForecastNumbering.Select();

                    if (ForecastNumbering.Current == null)
                    {
                        return false;
                    }
                }

                return ForecastNumbering.Current.UserNumbering.GetValueOrDefault();
            }
        }

        protected virtual void _(Events.FieldUpdated<AMForecast, AMForecast.beginDate> e)
        {
            SetEndDate(e.Cache, e.Row);
        }

        protected virtual void _(Events.FieldUpdated<AMForecast, AMForecast.interval> e)
        {
            SetEndDate(e.Cache, e.Row);
        }
        protected virtual void _(Events.RowPersisting<AMForecast> e)
        {
            if (e.Row == null)
            {
                return;
            }

			if (this.IsContractBasedAPI && (e.Row.ForecastID == "-1"))
			{
				e.Cancel = true;
			}

			if (e.Row.Qty.GetValueOrDefault() <= 0)
            {
                e.Cache.RaiseExceptionHandling<AMForecast.qty>(e.Row, e.Row.Qty, new PXSetPropertyException(AM.Messages.QuantityGreaterThanZero));
            }
            if (!Common.Dates.StartBeforeEnd(e.Row.BeginDate, e.Row.EndDate))
            {
                e.Cache.RaiseExceptionHandling<AMForecast.endDate>(e.Row, e.Row.EndDate, 
                    new PXSetPropertyException(AM.Messages.MustBeGreaterThan, 
                        PXUIFieldAttribute.GetDisplayName<AMForecast.endDate>(ForecastRecords.Cache),
                        PXUIFieldAttribute.GetDisplayName<AMForecast.beginDate>(ForecastRecords.Cache)));
            }
        }

        /// <summary>
        /// Send the end date based on the current interval/begin date
        /// </summary>
        protected virtual void SetEndDate(PXCache cache, AMForecast forecast)
        {
            if (forecast == null
                || Common.Dates.IsDateNull(forecast.BeginDate)
                || string.IsNullOrWhiteSpace(forecast.Interval))
            {
                return;
            }

            var endDate = GetEndDate(cache, forecast);
            cache.SetValueExt<AMForecast.endDate>(forecast, endDate);
        }

        /// <summary>
        /// Get the calculated forecast end date
        /// </summary>
        public virtual DateTime? GetEndDate(PXCache cache, AMForecast forecast)
        {
            if (forecast == null
                || Common.Dates.IsDateNull(forecast.BeginDate)
                || string.IsNullOrWhiteSpace(forecast.Interval))
            {
                return forecast == null || forecast.BeginDate == null ? Accessinfo.BusinessDate : forecast.BeginDate;
            }

            return ForecastInterval.GetEndDate(forecast.Interval, forecast.BeginDate.GetValueOrDefault());
        }

        protected virtual void _(Events.FieldDefaulting<AMForecast, AMForecast.endDate> e)
        {
            if (e.Row == null)
            {
                e.NewValue = Accessinfo.BusinessDate;
                return;
            }

            e.NewValue = GetEndDate(e.Cache, e.Row);
        }

        /// <summary>
        /// Converts a forecast record into the intervals that would be used for MRP Planning
        /// </summary>
        /// <param name="forecast">Valid forecast row</param>
        /// <returns>List of paired start/end dates</returns>
        public static List<Tuple<DateTime, DateTime>> GetForecastIntervalsDates(AMForecast forecast)
        {
            if (forecast == null || forecast.BeginDate == null || forecast.EndDate == null)
            {
                return null;
            }

            DateTime beginDate = forecast.BeginDate ?? Common.Dates.EndOfTimeDate;
            DateTime endDate = forecast.EndDate ?? Common.Dates.BeginOfTimeDate;
            var intervals = new List<Tuple<DateTime, DateTime>>();

            if (string.IsNullOrWhiteSpace(forecast.Interval) || forecast.Interval == ForecastInterval.OneTime)
            {
                intervals.Add(new Tuple<DateTime, DateTime>(beginDate, endDate));
                return intervals;
            }

            DateTime intervalEndDate = endDate;
            while (beginDate < intervalEndDate)
            {
                endDate = ForecastInterval.GetEndDate(forecast.Interval, beginDate);

                intervals.Add(new Tuple<DateTime, DateTime>(beginDate, endDate));

                beginDate = endDate.AddDays(1);
            }

            return intervals;
        }

		/// <summary>
		/// Converts a forecast record into the intervals that would be used for MRP Planning
		/// </summary>
		/// <param name="forecast">Valid forecast row</param>
		/// <returns>List of paired start/end dates</returns>
		protected virtual List<AMForecastPeriod> GetForecastIntervalsObjects(AMForecast forecast)
		{
			if (forecast == null || forecast.BeginDate == null || forecast.EndDate == null)
			{
				return new List<AMForecastPeriod>();
			}

			DateTime beginDate = forecast.BeginDate ?? Common.Dates.EndOfTimeDate;
			DateTime endDate = forecast.EndDate ?? Common.Dates.BeginOfTimeDate;
			var intervals = new List<AMForecastPeriod>();

			if (string.IsNullOrWhiteSpace(forecast.Interval) || forecast.Interval == ForecastInterval.OneTime)
			{
				intervals.Add(new AMForecastPeriod()
				{
					ForecastID = forecast.ForecastID,
					PeriodStart = beginDate,
					PeriodEnd = endDate,
					TimePeriod = $"{beginDate.ToString("d")}-{endDate.ToString("d")}"
				});
				return intervals;
			}

			DateTime intervalEndDate = endDate;
			while (beginDate < intervalEndDate)
			{
				endDate = ForecastInterval.GetEndDate(forecast.Interval, beginDate);

				intervals.Add(new AMForecastPeriod()
				{
					ForecastID = forecast.ForecastID,
					PeriodStart = beginDate,
					PeriodEnd = endDate,
					TimePeriod = $"{beginDate.ToString("d")}-{endDate.ToString("d")}"
				});

				beginDate = endDate.AddDays(1);
			}

			return intervals;
		}

		/// <summary>
		/// Create Forecast Time Periods if not available
		/// </summary>
		public virtual void CreateIntervals()
		{
			foreach (AMForecast forecast in PXSelectReadonly<AMForecast,
				Where<NotExists<
					Select<AMForecastPeriod,
						Where<AMForecastPeriod.forecastID,
							Equal<AMForecast.forecastID>>>>>>
				.Select(this))
			{
				foreach (AMForecastPeriod period in GetForecastIntervalsObjects(forecast))
				{
					ForecastPeriod.Insert(period);
				}
				base.Persist();
			}
		}

		/// <summary>
		/// Sync Forecast Time Periods
		/// </summary>
		protected virtual void SyncForecastIntervals()
		{
			var cache = this.Caches<AMForecast>();
			var modifiedItems = cache.Cached.RowCast<AMForecast>().Where(f => cache.GetStatus(f) == PXEntryStatus.Inserted || cache.GetStatus(f) == PXEntryStatus.Updated)
				.Select(s => new { Forecast = new AMForecast { ForecastID = s.ForecastID, Interval = s.Interval, BeginDate = s.BeginDate, EndDate = s.EndDate },
				OriginalForecast = new AMForecast { ForecastID = cache.GetOriginal(s)?.ForecastID, Interval = cache.GetOriginal(s)?.Interval, BeginDate = cache.GetOriginal(s)?.BeginDate, EndDate = cache.GetOriginal(s)?.EndDate },
					Status = cache.GetStatus(s) }).ToList();

			if (modifiedItems.Any())
			{
				foreach (var item in modifiedItems)
				{

					if (!cache.ObjectsEqual<AMForecast.beginDate,
										AMForecast.endDate,
										AMForecast.interval>(item.Forecast, item.OriginalForecast))
					{
						var existingForecastPeriods = SelectFrom<AMForecastPeriod>
						.Where<AMForecastPeriod.forecastID.IsEqual<@AMP.AsUnicodeString>>.View.Select(this, item.Forecast.ForecastID);

						foreach (AMForecastPeriod period in existingForecastPeriods) ForecastPeriod.Delete(period);
						foreach (AMForecastPeriod interval in GetForecastIntervalsObjects(item.Forecast)) ForecastPeriod.Insert(interval);
					}
				}
			}
		}

		protected virtual void _(Events.RowInserting<AMForecast> e)
        {
            if (IsForecastIdEnabled || e.Row == null)
            {
                return;
            }

            // Temp key to allow multiple inserts before persisting. When persisting and auto number it will swap the value for us.
            var insertedCounter = e.Cache.Inserted.Count() + 1;
            e.Row.ForecastID = $"-{insertedCounter}";
        }

        #region Implementation of IPXPrepareItems

        public MultiDuplicatesSearchEngine<AMForecast> DuplicateFinder { get; set; }

        private bool CanUpdateExistingRecords
        {
            get
            {
                return IsImportFromExcel && PXExecutionContext.Current.Bag.TryGetValue(PXImportAttribute._DONT_UPDATE_EXIST_RECORDS, out var dontUpdateExistRecords) &&
                    false.Equals(dontUpdateExistRecords);
            }
        }

        protected virtual Type[] GetImportAlternativeKeyFields()
        {
            var keys = new List<Type>()
            {
                typeof(AMForecast.inventoryID),
                typeof(AMForecast.siteID),
                typeof(AMForecast.interval),
                typeof(AMForecast.beginDate),
                typeof(AMForecast.customerID)
            };

            if (PXAccess.FeatureInstalled<FeaturesSet.subItem>())
            {
                keys.Add(typeof(AMForecast.subItemID));
            }

            return keys.ToArray();
        }

        public bool PrepareImportRow(string viewName, IDictionary keys, IDictionary values)
        {
            if (string.Compare(viewName, nameof(ForecastRecords), true) != 0 || !CanUpdateExistingRecords || keys == null)
            {
                return true;
            }

            if (DuplicateFinder == null)
            {
                DuplicateFinder = new MultiDuplicatesSearchEngine<AMForecast>(ForecastRecords.Cache, GetImportAlternativeKeyFields(), ForecastRecords.SelectMain());
            }

			var interval = values[nameof(AMForecast.interval)] as string;
			if (!string.IsNullOrWhiteSpace(interval) && !ForecastInterval.IsIntervalKey(interval))
			{
				var newValue = ForecastInterval.ToIntervalKey(interval);
				if(string.IsNullOrWhiteSpace(newValue))
				{
					throw new PXException(Messages.InvalidIntervalImport, interval);
				}

				// we allow for correction to caps or import as single string key vs combo label
				values[nameof(AMForecast.interval)] = newValue;
			}

            var duplicate = DuplicateFinder.Find(values);
            var containsForecastId = keys.Contains(nameof(AMForecast.forecastID));
            if (duplicate != null)
            {
                DuplicateFinder.RemoveItem(duplicate);

                if (containsForecastId)
                {
                    keys[nameof(AMForecast.forecastID)] = duplicate.ForecastID;
                }
                else
                {
                    keys.Add(nameof(AMForecast.forecastID), duplicate.ForecastID);
                }
            }
            else if (containsForecastId)
            {
                var value = keys[nameof(AMForecast.forecastID)] as string;
                var lineExists = !string.IsNullOrWhiteSpace(value) && ForecastRecords.Cache.Locate(new AMForecast { ForecastID = value }) != null;

                if (lineExists)
                {
                    keys.Remove(nameof(AMForecast.forecastID));
                }
            }

            return true;
        }

        public bool RowImporting(string viewName, object row)
        {
            return row == null;
        }

        public bool RowImported(string viewName, object row, object oldRow)
        {
            return oldRow == null;
        }

        public void PrepareItems(string viewName, IEnumerable items)
        {
        }

        #endregion
    }
}

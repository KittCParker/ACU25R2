using System;
using PX.Data;

namespace PX.Objects.FS
{
	public enum FilterPeriodKind
	{
		Day = 1,
		Week = 2,
		Month = 3,
	}

    [System.SerializableAttribute]
	[PXHidden]
	public class SchedulerDatesFilter : PXBqlTable, IBqlTable
	{
        #region DateSelected
        public abstract class dateSelected : PX.Data.BQL.BqlDateTime.Field<dateSelected> { }

		[PXDateAndTime(UseTimeZone = true)]
		[PXDefault(typeof(AccessInfo.businessDate))]
        public virtual DateTime? DateSelected { get; set; }
		#endregion

		#region FilterBusinessHours
		public abstract class filterBusinessHours : PX.Data.BQL.BqlBool.Field<filterBusinessHours> { }

		[PXBool]
		public virtual bool? FilterBusinessHours { get; set; }
		#endregion

		#region PeriodKind
		public abstract class periodKind : PX.Data.BQL.BqlInt.Field<periodKind> { }

		[PXInt]
		public virtual int? PeriodKind { get; set; }
		#endregion

		#region DateBegin
		public abstract class dateBegin : PX.Data.BQL.BqlDateTime.Field<dateBegin> { }

		[PXDateAndTime(UseTimeZone = true)]
		public virtual DateTime? DateBegin { get; set; }
		#endregion

		#region DateEnd
		public abstract class dateEnd : PX.Data.BQL.BqlDateTime.Field<dateEnd> { }

		[PXDateAndTime(UseTimeZone = true)]
		public virtual DateTime? DateEnd { get; set; }
        #endregion
    }
}

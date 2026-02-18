using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.PM;

namespace PX.Objects.PJ.DailyFieldReports.PJ.DAC
{
	/// <summary>
	/// Represents the class for the link between a <see cref="PMProgressWorksheet">progress worksheet</see> and a <see cref="DailyFieldReport">daily field report</see>.
	/// </summary>
	[PXCacheName("Daily Field Report Progress Worksheet")]
	public class DailyFieldReportProgressWorksheet : PXBqlTable, IBqlTable
	{
		#region DailyFieldReportProgressWorksheetId
		public abstract class dailyFieldReportProgressWorksheetId : BqlInt.Field<dailyFieldReportProgressWorksheetId> { }

		/// <summary>
		/// The unique ID of the link between the <see cref="PMProgressWorksheet">progress worksheet</see> and the <see cref="DailyFieldReport">daily field report</see>.
		/// </summary>
		[PXDBIdentity]
		public virtual int? DailyFieldReportProgressWorksheetId
		{
			get;
			set;
		}
		#endregion

		#region DailyFieldReportId
		public abstract class dailyFieldReportId : BqlInt.Field<dailyFieldReportId> { }

		/// <summary>
		/// The unique ID of the <see cref="DailyFieldReport">daily field report</see>.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(DailyFieldReport.dailyFieldReportId))]
		[PXParent(typeof(SelectFrom<DailyFieldReport>
			.Where<DailyFieldReport.dailyFieldReportId.IsEqual<dailyFieldReportId.FromCurrent>>))]
		public virtual int? DailyFieldReportId
		{
			get;
			set;
		}
		#endregion

		#region ProgressWorksheetId
		public abstract class progressWorksheetId : BqlString.Field<progressWorksheetId> { }

		/// <summary>
		/// The unique ID of the <see cref="PMProgressWorksheet">progress worksheet</see>.
		/// </summary>
		[PXDefault]
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXSelector(typeof(Search<PMProgressWorksheet.refNbr>), Filterable = true)]
		[PXParent(typeof(SelectFrom<PMProgressWorksheet>
			.Where<PMProgressWorksheet.refNbr.IsEqual<progressWorksheetId.FromCurrent>>))]
		[PXUIField(DisplayName = "Reference Nbr.", Required = true)]
		public virtual string ProgressWorksheetId
		{
			get;
			set;
		}
		#endregion
	}
}

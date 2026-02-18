using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.PJ.Common.Services;
using PX.Objects.PJ.DailyFieldReports.Descriptor;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Objects.PJ.Common.Descriptor;
using PX.Common;

namespace PX.Objects.PJ.DailyFieldReports.EP.GraphExtensions
{
	public class EquipmentTimeCardMaintExtension : PXGraphExtension<EquipmentTimeCardMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		[PXCopyPasteHiddenView]
		public SelectFrom<DailyFieldReportEquipment>.View DailyFieldReportEquipment;


		public virtual void _(Events.RowDeleting<EPEquipmentTimeCard> e)
		{
			var row = e.Row;
			if (row == null
				|| IsDailyFieldReportScreen()
				|| !DoesTimeCardHasRelatedDailyFieldReport(row.TimeCardCD))
				return;

			throw new PXException(CreateWarningMessage());
		}

		public virtual void _(Events.RowDeleting<EPEquipmentDetail> e)
		{
			var row = e.Row;
			if (row == null
				|| IsDailyFieldReportScreen()
				|| !DoesDetailLineHaveRelatedDailyFieldReport(row))
				return;

			Base.Details.View.Ask(CreateWarningMessage(), MessageButtons.OK);
			e.Cancel = true;
		}

		public virtual void _(Events.RowDeleting<EPEquipmentSummary> e)
		{
			var row = e.Row;
			if (row == null)
				return;

			var equipmentDetail = GetEquipmentDetailOfEquipmentSummary(row);
			if (IsDailyFieldReportScreen()
				|| !DoesDetailLineHaveRelatedDailyFieldReport(equipmentDetail))
				return;

			Base.Details.View.Ask(CreateWarningMessage(), MessageButtons.OK);
			e.Cancel = true;
		}

		public static bool IsDailyFieldReportScreen()
			=> GetScreenId() == ScreenIds.DailyFieldReport;

		public static string GetScreenId()
			=> PXContext.GetScreenID().Replace(".", string.Empty);

		private static string CreateWarningMessage()
			=> string.Format(DailyFieldReportMessages.EntityCannotBeDeletedBecauseItIsLinked,
				DailyFieldReportEntityNames.Equipment.Capitalize());

		private bool DoesDetailLineHaveRelatedDailyFieldReport(EPEquipmentDetail equipmentDetail)
			=> SelectFrom<DailyFieldReportEquipment>
				.Where<DailyFieldReportEquipment.equipmentTimeCardCd.IsEqual<P.AsString>
					.And<DailyFieldReportEquipment.equipmentDetailLineNumber.IsEqual<P.AsInt>>>
				.View
				.Select(Base, equipmentDetail?.TimeCardCD, equipmentDetail?.LineNbr)
				.Any();

		private bool DoesTimeCardHasRelatedDailyFieldReport(string timeCardCd)
			=> SelectFrom<DailyFieldReportEquipment>
				.Where<DailyFieldReportEquipment.equipmentTimeCardCd.IsEqual<P.AsString>>
				.View
				.Select(Base, timeCardCd)
				.Any();

		private EPEquipmentDetail GetEquipmentDetailOfEquipmentSummary(EPEquipmentSummary equipmentSummary)
		{
			var equipmentSummaryLineNbr = equipmentSummary.LineNbr;
			return SelectFrom<EPEquipmentDetail>
				.Where<EPEquipmentDetail.timeCardCD.IsEqual<P.AsString>
					.And<EPEquipmentDetail.setupSummarylineNbr.IsEqual<P.AsInt>
					.Or<EPEquipmentDetail.runSummarylineNbr.IsEqual<P.AsInt>>
					.Or<EPEquipmentDetail.suspendSummarylineNbr.IsEqual<P.AsInt>>>>
				.View
				.Select(Base,
					equipmentSummary.TimeCardCD, equipmentSummaryLineNbr,
					equipmentSummaryLineNbr, equipmentSummaryLineNbr);
		}
	}
}

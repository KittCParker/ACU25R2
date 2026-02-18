using System;
using PX.Data;
using PX.Objects.SO;
using PX.Objects.Common.Discount.Mappers;
using PX.Objects.AR;

namespace PX.Objects.Common.Discount.Attributes
{
	public class ManualDiscountModeVATRecognitionOnPrepayments : ManualDiscountMode
	{
		public ManualDiscountModeVATRecognitionOnPrepayments(
			Type curyDiscAmt,
			Type curyTranAmt,
			Type discPct,
			Type freezeManualDisc,
			DiscountFeatureType discountType)
			: base(curyDiscAmt, curyTranAmt, discPct, freezeManualDisc, discountType)
		{
		}

		public override void RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			if ((e.Row as ARTran) == null || sender.GetValue<ARTran.tranType>(e.Row) as string != ARDocType.PrepaymentInvoice)
			{
				base.RowUpdated(sender, e);
				return;
			}

			AmountLineFields lineAmountsFields = GetDiscountDocumentLine(sender, e.Row);
			if (lineAmountsFields.FreezeManualDisc == true)
			{
				lineAmountsFields.FreezeManualDisc = false;
				return;
			}

			DiscountLineFields lineDiscountFields = GetDiscountedLine(sender, e.Row);
			DiscountLineFields oldLineDiscountFields = GetDiscountedLine(sender, e.OldRow);

			if (lineDiscountFields.LineType == SOLineType.Discount)
				return;

			//Discount ID is manually selected. No need to calculate discount, it should have already been calculated by DiscountEngine
			if (lineDiscountFields.DiscountID != oldLineDiscountFields.DiscountID && lineDiscountFields.DiscountID != null && lineDiscountFields.DiscountSequenceID != null &&
				lineDiscountFields.DiscPct != oldLineDiscountFields.DiscPct && lineDiscountFields.DiscPct != null &&
				lineDiscountFields.CuryDiscAmt != oldLineDiscountFields.CuryDiscAmt && lineDiscountFields.CuryDiscAmt != null && lineDiscountFields.CuryDiscAmt != 0m
				&& lineDiscountFields.ManualDisc == true)
			{
				return;
			}

			// Force auto mode.
			if (lineDiscountFields.ManualDisc == false && oldLineDiscountFields.ManualDisc == true)
			{
				sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.discPct)), 0m);
				sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.curyDiscAmt)), 0m);
				return;
			}

			if ((lineAmountsFields.CuryExtPrice ?? 0m) == 0)
			{
				sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.curyDiscAmt)), 0m);
				return;
			}

			LineEntitiesFields lineEntities = LineEntitiesFields.GetMapFor(e.Row, sender);
			AmountLineFields oldLineAmountsFields = GetDiscountDocumentLine(sender, e.OldRow);

			bool discountIsUpdated = false;
			if (lineDiscountFields.CuryDiscAmt != oldLineDiscountFields.CuryDiscAmt)
			{
				if (Math.Abs(lineDiscountFields.CuryDiscAmt ?? 0m) > Math.Abs(lineAmountsFields.CuryExtPrice.Value))
				{
					sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.curyDiscAmt)), lineAmountsFields.CuryExtPrice);
					PXUIFieldAttribute.SetWarning<DiscountLineFields.curyDiscAmt>(sender, e.Row,
						PXMessages.LocalizeFormatNoPrefix(AR.Messages.LineDiscountAmtMayNotBeGreaterExtPrice, lineAmountsFields.ExtPriceDisplayName));
				}

				decimal? discPct = CalcDiscountPercent(lineAmountsFields, lineDiscountFields);

				sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.discPct)), discPct);
				discountIsUpdated = true;
			}
			else if (lineDiscountFields.DiscPct != oldLineDiscountFields.DiscPct
				|| oldLineAmountsFields.CuryExtPrice != lineAmountsFields.CuryExtPrice)
			{
				decimal discAmt = CalcDiscountAmount(sender, GetLineDiscountTarget(sender, lineEntities),
					lineAmountsFields, lineDiscountFields);

				sender.SetValueExt(e.Row, sender.GetField(typeof(DiscountLineFields.curyDiscAmt)), discAmt);
				discountIsUpdated = true;
			}

			if (discountIsUpdated || sender.Graph.IsCopyPasteContext)
			{
				sender.SetValue(e.Row, this.FieldName, true); // Switch to manual mode.
			}
		}
	}
}


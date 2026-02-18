using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Common.GS1;
using PX.Data;
using PX.BarcodeProcessing;

namespace PX.Objects.IN.WMS
{
	public abstract class GS1BarcodeSupport<TScanBasis, TScanGraph> : CompositeBarcodeSupport<TScanBasis, TScanGraph, EAN128BarcodeParser>
		where TScanBasis : BarcodeDrivenStateMachine<TScanBasis, TScanGraph>
		where TScanGraph : PXGraph, new()
	{
		public PXSetupOptional<GS1UOMSetup> gs1Setup;
		protected override string GetUOMOf(string code) => PX.Common.GS1.Parser.TryGetAI(code, out AI ai) ? gs1Setup.Current.GetUOMOf(ai) : null;
		protected override void ReportNoneWasApplied() => Basis.ReportError(Msg.GS1BarcodeWasNotHandled);

		#region Messages
		[PXLocalizable]
		public new abstract class Msg
		{
			public const string GS1BarcodeWasNotHandled = "The values in the GS1 barcode are not valid for the current step.";
		}
		#endregion
	}

	public class EAN128BarcodeParser : ICompositeBarcodeParser
	{
		private readonly Dictionary<string, string> _hriToRawBarcodes = new Dictionary<string, string>();
		private readonly Parser _parser = new Parser();

		public char GroupSeparator
		{
			get => _parser.GroupSeparator;
			set => _parser.GroupSeparator = value;
		}

		public bool IsCompositeBarcode(string barcode)
		{
			if (_parser.IsRawCompositeBarcode(barcode))
				return true;

			if (_hriToRawBarcodes.ContainsKey(barcode))
				return true;

			if (_parser.TryConvertFromHRI(barcode, out string rawBarcode))
			{
				_hriToRawBarcodes[barcode] = rawBarcode;
				return true;
			}

			return false;
		}

		public IReadOnlyDictionary<string, ParseResult> Parse(string compositeBarcode)
		{
			return
				(_hriToRawBarcodes.ContainsKey(compositeBarcode)
					? _parser.Parse(_hriToRawBarcodes[compositeBarcode])
					: _parser.Parse(compositeBarcode))
				.ToDictionary(
					kvp => kvp.Key.Code,
					kvp => getResult(kvp.Value));
		}

		private static ParseResult getResult(StringData data) =>
			data is DateTimeData date		?	ParseResult.From(date.Value):
			data is DecimalData @decimal	?	ParseResult.From(@decimal.Value):
												ParseResult.From(data.RawValue);
	}
}

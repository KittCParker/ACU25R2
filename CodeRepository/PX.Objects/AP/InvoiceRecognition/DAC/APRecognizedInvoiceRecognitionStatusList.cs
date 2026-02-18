using PX.CloudServices.DAC;
using PX.Common;

namespace PX.Objects.AP.InvoiceRecognition.DAC
{
	[PXInternalUseOnly]
	public class APRecognizedInvoiceRecognitionStatusListAttribute : RecognizedRecordStatusListAttribute
	{
		public const string PendingFile = "F";
		private const string PendingFileLabel = "New";

		public APRecognizedInvoiceRecognitionStatusListAttribute()
			: base(new[] { PendingFile }, new[] { PendingFileLabel })
		{
		}
	}
}

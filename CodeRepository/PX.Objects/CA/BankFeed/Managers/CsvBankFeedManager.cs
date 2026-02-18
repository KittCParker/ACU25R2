using PX.DataSync;

namespace PX.Objects.CA.BankFeed
{
	public class CsvBankFeedManager : FileBankFeedManager
	{
		protected override (string ProviderType, string[] Extensions) GetProviderTypeAndFileExtension()
		{
			return (typeof(CSVSYProvider).FullName, new string[] { ".csv" });
		}

		public override string FileFormat => CABankFeedFileFormat.Csv;
	}
}

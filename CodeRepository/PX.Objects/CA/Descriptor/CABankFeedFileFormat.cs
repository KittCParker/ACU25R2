using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.CA
{
	public static class CABankFeedFileFormat
	{
		public const string Csv = "C";
		public const string Bai = "B";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetTypes)
			{

			}

			public static (string, string)[] GetTypes => codes;
		}

		internal static string GetCABankFeedFileFormatName(string caBankFeedFileFormatCode)
		{
			if (!codes.Where(i => i.Item1.Equals(caBankFeedFileFormatCode)).Any())
			{
				throw new InvalidOperationException();
			}
			return codes.Where(i => i.Item1.Equals(caBankFeedFileFormatCode)).First().Item2;
		}

		private static (string, string)[] codes = {
			(Csv, Messages.CsvFileFormat),
			(Bai, Messages.BaiFileFormat)
		};
	}
}

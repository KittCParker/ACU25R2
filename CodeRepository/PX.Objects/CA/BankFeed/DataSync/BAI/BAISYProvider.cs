using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

using PX.Api;
using PX.Data;
using PX.DataSync;
using PX.Objects.CM;

namespace PX.Objects.CA.BankFeed.DataSync
{
	/// <summary>
	/// Data provider for File Bank Feeds supporting BAI2 and BTRS formats
	/// </summary>
	public class BAISYProvider : PXSYBaseFileProvider, IPXSYProvider
	{
		private const char Delimeter = ',';
		private const char Terminator = '/';

		private long _lineNumber;
		private Dictionary<string, int> CurrencyDictionary = new();
		public string DefaultFileExtension
		{
			get
			{
				return Extensiton;
			}
		}

		public override string ProviderName
		{
			get
			{
				return PX.Data.PXMessages.Localize(Titles.BAIProvider);
			}
		}

		public BAISYProvider()
		{
			_needAttachFile = false;
			FillCurrencyDictionary();
		}

		protected override void InitialiseSchema()
		{ }

		protected override List<String> InternalGetSchemaObjects()
		{
			var ret = new List<string> { BAISchema.BaiFields };
			return ret;
		}

		protected override List<SchemaFieldInfo> InternalGetSchemaFields(String objectName)
		{
			List<SchemaFieldInfo> ret = new List<SchemaFieldInfo>();
			foreach (var item in BAISchema.Schema)
			{
				var field = new SchemaFieldInfo(item.Key, item.Value.Name, item.Value.FieldType);
				ret.Add(field);
			}
			return ret;
		}

		protected override void InternalImport(PXSYTable table)
		{
			if (!ValidateFile())
			{
				ThrowWrongFileFormatException();
			}

			List<SchemaFieldInfo> fields = InternalGetSchemaFields(table.ObjectName);

			using (StreamReader reader = new StreamReader(new MemoryStream(_file.BinData), Encoding.UTF8))
			{
				_lineNumber = 0;
				if (reader.EndOfStream) ThrowWrongFileFormatException();

				// File header
				string line = ReadNextLine(reader);
				var fileHeader = GetRowFromString(line, _lineNumber);
				ValidateFileHeader(fileHeader.Code, fileHeader.Row);
				string fileIdentificationNumber = fileHeader.Row[5];
				string fileCreationDate = fileHeader.Row[3];
				var transactionHeader = new BAITransactionHeader()
				{
					FileCreationDate = fileCreationDate,
					FileIdentificationNumber = fileIdentificationNumber
				};

				// Groups of data with similar date
				line = ProcessGroups(reader, transactionHeader, table, fields);

				// File footer
				if (!string.IsNullOrEmpty(line))
				{
					var row = GetRowFromString(line, _lineNumber);
					if (row.Code != BAIRecordType.FileTrailer)
						throw new FileContentValidationException(Messages.UnexpectedCode, _lineNumber, _file.Name, row.Row[0]);
				}
			}
		}

		protected override byte[] InternalExport(string objectName, PXSYTable table)
		{
			throw new NotImplementedException();
		}

		/// <summary>
		/// Reads ISO 4217 currency id's and decimal places from database and fills local dictionary.
		/// </summary>
		private void FillCurrencyDictionary()
		{
			foreach (var row in PXDatabase.SelectMulti<CurrencyList>(
				new PXDataField<CurrencyList.curyID>(),
				new PXDataField<CurrencyList.isoDecimalPlaces>(),
				new PXDataFieldValue<CurrencyList.isoDecimalPlaces>(null, PXComp.ISNOTNULL)))
			{
				string code = row.GetString(0).ToUpper();
				int decimals = row.GetInt16(1).Value;
				CurrencyDictionary[code] = decimals;
			}
		}

		/// <summary>
		/// Search for currency code in ISO 4217 dictionary and return decimal places
		/// </summary>
		/// <param name="currencyCode"></param>
		/// <returns></returns>
		/// <exception cref="FileContentValidationException"></exception>
		private int GetDecimalPlacesForCurrency(string currencyCode)
		{
			if (string.IsNullOrWhiteSpace(currencyCode))
				return 2;
			if (CurrencyDictionary.ContainsKey(currencyCode.ToUpper()))
				return CurrencyDictionary[currencyCode];
			else
				throw new FileContentValidationException(Messages.UnknownCode, _lineNumber, _file.Name, currencyCode);
		}

		private int GetTranIndex(string tranType)
		{
			if (string.IsNullOrWhiteSpace(tranType))
				return 4;

			switch (tranType)
			{
				case BAIFundsType.Unknown:
				case BAIFundsType.ImmediateAvailability:
				case BAIFundsType.OneDayAvailability:
				case BAIFundsType.TwoOrMoreDaysAvailability:
					return 4;

				case BAIFundsType.DistributedAvailability:
					return 7;

				case BAIFundsType.ValueDated:
					return 6;
			}
			return -1;
		}

		private (int Code, string[] Row) GetRowFromString(string line, long lineNumber)
		{
			if (line.Trim().Length == 0 || !char.IsDigit(line[0]))
				ThrowWrongFileFormatException();

			// Remove terminate symbol and all symbols after it
			int terminatorIndex = line.IndexOf(Terminator);
			if (terminatorIndex >= 0)
				line = line.Substring(0, terminatorIndex);

			var row = line.Split(Delimeter);
			bool codeCorrect = int.TryParse(row[0], out int code);
			if (!codeCorrect)
				throw new FileContentValidationException(Messages.CannotGetValueFromString, BAISchema.RecordCode, line, _file.Name, _lineNumber, 1);
			return (code, row);
		}

		private void ThrowWrongFileFormatException()
		{
			throw new FileContentValidationException(Messages.ErrorWrongFileFormat, nameof(BAISYProvider), _file.Name, "BAI2");
		}

		private void ThrowEmptyTranNumberException()
		{
			throw new FileContentValidationException(Messages.BankReferenceNumberCannotBeEmpty, _lineNumber, _file.Name);
		}

		private void ValidateFileHeader(int code, string[] headerRow)
		{
			if (code != BAIRecordType.FileHeader || headerRow.Length < 6)
				ThrowWrongFileFormatException();
		}

		private DateTime ValidateGroupHeader(int code, string[] headerRow, string line, long lineNumber)
		{
			if (code != BAIRecordType.GroupHeader || headerRow.Length < 5)
				ThrowWrongFileFormatException();
			string dateString = headerRow[4];
			bool dateCorrect = DateTime.TryParseExact(dateString, "yyMMdd", new CultureInfo("en-US"), DateTimeStyles.None, out var currenDate);
			if (!dateCorrect)
				throw new FileContentValidationException(Messages.CannotGetValueFromString, nameof(DateTime), line, _file.Name, lineNumber, 5);
			return currenDate.Date;
		}

		private void ValidateAccountHeader(int code, string[] accountRow)
		{
			if (code != BAIRecordType.AccountAndSummary || accountRow.Length < 3)
				ThrowWrongFileFormatException();
		}

		private string ReadNextLine(StreamReader reader)
		{
			string line = reader.ReadLine();
			_lineNumber++;
			return StartsWithCode(line, BAIRecordType.Continuation) ? line : line.TrimEnd(Terminator);
		}

		private string ReadAdditionalText(StreamReader reader, out string text)
		{
			text = "";
			if (!reader.EndOfStream)
			{
				string line = ReadNextLine(reader);
				while (StartsWithCode(line, BAIRecordType.Continuation))
				{
					if (line.Length > 3)
						text += line[3..];
					line = ReadNextLine(reader);
				}
				return line;
			}
			return null;
		}

		private decimal CalculateAmount(decimal amount, int decimals) =>
			amount / (decimal)Math.Pow(10, decimals);		

		private string ProcessTransactions(StreamReader reader, string firstLine, BAITransactionHeader transactionHeader, PXSYTable table, List<SchemaFieldInfo> fields)
		{
			string line = firstLine;
			do
			{
				var transaction = GetRowFromString(line, _lineNumber);
				if (transaction.Code != BAIRecordType.TransactionDetail) return line;
				if (transaction.Row.Length < 5) ThrowEmptyTranNumberException();

				string tranCodeString = transaction.Row[1];
				bool tranCodeCorrect = int.TryParse(tranCodeString, out int tranCode);
				if (!tranCodeCorrect)
					throw new FileContentValidationException(Messages.CannotGetValueFromString, BAISchema.TypeCode, line, _file.Name, _lineNumber, 2);
				if (!BAISchema.BAICodes.ContainsKey(tranCode))
					throw new FileContentValidationException(Messages.UnknownCode, _lineNumber, _file.Name, tranCodeString);
				BAICodeType codeType = BAISchema.BAICodes[tranCode].CodeType;
				string codeDescription = BAISchema.BAICodes[tranCode].Descripton;
				if (codeType == BAICodeType.Skip)
				{
					line = ReadAdditionalText(reader, out string _);
					break;
				}
				int debitCreditSign = codeType == BAICodeType.Debit ? 1 : -1;
				string tranFundType = transaction.Row[3];
				int tranIdIndex = GetTranIndex(tranFundType);
				if (tranIdIndex == -1)
					throw new FileContentValidationException(Messages.UnknownFundsType, _lineNumber, _file.Name, tranFundType);
				if (transaction.Row.Length < tranIdIndex + 2) ThrowEmptyTranNumberException();
				
				string tranId = transaction.Row[tranIdIndex];
				if (string.IsNullOrWhiteSpace(tranId)) ThrowEmptyTranNumberException();

				string customTranId = transaction.Row[tranIdIndex + 1];
				string amountString = transaction.Row[2];
				bool amountCorrect = decimal.TryParse(amountString, out decimal amount);
				if (!amountCorrect)
					throw new FileContentValidationException(Messages.CannotGetValueFromString, BAISchema.Amount, line, _file.Name, _lineNumber, 3);
				amount = CalculateAmount(amount, transactionHeader.DecimalPlaces);
				string text = "";
				if (transaction.Row.Length > tranIdIndex + 2)
				{
					text = transaction.Row[tranIdIndex + 2];
				}
				line = ReadAdditionalText(reader, out string additionalText);

				ImportRowFill(table, fields, delegate (int index)
				{
					switch (index)
					{
						case 0: return new PXSYItem(transactionHeader.CurrentAccount);
						case 1: return new PXSYItem(tranId);
						case 2: return new PXSYItem(transactionHeader.CurrentDate.ToString());
						case 3: return new PXSYItem((debitCreditSign * amount).ToString());
						case 4: return new PXSYItem(text);
						case 5: return new PXSYItem(customTranId);
						case 6: return new PXSYItem(tranCode.ToString());
						case 7: return new PXSYItem(transactionHeader.FileIdentificationNumber);
						case 8: return new PXSYItem(transactionHeader.AccountCurrencyCode);
						case 9: return new PXSYItem(transactionHeader.FileCreationDate);
						case 10: return new PXSYItem(additionalText);
						case 11: return new PXSYItem(codeDescription);
						default: return new PXSYItem("");
					}
				});
			}
			while (!reader.EndOfStream && StartsWithCode(line, BAIRecordType.TransactionDetail));

			return line;
		}

		private string ProcessAccounts(StreamReader reader, BAITransactionHeader transactionHeader, PXSYTable table, List<SchemaFieldInfo> fields)
		{
			string line = ReadNextLine(reader);
			do
			{
				// Account header
				var accountHeader = GetRowFromString(line, _lineNumber);
				transactionHeader.CurrentAccount = accountHeader.Row[1];
				transactionHeader.AccountCurrencyCode = accountHeader.Row[2];
				transactionHeader.DecimalPlaces = GetDecimalPlacesForCurrency(transactionHeader.AccountCurrencyCode);

				// Skip lines with code 88 if exist
				line = ReadAdditionalText(reader, out string _);

				if (!string.IsNullOrEmpty(line))
				{
					// Transactions
					line = ProcessTransactions(reader, line, transactionHeader, table, fields);
				}

				// Account trailer
				var row = GetRowFromString(line, _lineNumber);
				if (row.Code != BAIRecordType.AccountTrailer)
					throw new FileContentValidationException(Messages.UnexpectedCode, _lineNumber, _file.Name, row.Row[0]);
				line = ReadNextLine(reader);
			}
			while (!reader.EndOfStream && StartsWithCode(line, BAIRecordType.AccountAndSummary));
			return line;
		}

		private string ProcessGroups(StreamReader reader, BAITransactionHeader transactionHeader, PXSYTable table, List<SchemaFieldInfo> fields)
		{
			string line = ReadNextLine(reader);
			if (!StartsWithCode(line, BAIRecordType.GroupHeader))
				return line;
			do
			{
				// Group header
				var groupHeader = GetRowFromString(line, _lineNumber);
				DateTime currentDate = ValidateGroupHeader(groupHeader.Code, groupHeader.Row, line, _lineNumber);
				transactionHeader.CurrentDate = currentDate;
				if (reader.EndOfStream) ThrowWrongFileFormatException();

				// Groups of data with the same account
				line = ProcessAccounts(reader, transactionHeader, table, fields);

				// Group trailer
				var row = GetRowFromString(line, _lineNumber);
				if (row.Code != BAIRecordType.GroupTrailer)
					throw new FileContentValidationException(Messages.UnexpectedCode, _lineNumber, _file.Name, row.Row[0]);
				line = ReadNextLine(reader);
			}
			while (!reader.EndOfStream && StartsWithCode(line, BAIRecordType.GroupHeader));
			return line;
		}

		private bool ValidateFile()
		{
			using (StreamReader reader = new StreamReader(new MemoryStream(_file.BinData), Encoding.UTF8))
			{
				_lineNumber = 0;

				var line = ReadNextLine(reader);
				if (!StartsWithCode(line, BAIRecordType.FileHeader))
				{
					return false;
				}

				line = ReadNextLine(reader);
				if (StartsWithCode(line, BAIRecordType.FileTrailer))
				{
					return ValidateFileTrailer(line, 0, _lineNumber);
				}
				if (!StartsWithCode(line, BAIRecordType.GroupHeader))
				{
					return false;
				}

				line = ReadNextLine(reader);
				if (!StartsWithCode(line, BAIRecordType.AccountAndSummary))
				{
					return false;
				}

				long groupCount = 1;

				do
				{
					line = ReadNextLine(reader);

					if (StartsWithCode(line, BAIRecordType.GroupHeader))
					{
						++groupCount;
					}
				}
				while (!reader.EndOfStream);

				return ValidateFileTrailer(line, groupCount, _lineNumber);
			}
		}

		private bool ValidateFileTrailer(string line, long groupCount, long lineCount)
		{
			var row = GetRowFromString(line, lineCount);

			return row.Code == BAIRecordType.FileTrailer
				&& row.Row.Length >= 4
				&& long.TryParse(row.Row[2], out long fileGroupCount)
				&& fileGroupCount == groupCount
				&& long.TryParse(row.Row[3], out long fileLineCount)
				&& fileLineCount == lineCount;
		}

		private bool StartsWithCode(string str, int code)
		{
			return str?.StartsWith(code.ToString("00")) ?? false;
		}
	}
}

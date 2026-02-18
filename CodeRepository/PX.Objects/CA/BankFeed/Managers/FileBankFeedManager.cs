using PX.Api;
using PX.Common;
using PX.Data;
using PX.Data.Wiki.ExternalFiles;
using PX.Objects.CA.BankFeed.DataSync;
using PX.Objects.CA.GraphExtensions;
using PX.SM;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SMFileInfo = PX.SM.FileInfo;

namespace PX.Objects.CA.BankFeed
{
	public abstract class FileBankFeedManager
	{
		const string incorrectDrCr = "incorrectDrCr";
		const string zeroAmount = "zeroAmount";
		const string returnedTrans = "returnedTrans";

		private readonly static (string, string)[] requiredFieldsAmtInSameCol = new[]
		{
			(CABankFeedMappingTarget.AccountName, Messages.AccountName),
			(CABankFeedMappingTarget.TransactionID, Messages.TransactionID),
			(CABankFeedMappingTarget.Date, Messages.TranDate),
			(CABankFeedMappingTarget.Amount, Messages.Amount),
			(CABankFeedMappingTarget.Name, Messages.TranDesc),
		};

		private readonly static (string, string)[] requiredFieldsAmtInDiffCols = new[]
		{
			(CABankFeedMappingTarget.AccountName, Messages.AccountName),
			(CABankFeedMappingTarget.TransactionID, Messages.TransactionID),
			(CABankFeedMappingTarget.Date, Messages.TranDate),
			(CABankFeedMappingTarget.CreditAmount, Messages.CreditAmount),
			(CABankFeedMappingTarget.DebitAmount, Messages.DebitAmount),
			(CABankFeedMappingTarget.Name, Messages.TranDesc),
		};

		private readonly static (string, string)[] requiredFieldsAmtTypeDependsOnVal = new[]
		{
			(CABankFeedMappingTarget.AccountName, Messages.AccountName),
			(CABankFeedMappingTarget.TransactionID, Messages.TransactionID),
			(CABankFeedMappingTarget.Date, Messages.TranDate),
			(CABankFeedMappingTarget.Amount, Messages.Amount),
			(CABankFeedMappingTarget.DebitCreditParameter, Messages.DebitCreditParameter),
			(CABankFeedMappingTarget.Name, Messages.TranDesc),
		};

		private readonly static (string, string)[] optionalFields = new[]
		{
			(CABankFeedMappingTarget.CardNumber, Messages.CardNumber),
			(CABankFeedMappingTarget.ExtRefNbr, Messages.ExtRefNbr),
			(CABankFeedMappingTarget.UserDesc, Messages.UserDesc),
			(CABankFeedMappingTarget.InvoiceInfo, Messages.InvoiceNbr),
			(CABankFeedMappingTarget.PayeeName, Messages.PayeePayer),
			(CABankFeedMappingTarget.TranCode, Messages.TranCode)
		};

		private readonly static HashSet<string> requiredFieldsForMapping = new HashSet<string> {
			CABankFeedMappingTarget.AccountName,
			CABankFeedMappingTarget.TransactionID,
			CABankFeedMappingTarget.Date,
			CABankFeedMappingTarget.Amount,
			CABankFeedMappingTarget.Name,
			CABankFeedMappingTarget.DebitAmount,
			CABankFeedMappingTarget.CreditAmount,
			CABankFeedMappingTarget.DebitCreditParameter
		};

		private readonly static (string, string)[] availableCorpCardFilters = new[] {
			(CABankFeedMatchField.Empty, CABankFeedMatchField.EmptyLabel),
			(CABankFeedMatchField.UserDesc, Messages.UserDesc),
			(CABankFeedMatchField.CardNumber, Messages.CardNumber),
			(CABankFeedMatchField.PayerName, Messages.PayeePayer)
		};

		private readonly static (string, string)[] availableExpenseReceiptFilters = new[] {
			(CABankFeedMatchField.Name, Messages.Name),
		};

		public string GetAmountFormat(CABankFeed bankFeed) => PredefinedAmountFormat ?? bankFeed.FileAmountFormat;
		public virtual (string, string)[] AvailableFieldsForMapping(CABankFeed bankFeed)
		{
			(string, string)[] requiredFields = new (string, string)[0];
			var amountFormat = GetAmountFormat(bankFeed);

			if (amountFormat == CABankFeedFileAmountFormat.SameColumn)
			{
				requiredFields = requiredFieldsAmtInSameCol;
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DifferentColumns)
			{
				requiredFields = requiredFieldsAmtInDiffCols;
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				requiredFields = requiredFieldsAmtTypeDependsOnVal;
			}

			var ret = new (string, string)[requiredFields.Length + optionalFields.Length];
			requiredFields.CopyTo(ret, 0);
			optionalFields.CopyTo(ret, requiredFields.Length);
			return ret;
		}
		public virtual Dictionary<string, string> DefaultFieldMapping => new Dictionary<string, string> { };

		public virtual (string, string)[] AvailableCorpCardFilters => availableCorpCardFilters;

		public virtual (string, string)[] AvailableExpenseReceiptFilters => availableExpenseReceiptFilters;

		public virtual HashSet<string> ReqiredFieldsForMapping => requiredFieldsForMapping;

		public virtual bool CanChangeRequiredFieldsMapping => true;

		public virtual string PredefinedAmountFormat => null;

		public virtual bool NeedDataSample => true;

		public abstract string FileFormat { get; }

		protected Dictionary<string, CABankFeedFieldMapping> _mapping;

		private readonly SyFormulaProcessor _formulaProcessor = new SyFormulaProcessor();

		private string _currentFileName;

		private CABankFeed _currentBankFeed;

		private PXGraph _importGraph;

		public virtual void SynchronizeFolder(CABankFeed bankFeed)
		{
			using (PXTransactionScope scope = new PXTransactionScope())
			{
				var providerId = bankFeed.ProviderID.Value;
				var storedFiles = GetAttachedFiles(providerId);
				var newFiles = SyncFolder(bankFeed, storedFiles);
				SetCurrentFileForBankFeedDetails(bankFeed, storedFiles, newFiles);
				scope.Complete();
			}
		}

		public virtual IEnumerable<BankFeedTransaction> GetTransactions(LoadTransactionsData input, CABankFeed bankFeed)
		{
			var providerId = bankFeed.ProviderID.Value;
			var detail = input.Details[0];
			_currentBankFeed = bankFeed;

			if (detail.FileDateTime == null)
			{
				yield break;
			}

			var files = GetNextFilesInSequence(providerId, detail.FileDateTime.Value);
			var mapping = GetMapping(bankFeed);
			_mapping = mapping.Distinct(i => i.TargetField).ToDictionary(i => i.TargetField, i => i);

			foreach (var file in files)
			{
				var list = new List<BankFeedTransaction>();
				var curFile = file.Item2;
				var curRev = file.Item1;

				if (curRev.FileID == detail.FileID && curRev.FileRevisionID == detail.FileRevisionID
					&& detail.RetrievalStatus == CABankFeedRetrievalStatus.Success)
				{
					continue;
				}

				if (curRev.FileID != detail.FileID || curRev.FileRevisionID != detail.FileRevisionID)
				{
					detail.FileID = curRev.FileID;
					detail.FileRevisionID = curRev.FileRevisionID;
					detail.FileDateTime = curRev.CreatedDateTime;
					detail.RetrievalStatus = CABankFeedRetrievalStatus.None;
					detail.RetrievalDate = null;

					UpdateBankFeedDetail(detail);
					PersistBankFeedDetails();
				}

				IEnumerable<BankFeedTransaction> transFromFile = Enumerable.Empty<BankFeedTransaction>();
				try
				{
					transFromFile = GetTransactionsFromFile(input, file);
				}
				catch (FileContentValidationException)
				{
					var newFileRevision = files.Where(i => i.Item2.Name == file.Item2.Name
						&& i.Item1.CreatedDateTime > file.Item1.CreatedDateTime).LastOrDefault();

					if (newFileRevision == null)
					{
						var fileFromSharedFolder = GetSharedFolderFiles(_currentBankFeed)
							.Where(i => i.FileName == file.Item2.Name).FirstOrDefault();
						if (fileFromSharedFolder == null)
						{
							continue;
						}
						throw;

					}
					transFromFile = GetTransactionsFromFile(input, newFileRevision);
				}

				foreach (var retTran in transFromFile.OrderBy(i => i.Date))
				{
					yield return retTran;
				}
			}
			yield break;
		}

		public virtual IEnumerable<BankFeedTransaction> GetTransactions(LoadTransactionsData data, CABankFeed bankFeed, BankFeedFile file)
		{
			const string inContext = "InContext";
			_currentBankFeed = bankFeed;
			_mapping = GetMapping(bankFeed).Distinct(i => i.TargetField).ToDictionary(i => i.TargetField, i => i);
			var fileExchange = GetExchanger(bankFeed.FolderLogin, bankFeed.FolderPassword, bankFeed.SshCertificateName);
			var downloadedFile = fileExchange.Download(bankFeed.FolderPath + "/" + file.FileName);

			var fileInfo = new SMFileInfo(file.FileName, null, downloadedFile);

			var res = CreateProviderWithParams(file.FileName, new PXSYParameter[] { new PXSYParameter(inContext, "true") });
			var provider = res.Item1;
			var fields = res.Item3;

			PXSYTable rowsFromFile;
			try
			{
				PXContext.SetSlot(inContext, fileInfo);
				var fieldNames = fields.Select(i => i.Name).ToArray();
				rowsFromFile = provider.Import(null, fieldNames, new PXSYFilterRow[0], null,
					PXSYSyncTypes.Full);
			}
			finally
			{
				PXContext.SetSlot(inContext, null);
			}
			_currentFileName = file.FileName;
			var transactions = GetTransactionsFromFile(data, rowsFromFile);

			if (data.TransactionsOrder == LoadTransactionsData.Order.DescDate)
			{
				return transactions.OrderByDescending(i => i.Date);
			}
			if (data.TransactionsOrder == LoadTransactionsData.Order.AscDate)
			{
				return transactions.OrderBy(i => i.Date);
			}
			return transactions;
		}

		private string ProviderName (string id, string[] extensions)
		{
			if (extensions.Length == 1)
				return $"Bank Feed {id} ({extensions[0]})";

			return $"Bank Feed {id}";
		}
		public virtual void SetUpDataProvider(CABankFeed bankFeed)
		{
			var providerType = GetProviderTypeAndFileExtension();

			Tuple<IFileExchange, IEnumerable<ExternalFileInfo>> sharedFolderFiles = null;
			if (NeedDataSample)
			{		
				try
				{
					sharedFolderFiles = GetSharedFolderFiles(bankFeed, providerType.Extensions);
				}
				catch
				{
					throw new PXException(Messages.CannotGetAccessToSharedFolder, bankFeed.FolderPath);
				}
			}

			var syProviderName = ProviderName(bankFeed.BankFeedID, providerType.Extensions);
			var syProviderGraph = GetSyProviderGraph();
			syProviderGraph.Providers.Current = syProviderGraph.Providers.Search<SYProvider.name>(syProviderName);
			var curProvider = syProviderGraph.Providers.Current;

			Guid providerGuid;
			if (curProvider != null)
			{
				providerGuid = UseExistingDataProvider(syProviderGraph);
			}
			else
			{
				providerGuid = CreateDataProvider(syProviderGraph, bankFeed, sharedFolderFiles);
			}
			var bankFeedGraph = GetBankFeedGraph(bankFeed);
			bankFeed = bankFeedGraph.BankFeed.Current;
			if (providerGuid != null && bankFeed.ProviderID != providerGuid)
			{
				bankFeed.ProviderID = providerGuid;
				bankFeed.Status = CABankFeedStatus.SetupRequired;
				bankFeedGraph.BankFeed.Update(bankFeed);

				var graphExt = bankFeedGraph.GetExtension<CABankFeedMaintFile>();
				graphExt.ClearCurrentFileId();
				graphExt.ClearFileFieldsMapping();
				graphExt.AddFileFieldsMapping(bankFeed);
				bankFeedGraph.Save.Press();
			}
		}

		public virtual void CheckConnection(CABankFeed bankFeed)
		{
			var providerType = GetProviderTypeAndFileExtension();
			GetSharedFolderFiles(bankFeed, providerType.Extensions);
		}

		public virtual IEnumerable<BankFeedFile> GetSharedFolderFiles(CABankFeed bankFeed)
		{
			var providerType = GetProviderTypeAndFileExtension();
			var res = GetSharedFolderFiles(bankFeed, providerType.Extensions);

			var timeZone = LocaleInfo.GetTimeZone();
			return res.Item2.Select(i => new BankFeedFile()
			{
				FileName = i.Name,
				UploadDate = PXTimeZoneInfo.ConvertTimeFromUtc(i.Date, timeZone)
			}).ToList();
		}

		public void SetImportGraph(PXGraph graph)
		{
			_importGraph = graph;
		}

		protected virtual void SetValue(string mappingTarget, PXSYRow fileRow, BankFeedTransaction tran, Action<BankFeedTransaction, decimal?> setValue)
		{
			if (_mapping.ContainsKey(mappingTarget))
			{
				var mappingRow = _mapping[mappingTarget];
				if (mappingRow.Active == true)
				{
					var strVal = GetEvaluatedValue(mappingRow, fileRow);
					if (!string.IsNullOrEmpty(strVal))
					{
						decimal decimalVal;
						try
						{
							decimalVal = ParseDecimal(strVal);
						}
						catch (FormatException)
						{
							var newEx = new FileContentValidationException(Messages.CannotGetDecimalValue, strVal,
								_currentFileName, tran.TransactionID);
							throw newEx;
						}
						setValue(tran, decimalVal);
					}
				}
			}
		}

		protected virtual void SetValue(string mappingTarget, PXSYRow fileRow, BankFeedTransaction tran, Action<BankFeedTransaction, DateTime?> setValue)
		{
			if (_mapping.ContainsKey(mappingTarget))
			{
				var mappingRow = _mapping[mappingTarget];
				if (mappingRow.Active == true)
				{
					var strVal = GetEvaluatedValue(mappingRow, fileRow);
					if (!string.IsNullOrEmpty(strVal))
					{
						DateTime date;
						try
						{
							date = ParseDateTime(strVal);
						}
						catch (FormatException)
						{
							var newEx = new FileContentValidationException(Messages.CannotGetDateValue, strVal,
								_currentFileName, tran.TransactionID);
							throw newEx;
						}
						setValue(tran, date);
					}
				}
			}
		}

		protected virtual void SetValue(string mappingTarget, PXSYRow fileRow, BankFeedTransaction tran, Action<BankFeedTransaction, string> setValue)
		{
			if (_mapping.ContainsKey(mappingTarget))
			{
				var mappingRow = _mapping[mappingTarget];
				if (mappingRow.Active == true)
				{
					var strVal = GetEvaluatedValue(mappingRow, fileRow);
					setValue(tran, strVal);
				}
			}
		}
		
		protected virtual DateTime ParseDateTime(string strDate)
		{
			return Convert.ToDateTime(strDate);
		}

		protected virtual decimal ParseDecimal(string strDecimal)
		{
			return Convert.ToDecimal(strDecimal);
		}

		protected virtual IEnumerable<BankFeedTransaction> GetTransactionsFromFile(
			LoadTransactionsData input, Tuple<UploadFileRevision, UploadFile> storedFile)
		{
			var file = storedFile.Item2;
			var fileRev = storedFile.Item1;
			var fileName = file.Name;
			var revision = fileRev.FileRevisionID.Value;

			var res = CreateProviderWithParams(fileName);
			var provider = res.Item1;
			var providerObj = res.Item2;
			var fields = res.Item3;
			var fieldNames = fields.Select(i => i.Name).ToArray();

			var transFromFile = provider.Import(providerObj.Name, fieldNames, new PXSYFilterRow[0], (revision - 1).ToString(),
				PXSYSyncTypes.Incremental_NewOnly);

			_currentFileName = file.Name;
			return GetTransactionsFromFile(input, transFromFile);
		}

		protected virtual void ValidateAndSetAmount(LoadTransactionsData input, PXSYRow fileRow, BankFeedTransaction tran)
		{
			var testMode = input.TestMode;
			var bankFeed = _currentBankFeed;
			var amountFormat = GetAmountFormat(bankFeed);

			if (amountFormat == CABankFeedFileAmountFormat.SameColumn)
			{
				SetValue(CABankFeedMappingTarget.Amount, fileRow, tran, (o, i) => o.Amount = i);
				if (!testMode)
				{
					ValidateAmountFromSameColumn(tran);
				}
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DifferentColumns)
			{
				SetValue(CABankFeedMappingTarget.CreditAmount, fileRow, tran, (o, i) => o.CreditAmount = i);
				SetValue(CABankFeedMappingTarget.DebitAmount, fileRow, tran, (o, i) => o.DebitAmount = i);
				if (!testMode)
				{
					ValidateAmountFromDifferentColumns(tran);
				}
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				SetValue(CABankFeedMappingTarget.Amount, fileRow, tran, (o, i) => o.Amount = i);
				SetValue(CABankFeedMappingTarget.DebitCreditParameter, fileRow, tran, (o, i) => o.DebitCreditParameter = i);
				if (!input.TestMode)
				{
					ValidateAmountDependsOnParameter(tran);
				}
			}
		}

		protected virtual IEnumerable<BankFeedTransaction> GetTransactionsFromFile(LoadTransactionsData input, PXSYTable transFromfile)
		{
			string accountId = null;
			var testMode = input.TestMode;
			var list = new List<BankFeedTransaction>();
			var transCounters = new Dictionary<string, int>();

			if (input.Details != null && input.Details[0] != null)
			{
				accountId = input.Details[0].AccountID;
				if (accountId != null)
				{
					accountId = accountId.Trim().ToLowerInvariant();
				}
			}

			var startDate = input.StartDate;
			var maxTranFromFile = startDate;
			foreach (var fileRow in transFromfile.Rows)
			{
				var tran = new BankFeedTransaction();
				tran.Pending = false;
				SetValue(CABankFeedMappingTarget.AccountName, fileRow, tran, (o, i) => o.AccountID = i);
				var accountIdFromFile = tran.AccountID?.Trim().ToLowerInvariant();
				if (!testMode && accountId != accountIdFromFile) continue;

				if (IgnoreAndWriteToLogIfNeeded(input, fileRow, transCounters)) continue;

				SetValue(CABankFeedMappingTarget.TransactionID, fileRow, tran, (o, i) => o.TransactionID = i);

				if (!testMode && string.IsNullOrEmpty(tran.TransactionID))
				{
					ThrowFieldIsEmptyException(CABankFeedMappingTarget.TransactionID, tran);
				}

				SetValue(CABankFeedMappingTarget.Date, fileRow, tran, (o, i) => o.Date = i);
				if (!testMode && tran.Date == null)
				{
					ThrowFieldIsEmptyException(CABankFeedMappingTarget.Date, tran);
				}
				if (tran.Date < startDate && !input.IgnoreDates) continue;

				ValidateAndSetAmount(input, fileRow, tran);
				
				SetValue(CABankFeedMappingTarget.AccountName, fileRow, tran, (o, i) => o.AccountName = i);
				SetValue(CABankFeedMappingTarget.Name, fileRow, tran, (o, i) => o.Name = i);
				SetValue(CABankFeedMappingTarget.CardNumber, fileRow, tran, (o, i) => o.CardNumber = i);
				SetValue(CABankFeedMappingTarget.ExtRefNbr, fileRow, tran, (o, i) => o.ExtRefNbr = i);
				SetValue(CABankFeedMappingTarget.UserDesc, fileRow, tran, (o, i) => o.UserDesc = i);
				SetValue(CABankFeedMappingTarget.InvoiceInfo, fileRow, tran, (o, i) => o.InvoiceInfo = i);
				SetValue(CABankFeedMappingTarget.PayeeName, fileRow, tran, (o, i) => o.PayeeName = i);
				SetValue(CABankFeedMappingTarget.TranCode, fileRow, tran, (o, i) => o.TranCode = i);

				if (tran.Date > maxTranFromFile)
				{
					maxTranFromFile = tran.Date.Value;
				}

				UpdateCounter(returnedTrans, transCounters);
				if ((tran.Amount ?? 0) + (tran.DebitAmount ?? 0) + (tran.CreditAmount ?? 0) == 0)
				{
					UpdateCounter(zeroAmount, transCounters);
				}

				list.Add(tran);
			}
			input.StartDate = maxTranFromFile;

			WriteParsingResultsToLog(accountId, transCounters);

			return list;
		}

		protected virtual SYProviderMaint GetSyProviderGraph()
		{
			var graph = PXGraph.CreateInstance<SYProviderMaint>();
			return graph;
		}

		protected virtual PXGraph GetImportGraph()
		{
			if (_importGraph == null)
			{
				_importGraph = PXGraph.CreateInstance<CABankFeedImport>();
			}
			return _importGraph;
		}

		protected virtual CABankFeedMaint GetBankFeedGraph(CABankFeed bankFeed)
		{
			var graph = PXGraph.CreateInstance<CABankFeedMaint>();
			if (bankFeed?.BankFeedID != null)
			{
				graph.BankFeed.Current = PXSelect<CABankFeed, Where<CABankFeed.bankFeedID, Equal<Required<CABankFeed.bankFeedID>>>>
					.Select(graph, bankFeed.BankFeedID);
			}
			return graph;
		}

		protected virtual List<PXSYParameter> GetProviderParams(Guid providerId, string filename)
		{
			var ret = new List<PXSYParameter>();
			var result = PXSelect<SYProviderParameter,
				Where<SYProviderParameter.providerID, Equal<Required<SYProvider.providerID>>>>
				.Select(GetImportGraph(), providerId).RowCast<SYProviderParameter>();

			foreach (var item in result)
			{
				if (item.Name == "FileName")
				{
					ret.Add(new PXSYParameter(item.Name, filename));
				}
				else
				{
					ret.Add(new PXSYParameter(item.Name, item.Value));
				}
			}

			return ret;
		}

		protected virtual SYProvider GetSyProvider(Guid providerId)
		{
			return PXSelect<SYProvider, Where<SYProvider.providerID, Equal<Required<SYProvider.providerID>>>>
				.Select(GetImportGraph(), providerId);
		}

		protected virtual IEnumerable<SYProviderField> GetProviderFields(Guid providerId, string objectName)
		{
			return PXSelect<SYProviderField,
				Where<SYProviderField.providerID, Equal<Required<SYProviderField.providerID>>,
					And<SYProviderField.objectName, Equal<Required<SYProviderField.objectName>>,
					And<SYProviderField.isActive, Equal<True>>>>,
				OrderBy<Asc<SYProviderField.lineNbr>>>
				.Select(GetImportGraph(), providerId, objectName).RowCast<SYProviderField>();
		}

		protected virtual SYProviderObject GetProviderObject(Guid providerId)
		{
			return PXSelect<SYProviderObject,Where<SYProviderObject.providerID, Equal<Required<SYProviderObject.providerID>>>,
				OrderBy<Asc<SYProviderObject.lineNbr>>>.Select(GetImportGraph(), providerId);
		}

		protected virtual IEnumerable<Tuple<UploadFileRevision, UploadFile>> GetAttachedFiles(Guid providerId)
		{
			var ret = new List<Tuple<UploadFileRevision, UploadFile>>();
			foreach (PXResult<UploadFileRevision, UploadFile> file in PXSelectJoin<UploadFileRevision,
				InnerJoin<UploadFile, On<UploadFileRevision.fileID, Equal<UploadFile.fileID>>,
				InnerJoin<NoteDoc, On<UploadFile.fileID, Equal<NoteDoc.fileID>>,
				InnerJoin<SYProvider, On<NoteDoc.noteID, Equal<SYProvider.noteID>>>>>,
				Where<SYProvider.providerID, Equal<Required<SYProvider.providerID>>>,
				OrderBy<Desc<UploadFileRevision.createdDateTime>>>.Select(GetImportGraph(), providerId))
			{
				ret.Add(new Tuple<UploadFileRevision, UploadFile>(file, (UploadFile)file));
			}
			return ret;
		}

		protected virtual IEnumerable<Tuple<UploadFileRevision, UploadFile>> GetNextFilesInSequence(Guid providerId, DateTime startDate)
		{
			foreach (PXResult<UploadFileRevision, UploadFile> file in PXSelectJoin<UploadFileRevision,
				InnerJoin<UploadFile, On<UploadFileRevision.fileID, Equal<UploadFile.fileID>>,
				InnerJoin<NoteDoc, On<UploadFile.fileID, Equal<NoteDoc.fileID>>,
				InnerJoin<SYProvider, On<NoteDoc.noteID, Equal<SYProvider.noteID>>>>>,
				Where<SYProvider.providerID, Equal<Required<SYProvider.providerID>>,
					And<UploadFileRevision.createdDateTime, GreaterEqual<Required<UploadFileRevision.createdDateTime>>>>,
				OrderBy<Asc<UploadFileRevision.createdDateTime>>>
				.Select(GetImportGraph(), providerId, startDate))
			{
				yield return new Tuple<UploadFileRevision, UploadFile>(file, (UploadFile)file);
			}
		}

		protected virtual IEnumerable<CABankFeedFieldMapping> GetMapping(CABankFeed bankFeed)
		{
			return PXSelect<CABankFeedFieldMapping,
				Where<CABankFeedFieldMapping.bankFeedID, Equal<Required<CABankFeedFieldMapping.bankFeedID>>>>
				.Select(GetImportGraph(), bankFeed.BankFeedID).RowCast<CABankFeedFieldMapping>();
		}

		protected virtual IEnumerable<CABankFeedDetail> GetBankFeedDetailByBankFeedId(string bankFeedId)
		{
			foreach (CABankFeedDetail item in PXSelectJoin<CABankFeedDetail,
				InnerJoin<CABankFeed, On<CABankFeedDetail.bankFeedID, Equal<CABankFeed.bankFeedID>>,
				InnerJoin<CashAccount, On<CashAccount.cashAccountID, Equal<CABankFeedDetail.cashAccountID>>>>,
				Where<CABankFeed.status, Equal<CABankFeedStatus.active>,
					And<CABankFeed.bankFeedID, Equal<Required<CABankFeed.bankFeedID>>>>>.Select(GetImportGraph(), bankFeedId))
			{
				yield return item;
			}
		}

		protected virtual IFileExchange GetExchanger(string login, string password)
		{
			return GetExchanger(login, password, null);
		}

		protected virtual IFileExchange GetExchanger(string login, string password, string sshCertificateName)
		{
			SMFileInfo sshCertificate = null;
			string sshPassword = null;

			if (!string.IsNullOrEmpty(sshCertificateName))
			{
				(sshCertificate, sshPassword) = GetSshCetificate(sshCertificateName);
			}

			return FileExchangeHelper.GetExchanger(Codes.ExchangeSFTPCode, login, password, sshCertificate, sshPassword);
		}

		protected abstract (string ProviderType, string[] Extensions) GetProviderTypeAndFileExtension();

		private void SetCurrentFileForBankFeedDetails(
			CABankFeed bankFeed,
			IEnumerable<Tuple<UploadFileRevision, UploadFile>> storedFilesBeforeSync,
			IEnumerable<Tuple<UploadFileRevision, UploadFile>> newFilesAfterSync)
		{
			var firstNewFile = newFilesAfterSync.FirstOrDefault();
			var activeFeedAccounts = GetBankFeedDetailByBankFeedId(bankFeed.BankFeedID);
			var needPersist = false;
			var newIntegration = activeFeedAccounts.All(i => i.FileDateTime == null)
				&& storedFilesBeforeSync.GroupBy(i => i.Item1.FileID).Count() == 1;
			if (newIntegration)
			{
				var storedFile = storedFilesBeforeSync.LastOrDefault();
				var fileRev = storedFile.Item1;
				foreach (var item in activeFeedAccounts)
				{
					needPersist = true;
					item.FileID = fileRev.FileID;
					item.FileDateTime = fileRev.CreatedDateTime;
					item.FileRevisionID = fileRev.FileRevisionID;
					item.RetrievalStatus = CABankFeedRetrievalStatus.None;
					item.RetrievalDate = null;
					UpdateBankFeedDetail(item);
				}
			}
			else if (firstNewFile != null)
			{
				var fileRev = firstNewFile.Item1;
				foreach (var item in activeFeedAccounts.Where(i => i.FileDateTime == null))
				{
					needPersist = true;
					item.FileID = fileRev.FileID;
					item.FileRevisionID = fileRev.FileRevisionID;
					item.FileDateTime = fileRev.CreatedDateTime;
					item.RetrievalStatus = CABankFeedRetrievalStatus.None;
					item.RetrievalDate = null;
					UpdateBankFeedDetail(item);
				}
			}

			if (needPersist)
			{
				PersistBankFeedDetails();
			}
		}

		private IEnumerable<Tuple<UploadFileRevision, UploadFile>> SyncFolder(CABankFeed bankFeed,
			IEnumerable<Tuple<UploadFileRevision, UploadFile>> storedFiles)
		{
			IEnumerable<Tuple<UploadFileRevision, UploadFile>> ret = Enumerable.Empty<Tuple<UploadFileRevision, UploadFile>>();
			var providerType = GetProviderTypeAndFileExtension();
			var sharedFolderFiles = GetSharedFolderFiles(bankFeed, providerType.Extensions);

			var latestStoredFile = storedFiles.Select((e,i) => new { Value = e.Item1, Index = i })
				.Where(e => e.Value.OriginalTimestamp != null).FirstOrDefault();

			if (latestStoredFile != null)
			{
				var storedFilesWithMaxOriginalTs = storedFiles.Skip(latestStoredFile.Index)
					.TakeWhile(e => e.Item1.OriginalTimestamp == latestStoredFile.Value.OriginalTimestamp)
					.Select(i => i.Item2.Name).ToHashSet();

				var dateTime = latestStoredFile.Value.OriginalTimestamp;
				var newFilesFromSharedFolder = sharedFolderFiles.Item2
					.Where(i => i.Date > dateTime
					|| (i.Date == dateTime && !storedFilesWithMaxOriginalTs.Contains(i.Name)))
					.OrderBy(i => i.Date);

				if (newFilesFromSharedFolder.Count() > 0)
				{
					ret = SaveNewFiles(bankFeed, sharedFolderFiles.Item1, newFilesFromSharedFolder);
				}
			}
			else
			{
				if (sharedFolderFiles.Item2.Count() > 0)
				{
					var newFilesFromSharedFolder = sharedFolderFiles.Item2.OrderBy(i => i.Date);
					ret = SaveNewFiles(bankFeed, sharedFolderFiles.Item1, newFilesFromSharedFolder);
				}
			}

			return ret;
		}

		private Tuple<IPXSYProvider, SYProviderObject, SYProviderField[]> CreateProviderWithParams(string fileName,
			PXSYParameter[] additionalParams = null)
		{
			var providerId = _currentBankFeed.ProviderID.Value;
			var provider = CreateProvider(GetSyProvider(providerId));

			var parameters = GetProviderParams(providerId, fileName);
			if (additionalParams != null)
			{
				parameters.AddRange(additionalParams);
			}
			provider.SetParameters(parameters.ToArray());

			var providerObject = GetProviderObject(providerId);
			if (providerObject?.Name == null)
			{
				throw new PXException(ErrorMessages.FieldIsEmpty, nameof(SYProviderObject.Name));
			}

			var fields = GetProviderFields(providerId, providerObject.Name);
			return new Tuple<IPXSYProvider, SYProviderObject, SYProviderField[]>(provider, providerObject, fields.ToArray());
		}

		protected virtual IEnumerable<Tuple<UploadFileRevision, UploadFile>> SaveNewFiles(CABankFeed bankFeed, IFileExchange fileExchange, IEnumerable<ExternalFileInfo> newFiles)
		{
			var ret = new List<Tuple<UploadFileRevision, UploadFile>>();
			using (PXTransactionScope scope = new PXTransactionScope())
			{
				var fileGraph = PXGraph.CreateInstance<UploadFileMaintenance>();
				SYProvider curProvider = PXSelect<SYProvider, Where<SYProvider.providerID, Equal<Required<SYProvider.providerID>>>>
					.Select(fileGraph, bankFeed.ProviderID);
				if (curProvider == null)
				{
					throw new PXException(Messages.ProviderNotFound);
				}

				foreach (var file in newFiles)
				{
					var data = fileExchange.Download(file.FullName);
					var fileExt = Path.GetExtension(file.Name);
					var onlyName = Path.GetFileNameWithoutExtension(file.Name);
					var fileInfo = new SMFileInfo(file.Name, null, data);
					fileInfo.OriginalName = file.Name;

					if (!fileGraph.SaveFile(fileInfo, FileExistsAction.CreateVersion) || fileInfo.UID == null)
					{
						throw new PXException(Messages.FileCannotBeSaved, file.Name);
					}

					var screenId = PXSiteMap.Provider.FindSiteMapNodeByGraphType(typeof(CABankTransactionsImport).FullName)?.ScreenID;
					var savedFile = fileGraph.Files.Current;
					UploadFileMaintenance.UpdatePrimaryScreenId(savedFile.FileID, screenId);

					var revision = fileGraph.Revisions.Current;
					revision.OriginalTimestamp = file.Date;
					fileGraph.Revisions.Update(revision);

					PXNoteAttribute.SetFileNotes(fileGraph.Caches[typeof(SYProvider)], curProvider, fileInfo.UID.Value);

					fileGraph.Actions.PressSave();
					revision = fileGraph.Revisions.Current;
					savedFile = fileGraph.Files.Current;
					ret.Add(new Tuple<UploadFileRevision, UploadFile>(revision, savedFile));
				}
				scope.Complete();
			}
			return ret;
		}

		private string GetEvaluatedValue(CABankFeedFieldMapping mappingRow, PXSYRow fileRow)
		{
			var result = _formulaProcessor.Evaluate(mappingRow.SourceFieldOrValue, (string[] names) => {
				var value = fileRow[string.Join(".", names)];
				return value;
			}) as string;
			return result;
		}

		private void ValidateAmountFromSameColumn(BankFeedTransaction bankFeedTran)
		{
			if (bankFeedTran.Amount == null)
			{
				ThrowFieldIsEmptyException(nameof(bankFeedTran.Amount), bankFeedTran);
			}
		}

		private void ValidateAmountDependsOnParameter(BankFeedTransaction bankFeedTran)
		{
			var drCr = bankFeedTran.DebitCreditParameter;
			var amount = bankFeedTran.Amount;

			if (drCr == null)
			{
				ThrowFieldIsEmptyException(nameof(bankFeedTran.DebitCreditParameter), bankFeedTran);
			}

			if (amount == null)
			{
				ThrowFieldIsEmptyException(nameof(bankFeedTran.Amount), bankFeedTran);
			}

			if (amount < 0)
			{
				var tranId = bankFeedTran.TransactionID;
				var amtDisplayName = PXUIFieldAttribute.GetDisplayName(GetImportGraph().Caches[typeof(BankFeedTransaction)], nameof(bankFeedTran.Amount));
				throw new FileContentValidationException(Messages.AmountShouldBeNotNegative, amtDisplayName,
					tranId, _currentFileName);
			}

		}

		private void ValidateAmountFromDifferentColumns(BankFeedTransaction bankFeedTran)
		{
			var creditAmount = bankFeedTran.CreditAmount ?? 0;
			var debitAmount = bankFeedTran.DebitAmount ?? 0;
			var tranId = bankFeedTran.TransactionID;
			var creditDisplayName = PXUIFieldAttribute.GetDisplayName(GetImportGraph().Caches[typeof(BankFeedTransaction)], nameof(bankFeedTran.CreditAmount));
			var debitDisplayName = PXUIFieldAttribute.GetDisplayName(GetImportGraph().Caches[typeof(BankFeedTransaction)], nameof(bankFeedTran.DebitAmount));

			if (creditAmount != 0 && debitAmount != 0)
			{
				throw new FileContentValidationException(Messages.DebitAndCreditHaveValues, creditDisplayName, debitDisplayName,
					 tranId, _currentFileName);
			}

			if (creditAmount < 0)
			{
				throw new FileContentValidationException(Messages.AmountShouldBeNotNegative, creditDisplayName, tranId, _currentFileName);
			}
			
			if (debitAmount < 0)
			{
				throw new FileContentValidationException(Messages.AmountShouldBeNotNegative, debitDisplayName, tranId, _currentFileName);
			}
		}


		private bool IgnoreAndWriteToLogIfNeeded(LoadTransactionsData input, PXSYRow fileRow, Dictionary<string, int> transCounters)
		{
			string drCr = null;
			var bankFeed = _currentBankFeed;
			var amountFormat = GetAmountFormat(bankFeed);

			if (!input.TestMode && amountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				SetValue(CABankFeedMappingTarget.DebitCreditParameter, fileRow, null, (o, i) => drCr = i);
				var crLabel = bankFeed.CreditLabel.Trim().ToLowerInvariant();
				var drLabel = bankFeed.DebitLabel.Trim().ToLowerInvariant();
				drCr = drCr.Trim().ToLowerInvariant();
				if (drCr != null && drCr != drLabel && drCr != crLabel)
				{
					UpdateCounter(incorrectDrCr, transCounters);
					return true;
				}
			}
			return false;
		}

		private void UpdateCounter(string key, Dictionary<string, int> transCounters)
		{
			if (transCounters.ContainsKey(key))
			{
				transCounters[key]++;
			}
			else
			{
				transCounters.Add(key, 1);
			}
		}

		private void WriteParsingResultsToLog(string accountId, Dictionary<string, int> transCounters)
		{
			int incorrectDrCrCnt;
			int zeroAmountCnt;
			int returnedTransCnt;

			transCounters.TryGetValue(incorrectDrCr, out incorrectDrCrCnt);		
			transCounters.TryGetValue(zeroAmount, out zeroAmountCnt);
			transCounters.TryGetValue(returnedTrans, out returnedTransCnt);

			PXTrace.WriteInformation($"Number of fetched transactions for the {accountId} account from {_currentFileName}: {returnedTransCnt + incorrectDrCrCnt}. " +
				$"Transactions with 0 amount: {zeroAmountCnt}. " +
				$"Other value in Receipt/Disbursement Property column: {incorrectDrCrCnt}");
		}

		private string GetMappingTargetName(string mappingTarget)
		{
			var mapping = AvailableFieldsForMapping(_currentBankFeed);
			return mapping.Where(i => i.Item1 == mappingTarget).Select(i => i.Item2).FirstOrDefault();
		}

		private void ThrowFieldIsEmptyException(string mappingTarget, BankFeedTransaction tran)
		{
			var mappingTargetName = GetMappingTargetName(mappingTarget);

			if (tran.TransactionID == null)
			{
				throw new FileContentValidationException(Messages.FieldCannotBeEmpty, mappingTargetName, _currentFileName);
			}
			else
			{
				throw new FileContentValidationException(Messages.FieldCannotBeEmptyErrorWithId, mappingTargetName, _currentFileName, tran.TransactionID);
			}
		}

		private IPXSYProvider CreateProvider(SYProvider provider)
		{
			IPXSYProvider providerObj = null;
			try
			{
				if (provider != null && !string.IsNullOrEmpty(provider.ProviderType))
				{
					Type providerType = System.Web.Compilation.PXBuildManager.GetType(provider.ProviderType, false);
					if (providerType != null)
					{
						providerObj = Activator.CreateInstance(providerType) as IPXSYProvider;
					}
				}
			}
			catch
			{
				throw new PXException(ErrorMessages.SYProviderNotFound);
			}

			if (providerObj == null)
			{
				throw new PXException(ErrorMessages.SYProviderNotFound);
			}
			return providerObj;
		}

		private Tuple<IFileExchange, IEnumerable<ExternalFileInfo>> GetSharedFolderFiles(CABankFeed bankFeed, string[] extensions)
		{
			try
			{
				var login = bankFeed.FolderLogin;
				var password = bankFeed.FolderPassword;
				var sshCertificateName = bankFeed.SshCertificateName;
				var path = bankFeed.FolderPath;
				var fileExchange = GetExchanger(login, password, sshCertificateName);
				var res = fileExchange.ListFiles(path).OrderByDescending(i => i.Date)
					.Where(i => {
						var ext = Path.GetExtension(i.Name);
						return ext != null && extensions.Contains(ext.ToLowerInvariant());
					}).ToList();
				return new Tuple<IFileExchange, IEnumerable<ExternalFileInfo>>(fileExchange, res);
			}
			catch (Exception ex)
			{
				throw new PXException(Messages.BankFeedTestConnectionError, ex.Message);
			}
		}

		private Guid UseExistingDataProvider(SYProviderMaint syProviderGraph)
		{
			var curProvider = syProviderGraph.Providers.Current;
			if (curProvider.IsActive == false)
			{
				curProvider.IsActive = true;
				syProviderGraph.Providers.Update(curProvider);
				syProviderGraph.Save.Press();
			}
			return curProvider.ProviderID.Value;
		}

		private Guid CreateDataProvider(SYProviderMaint syProviderGraph, CABankFeed bankFeed,
			Tuple<IFileExchange, IEnumerable<ExternalFileInfo>> folderData)
		{
			var providerType = GetProviderTypeAndFileExtension();

			using (var scope = new PXTransactionScope())
			{
				var syProvider = new SYProvider();
				syProvider.Name = ProviderName(bankFeed.BankFeedID, providerType.Extensions);
				syProvider = syProviderGraph.Providers.Insert(syProvider);
				syProvider.ProviderType = providerType.ProviderType;
				syProvider = syProviderGraph.Providers.Update(syProvider);

				if (NeedDataSample)
				{
					SaveDataSample(bankFeed, folderData, syProvider);
				}

				syProviderGraph.Save.Press();

				syProviderGraph.FillSchemaObjects.Press();
				var syObject = syProviderGraph.Objects.SelectSingle();
				if (syObject != null)
				{
					syObject.IsActive = true;
					syObject = syProviderGraph.Objects.Update(syObject);
				}

				syProviderGraph.Objects.Current = syObject;
				syProviderGraph.FillSchemaFields.Press();
				syProviderGraph.Save.Press();
				scope.Complete();
				return syProvider.ProviderID.Value;
			}
		}

		private void SaveDataSample(CABankFeed bankFeed, Tuple<IFileExchange, IEnumerable<ExternalFileInfo>> folderData, SYProvider syProvider)
		{
			var files = folderData.Item2;
			var fileExchange = folderData.Item1;
			var fileFormat = bankFeed.FileFormat;
			var folderPath = bankFeed.FolderPath;

			if (files.Count() == 0)
			{
				var fileFormatName = CABankFeedFileFormat.GetCABankFeedFileFormatName(fileFormat);
				throw new PXException(Messages.CannotFindFileSpecificFormat, fileFormatName, folderPath);
			}

			var file = files.LastOrDefault();
			var data = fileExchange.Download(file.FullName);
			var fileInfo = new SMFileInfo(file.Name, null, data);
			var fileGraph = PXGraph.CreateInstance<UploadFileMaintenance>();

			if (!fileGraph.SaveFile(fileInfo, FileExistsAction.CreateVersion) || fileInfo.UID == null)
			{
				throw new PXException(Messages.FileCannotBeSaved, file.Name);
			}

			var screenId = PXSiteMap.Provider.FindSiteMapNodeByGraphType(typeof(CABankTransactionsImport).FullName)?.ScreenID;
			var savedFile = fileGraph.Files.Current;
			UploadFileMaintenance.UpdatePrimaryScreenId(savedFile.FileID, screenId);

			var revision = fileGraph.Revisions.Current;
			revision.OriginalTimestamp = file.Date;
			fileGraph.Revisions.Update(revision);

			PXNoteAttribute.SetFileNotes(fileGraph.Caches[typeof(SYProvider)], syProvider, fileInfo.UID.Value);

			fileGraph.Actions.PressSave();
		}

		private void UpdateBankFeedDetail(CABankFeedDetail detail)
		{
			GetImportGraph().Caches[typeof(CABankFeedDetail)].Update(detail);
		}

		private void PersistBankFeedDetails()
		{
			var cache = GetImportGraph().Caches[typeof(CABankFeedDetail)];
			foreach (var updatedItem in cache.Updated)
			{
				cache.Persist(updatedItem, PXDBOperation.Update);
				cache.Persisted(false);
				PXTimeStampScope.PutPersisted(cache, updatedItem, PXDatabase.SelectTimeStamp());
			}
		}

		private (SMFileInfo, string) GetSshCetificate(string sshCertificateName)
		{
			SMFileInfo sshCertificate = null;
			CetrificateFile cf = null;

			if (!string.IsNullOrEmpty(sshCertificateName))
			{
				CertificateMaintenance graph = PXGraph.CreateInstance<CertificateMaintenance>();
				PXDBCryptStringAttribute.SetDecrypted<Certificate.password>(graph.CertificateFile.Cache, true);
				cf = graph.CertificateFile.Select(sshCertificateName);

				if (cf?.FileID != null)
				{
					UploadFileMaintenance fileAccessor = PXGraph.CreateInstance<UploadFileMaintenance>();
					sshCertificate = fileAccessor.GetFile(cf.FileID.Value);
				}

			}
			return (sshCertificate, cf?.Password);
		}
	}
}

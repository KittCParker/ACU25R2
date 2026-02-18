using PX.CCProcessingBase;
using PX.Common;
using PX.Data;
using PX.Objects.CA.BankFeed;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PX.Objects.CA.GraphExtensions
{
	public class CABankFeedImportFile : PXGraphExtension<CABankFeedImport>
	{
		public class LoadSpecificFileOptions
		{
			public string FileName { get; set; }

			public bool IgnoreDates { get; set; }
		}

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();

		[InjectDependency]
		internal Func<string, FileBankFeedManager> FileBankFeedManagerProvider
		{
			get;
			set;
		}

		internal LoadSpecificFileOptions LoadSpecificFile { get; set; }


		private FileBankFeedManager _fileBankFeedManager;

		/// Overrides <seealso cref="CABankFeedImport.GetTransHeaderForSingleMapping(BankFeedTransaction, CABankFeed, CABankFeedDetail, CABankTransactionsImport)"/>
		[PXOverride]
		public CABankTranHeader GetTransHeaderForSingleMapping(
			BankFeedTransaction tran, CABankFeed bankFeed,
			CABankFeedDetail bankFeedDetail, CABankTransactionsImport importGraph,
			Func<BankFeedTransaction, CABankFeed, CABankFeedDetail, CABankTransactionsImport, CABankTranHeader> base_GetTransHeaderForSingleMapping)
		{
			var res = base_GetTransHeaderForSingleMapping(tran, bankFeed, bankFeedDetail, importGraph);
			if (res != null || bankFeed.Type != CABankFeedType.File
				|| (LoadSpecificFile != null && LoadSpecificFile.IgnoreDates == false))
			{
				return res;
			}

			CABankTranHeader bankTranHeader = null;
			var headerFound = false;

			
			bankTranHeader = GetLatestBankTranHeaderWithTransByStartEndDate(bankFeedDetail.CashAccountID, tran.Date.Value, tran.Date.Value, importGraph);
			if(bankTranHeader != null)
			{
				importGraph.Header.Current = bankTranHeader;
				headerFound = true;
			}

			if (!headerFound)
			{
				bankTranHeader = GetLatestBankTranHeaderByStartEndDate(bankFeedDetail.CashAccountID, tran.Date.Value, tran.Date.Value, importGraph);
				if (bankTranHeader != null)
				{
					importGraph.Header.Current = bankTranHeader;
					headerFound = true;
				}
			}

			if (!headerFound)
			{
				var statementDates = Base.GetStatementDates(bankFeedDetail, tran.Date.Value);
				bankTranHeader = new CABankTranHeader();
				bankTranHeader.CashAccountID = bankFeedDetail.CashAccountID;
				bankTranHeader.DocDate = statementDates.EndDate;
				bankTranHeader.StartBalanceDate = statementDates.StartDate;
				bankTranHeader.EndBalanceDate = statementDates.EndDate;
				importGraph.Header.Insert(bankTranHeader);
			}
			return bankTranHeader;
		}

		/// Overrides <seealso cref="CABankFeedImport.BeforeImportTransactions(CABankFeed)"/>
		[PXOverride]
		public void BeforeImportTransactions(CABankFeed bankFeed,
			Action<CABankFeed> base_BeforeImportTransactions)
		{
			base_BeforeImportTransactions(bankFeed);
			if (bankFeed.Type == CABankFeedType.File)
			{
				var manager = GetSpecificFileManager(bankFeed);
				manager.SynchronizeFolder(bankFeed);
			}
		}

		/// Overrides <seealso cref="CABankFeedImport.GetTransactions(CABankFeed, IEnumerable{CABankFeedDetail}, DateTime)"/>
		[PXOverride]
		public async Task<IEnumerable<BankFeedTransaction>> GetTransactions(CABankFeed bankFeed, IEnumerable<CABankFeedDetail> details, DateTime startDate,
			Func<CABankFeed, IEnumerable<CABankFeedDetail>, DateTime, Task<IEnumerable<BankFeedTransaction>>> base_GetTransactions)
		{
			if (bankFeed.Type == CABankFeedType.File)
			{
				var bankFeedDet = details.First();
				var input = new LoadTransactionsData();
				input.StartDate = startDate;
				input.EndDate = PXTimeZoneInfo.Now;
				input.Details = new CABankFeedDetail[] { bankFeedDet };
				var manager = GetSpecificFileManager(bankFeed);

				if (LoadSpecificFile != null)
				{
					input.IgnoreDates = LoadSpecificFile.IgnoreDates;
					return manager.GetTransactions(input, bankFeed, new BankFeedFile() { FileName = LoadSpecificFile.FileName });
				}
				return await Task.FromResult(manager.GetTransactions(input, bankFeed));
			}
			else
			{
				return await base_GetTransactions(bankFeed, details, startDate);
			}
		}

		/// Overrides <seealso cref="CABankFeedImport.BeforeImportTransaction(BankFeedTransaction, CABankFeed, CABankFeedDetail)"/>
		[PXOverride]
		public void BeforeImportTransaction(BankFeedTransaction tran, CABankFeed bankFeed, CABankFeedDetail bankFeedDetail,
			Action<BankFeedTransaction, CABankFeed, CABankFeedDetail> base_BeforeImportTransaction)
		{
			if (bankFeed.Type == CABankFeedType.File)
			{
				SetTranAmountByFileAmountFormat(tran, bankFeed);
			}
			else
			{
				base_BeforeImportTransaction(tran, bankFeed, bankFeedDetail);
			}
		}

		/// Overrides <seealso cref="CABankFeedImport.AddBankTransactionToStatement(BankFeedTransaction, CABankFeed, CABankFeedDetail, CABankTransactionsImport)"/>
		[PXOverride]
		public CABankTran AddBankTransactionToStatement(BankFeedTransaction tran, CABankFeed bankFeed, CABankFeedDetail bankFeedDetail, CABankTransactionsImport importGraph,
			Func<BankFeedTransaction, CABankFeed, CABankFeedDetail, CABankTransactionsImport, CABankTran> base_AddBankTransactionToStatement)
		{
			if (bankFeed.Type == CABankFeedType.File)
			{
				CABankTran bankTran = null;
				try
				{
					var mappingRow = Base.GetBankFeedAccountMapByBankFeedId(bankFeed.BankFeedID)
						.Where(i => i.BankFeedID == bankFeedDetail.BankFeedID && i.LineNbr == bankFeedDetail.LineNbr).FirstOrDefault();
					bankTran = importGraph.Details.Insert();
					var cacheExt = PXCache<CABankTran>.GetExtension<CABankTranFeedSource>(bankTran);

					bankTran.ExtRefNbr = tran.TransactionID;
					bankTran.ExtTranID = tran.TransactionID;
					bankTran.TranDate = tran.Date;
					bankTran.TranDesc = tran.Name.Truncate(Common.Constants.TranDescLength512);
					bankTran.CuryCreditAmt = tran.Amount >= 0 ? tran.Amount : 0;
					bankTran.CuryDebitAmt = tran.Amount < 0 ? -1 * tran.Amount : 0;
					
					TransferMappedValuesFromFile(bankFeed, bankTran, tran);

					cacheExt.Source = bankFeed.Type;
					if (mappingRow != null)
					{

						cacheExt.BankFeedAccountMapID = mappingRow.BankFeedAccountMapID;
					}
					importGraph.Details.Update(bankTran);
					var bankTranHeader = importGraph.Header.Current;
					bankTranHeader.CuryEndBalance = bankTranHeader.CuryDetailsEndBalance;

					importGraph.Header.Update(bankTranHeader);
					importGraph.Persist();

					return bankTran;
				}
				catch
				{
					if (bankTran != null)
					{
						importGraph.Details.Cache.Remove(bankTran);
					}
					throw;
				}
			}
			else
			{
				return base_AddBankTransactionToStatement(tran, bankFeed, bankFeedDetail, importGraph);
			}
		}

		/// Overrides <seealso cref="CABankFeedImport.AllowBatchDownloading(CABankFeed, IEnumerable{CABankFeedDetail})"/>
		[PXOverride]
		public bool AllowBatchDownloading(CABankFeed bankFeed, IEnumerable<CABankFeedDetail> details,
			Func<CABankFeed, IEnumerable<CABankFeedDetail>, bool> base_AllowBatchDownloading)
		{
			if (bankFeed.Type == CABankFeedType.File)
			{
				return false;
			}
			else
			{
				return base_AllowBatchDownloading(bankFeed, details);
			}
		}

		protected virtual FileBankFeedManager GetSpecificFileManager(CABankFeed bankFeed)
		{
			if (_fileBankFeedManager == null
				|| _fileBankFeedManager.FileFormat != bankFeed.FileFormat)
			{
				var manager = FileBankFeedManagerProvider(bankFeed.FileFormat);
				manager.SetImportGraph(Base);
				_fileBankFeedManager = manager;
			}
			return _fileBankFeedManager;
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		protected virtual void SetTransactionAmount(CABankFeed bankFeed, CABankTran bankTran, BankFeedTransaction bankFeedTran)
		{
			var manager = GetSpecificFileManager(bankFeed);
			var amountFormat = manager.GetAmountFormat(bankFeed);

			if (amountFormat == CABankFeedFileAmountFormat.SameColumn)
			{
				SetAmountFromSameColumn(bankTran, bankFeedTran);
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DifferentColumns)
			{
				SetAmountFromDifferentColumns(bankTran, bankFeedTran);
			}
			else if (amountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				SetAmountDependsOnParameter(bankFeed, bankTran, bankFeedTran);
			}
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		private void SetAmountFromSameColumn(CABankTran bankTran, BankFeedTransaction bankFeedTran)
		{
			bankTran.CuryCreditAmt = bankFeedTran.Amount >= 0 ? bankFeedTran.Amount : 0;
			bankTran.CuryDebitAmt = bankFeedTran.Amount < 0 ? -1 * bankFeedTran.Amount : 0;
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		private void SetAmountDependsOnParameter(CABankFeed bankFeed, CABankTran bankTran, BankFeedTransaction bankFeedTran)
		{
			var drCr = bankFeedTran.DebitCreditParameter;
			var amount = bankFeedTran.Amount;
			var crLabel = bankFeed.CreditLabel.Trim().ToLowerInvariant();
			drCr = drCr.Trim().ToLowerInvariant();

			if (drCr == crLabel)
			{
				bankTran.CuryCreditAmt = 0;
				bankTran.CuryDebitAmt = amount;
				bankFeedTran.Amount = -1 * amount;
			}
			else
			{
				bankTran.CuryCreditAmt = amount;
				bankTran.CuryDebitAmt = 0;
				bankFeedTran.Amount = amount;
			}
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		private void SetAmountFromDifferentColumns(CABankTran bankTran, BankFeedTransaction bankFeedTran)
		{
			var creditAmount = bankFeedTran.CreditAmount ?? 0;
			var debitAmount = bankFeedTran.DebitAmount ?? 0;
		
			if (creditAmount != 0)
			{
				
				bankTran.CuryCreditAmt = 0;
				bankTran.CuryDebitAmt = creditAmount;
				bankFeedTran.Amount = -1 * creditAmount;
			}
			else
			{
				bankTran.CuryCreditAmt = debitAmount;
				bankTran.CuryDebitAmt = 0;
				bankFeedTran.Amount = debitAmount;
			}
		}

		private void SetTranAmountByFileAmountFormat(BankFeedTransaction tran, CABankFeed bankFeed)
		{
			if (bankFeed.FileAmountFormat == CABankFeedFileAmountFormat.DifferentColumns)
			{
				var creditAmount = tran.CreditAmount ?? 0;
				var debitAmount = tran.DebitAmount ?? 0;

				if (creditAmount != 0)
				{
					tran.Amount = -1 * creditAmount;
				}
				else
				{
					tran.Amount = debitAmount;
				}
			}
			else if (bankFeed.FileAmountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				var drCr = tran.DebitCreditParameter;
				var amount = tran.Amount;
				var crLabel = bankFeed.CreditLabel.Trim().ToLowerInvariant();
				drCr = drCr.Trim().ToLowerInvariant();

				if (drCr == crLabel)
				{
					tran.Amount = -1 * amount;
				}
				else
				{
					tran.Amount = amount;
				}
			}
		}

		private void TransferMappedValuesFromFile(CABankFeed bankFeed, CABankTran bankTran, BankFeedTransaction bankFeedTransaction)
		{
			var res = PXSelect<CABankFeedFieldMapping,
				Where<CABankFeedFieldMapping.bankFeedID, Equal<Required<CABankFeedFieldMapping.bankFeedID>>,
				And<CABankFeedFieldMapping.active, Equal<True>>>>.Select(Base, bankFeed.BankFeedID);

			foreach (CABankFeedFieldMapping row in res)
			{
				switch (row.TargetField)
				{
					case CABankFeedMappingTarget.CardNumber:
						bankTran.CardNumber = bankFeedTransaction.CardNumber;
						break;
					case CABankFeedMappingTarget.ExtRefNbr:
						bankTran.ExtRefNbr = bankFeedTransaction.ExtRefNbr;
						break;
					case CABankFeedMappingTarget.UserDesc:
						bankTran.UserDesc = bankFeedTransaction.UserDesc;
						break;
					case CABankFeedMappingTarget.InvoiceInfo:
						bankTran.InvoiceInfo = bankFeedTransaction.InvoiceInfo;
						break;
					case CABankFeedMappingTarget.PayeeName:
						bankTran.PayeeName = bankFeedTransaction.PayeeName;
						break;
					case CABankFeedMappingTarget.TranCode:
						bankTran.TranCode = bankFeedTransaction.TranCode;
						break;
				}
			}
		}

		protected virtual CABankTranHeader GetLatestBankTranHeaderWithTransByStartEndDate(int? cashAccountId, DateTime startDate, DateTime endDate, PXGraph graph)
		{
			return PXSelectJoin<CABankTranHeader, InnerJoin<CABankTran, On<CABankTran.headerRefNbr, Equal<CABankTranHeader.refNbr>>>,
				Where<CABankTranHeader.cashAccountID, Equal<Required<CABankTranHeader.cashAccountID>>,
				And<CABankTranHeader.startBalanceDate, LessEqual<Required<CABankTranHeader.startBalanceDate>>,
				And<CABankTranHeader.endBalanceDate, GreaterEqual<Required<CABankTranHeader.endBalanceDate>>>>>,
				OrderBy<Desc<CABankTranHeader.createdDateTime>>>.SelectSingleBound(graph, null, cashAccountId, startDate, endDate);
		}

		protected virtual CABankTranHeader GetLatestBankTranHeaderByStartEndDate(int? cashAccountId, DateTime startDate, DateTime endDate, PXGraph graph)
		{
			return PXSelect<CABankTranHeader,
				Where<CABankTranHeader.cashAccountID, Equal<Required<CABankTranHeader.cashAccountID>>,
				And<CABankTranHeader.startBalanceDate, LessEqual<Required<CABankTranHeader.startBalanceDate>>,
				And<CABankTranHeader.endBalanceDate, GreaterEqual<Required<CABankTranHeader.endBalanceDate>>>>>,
				OrderBy<Desc<CABankTranHeader.createdDateTime>>>
				.SelectSingleBound(graph, null, cashAccountId, startDate, endDate);
		}
	}
}

using PX.Data;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace PX.Objects.CA.BankFeed
{
	internal abstract class BankFeedManager
	{
		public const string CategoriesSeparator = ":";
		public abstract (string, string)[] AvailableCorpCardFilters { get; }
		public abstract string[] AvailableTransactionFields { get; }
		public abstract bool AllowBatchDownloading { get; }
		public abstract int NumberOfAccountsForBatchDownloading { get; }
		public virtual DateTime? DefaultImportStartDate { get; }
		public virtual DateTime? MinimumImportStartDate { get; }
		public abstract Task ConnectAsync(CABankFeed bankFeed);
		public abstract Task UpdateAsync(CABankFeed bankFeed);
		public abstract Task ProcessConnectResponseAsync(string responseStr, CABankFeed bankFeed);
		public abstract Task ProcessUpdateResponseAsync(string responseStr, CABankFeed bankFeed);
		public abstract Task<IEnumerable<BankFeedCategory>> GetCategoriesAsync(CABankFeed bankFeed);
		public abstract Task<IEnumerable<BankFeedAccount>> GetAccountsAsync(CABankFeed bankFeed);
		public abstract Task<IEnumerable<BankFeedTransaction>> GetTransactionsAsync(LoadTransactionsData input, CABankFeed bankFeed);
		public abstract Task DeleteAsync(CABankFeed bankFeed);
		public abstract LoadTransactionsData GetTransactionsFilterForTesting(DateTime loadingDate);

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

		protected virtual CABankFeedMaint GetBankFeedGraph()
		{
			return GetBankFeedGraph(null);
		}

		protected virtual T ParseResponse<T>(string responseStr)
		{
			try
			{
				return JsonSerializer.Deserialize<T>(responseStr);
			}
			catch (Exception ex)
			{
				throw new PXException(Messages.CouldNotParseResponseFromForm, ex);
			}
		}
	}
}

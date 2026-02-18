using PX.Common;
using PX.Data;
using PX.Objects.CA.GraphExtensions;
using System.Collections.Generic;
using System.Windows.Forms;

namespace PX.Objects.CA.BankFeed
{
	public class BankFeedShowPopupWithFilesCustomInfo : IPXCustomInfo
	{
		public enum PopupType
		{
			ShowTransactions,
			LoadTransactions
		}

		private readonly IEnumerable<BankFeedFile> _fileList;

		private readonly PopupType _popupType;

		public BankFeedShowPopupWithFilesCustomInfo(IEnumerable<BankFeedFile> fileList, PopupType popupType)
		{
			this._fileList = fileList;
			this._popupType = popupType;
		}

		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			CABankFeedMaint bankFeedGraph = graph as CABankFeedMaint;
			if (bankFeedGraph == null || status != PXLongRunStatus.Completed) return;
			if (bankFeedGraph.Caches[typeof(BankFeedFile)].Cached.Count() > 0) return;

			foreach (BankFeedFile item in _fileList)
			{
				bankFeedGraph.Caches[typeof(BankFeedFile)].Hold(item);
			}

			var graphExt = bankFeedGraph.GetExtension<CABankFeedMaintFile>();
			if (_popupType == PopupType.LoadTransactions)
			{
				graphExt.LoadFileTransactions.AskExt((graph, view) =>
				{
					graphExt.LoadFileTransactions.Cache.Clear();
				}, true);
			}
			else
			{
				graphExt.ShowFileTransactions.AskExt((graph, view) =>
				{
					graphExt.ShowFileTransactions.Cache.Clear();
					bankFeedGraph.BankFeedTransactions.Cache.Clear();
				}, true);
			}
		}
	}
}

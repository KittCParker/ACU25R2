using PX.Common;
using PX.Data;
using System;
using System.Runtime.Serialization;

namespace PX.Objects.CA
{
	public class CAMatchProcessContext : IDisposable
	{
		public class CashAccountLockedException : PXException
		{
			public CashAccountLockedException(SerializationInfo info, StreamingContext context)
					: base(info, context)
			{

			}

			public CashAccountLockedException(string message, params object[] prms) : base(message, prms)
			{

			}
		}


		private int? CashAccountID { get; set; }

		public CAMatchProcessContext(CABankMatchingProcess graph, int? cashAccountID, Guid? processorID)
		{
			CashAccountID = cashAccountID;
			VerifyRunningProcess(graph, cashAccountID);
			InsertMatchInfo(processorID, cashAccountID);
		}

		private static void VerifyRunningProcess(CABankMatchingProcess graph, int? cashAccountID)
		{
			var runnungProcess = graph.MatchProcessSelect.SelectSingle(cashAccountID);

			if (runnungProcess?.CashAccountID == null)
			{
				return;
			}

			var keyGUID = runnungProcess.ProcessUID ?? new Guid();
			if (PXLongOperation.GetStatus(keyGUID) == PXLongRunStatus.InProcess)
			{
				var cashAccount = graph.cashAccount.SelectSingle(cashAccountID);
				throw new CashAccountLockedException(Messages.CashAccountIsInMatchingProcess, cashAccount.CashAccountCD);
			}

			DeleteMatchInfo(cashAccountID);
		}

		private static void InsertMatchInfo(Guid? processUID, int? cashAccountID)
		{
			PXDatabase.Insert<CAMatchProcess>(
				new PXDataFieldAssign<CAMatchProcess.processUID>(processUID),
				new PXDataFieldAssign<CAMatchProcess.cashAccountID>(cashAccountID),
				new PXDataFieldAssign<CAMatchProcess.operationStartDate>(PXTimeZoneInfo.Now),
				new PXDataFieldAssign<CAMatchProcess.startedByID>(PXAccess.GetUserID()));
		}

		private static void DeleteMatchInfo(int? cashAccountID)
		{
			PXDatabase.Delete<CAMatchProcess>(new PXDataFieldRestrict<CAMatchProcess.cashAccountID>(PXDbType.Int, cashAccountID));
		}

		public void Dispose()
		{
			DeleteMatchInfo(CashAccountID);
		}
	}
}

using System.Collections.Generic;
using PX.Common;
using PX.CS;
using PX.Data;
using PX.Objects.GL;

namespace PX.Objects.CS
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public partial class RMReportReaderGL : PXGraphExtension<RMReportReader>
	{
		// Local context are structs to reduce memory allocations count when the code is executed sequentially

		/// <summary>
		/// A local GL reports' context used during iteration over sub accounts.
		/// </summary>
		private readonly struct SubIterationContextGL
		{
			public SharedContextGL SharedContext { get; }

			public Account CurrentAccount { get; }

			public int AccountIndex { get; }

			public NestedDictionary<int, (int BranchID, int LedgerID), Dictionary<string, GLHistory>> AccountDict { get; }

			public SubIterationContextGL(SharedContextGL sharedContext, Account currentAccount, int accountIndex,
										NestedDictionary<int, (int BranchID, int LedgerID), Dictionary<string, GLHistory>> accountDict)
			{
				SharedContext = sharedContext;
				CurrentAccount = currentAccount;
				AccountIndex = accountIndex;
				AccountDict = accountDict;
			}

			public void SubIterationNoClosures(KeyValuePair<int, Dictionary<(int BranchID, int LedgerID), Dictionary<string, GLHistory>>> subDict) => RMReportReaderGL.SubIteration(this, subDict);
		}


		/// <summary>
		/// A local GL reports' context used during iteration over branches.
		/// </summary>
		private readonly struct BranchIterationContextGL
		{
			public SharedContextGL SharedContext { get; }

			public Account CurrentAccount { get; }

			public int AccountIndex { get; }

			public Sub CurrentSub { get; }

			public int SubIndex { get; }

			public Dictionary<(int BranchID, int LedgerID), Dictionary<string, GLHistory>> SubDict { get; }

			public BranchIterationContextGL(in SubIterationContextGL subIterationContext, Sub currentSub, int subIndex,
											Dictionary<(int BranchID, int LedgerID), Dictionary<string, GLHistory>> subDict)
			{
				SharedContext = subIterationContext.SharedContext;

				CurrentAccount = subIterationContext.CurrentAccount;
				AccountIndex = subIterationContext.AccountIndex;
				CurrentSub = currentSub;
				SubIndex = subIndex;

				SubDict = subDict;
			}

			public void BranchIterationNoClosures(Branch currentBranch) => RMReportReaderGL.BranchIteration(this, currentBranch);
		}
	}
}

using PX.Data;
using PX.Objects.AR;
using PX.Objects.CC;
using System;

namespace PX.Objects.CA.Repositories
{
	public class CCProcessingCenterRepository
	{
		protected readonly PXGraph _graph;
		public CCProcessingCenterRepository(PXGraph graph)
		{
			if (graph == null) throw new ArgumentNullException(nameof(graph));

			_graph = graph;
		}

		public CCProcessingCenter GetProcessingCenterByID(string processingCenterID)
		{
			return CCProcessingCenter.PK.Find(_graph, processingCenterID);
		}

		public (CCProcessingCenter, CCProcessingCenterBranch) GetProcessingCenterBranchByBranchAndProcCenterIDs(int? branchId, string procCenterId)
		{
			var res = (PXResult<CCProcessingCenterBranch, CCProcessingCenter>)PXSelectJoin<CCProcessingCenterBranch,
				InnerJoin<CCProcessingCenter, On<CCProcessingCenter.processingCenterID, Equal<CCProcessingCenterBranch.processingCenterID>>>,
				Where<CCProcessingCenterBranch.branchID, Equal<Required<CCProcessingCenterBranch.branchID>>,
					And<CCProcessingCenterBranch.processingCenterID, Equal<Required<CCProcessingCenterBranch.processingCenterID>>>>>.Select(_graph, branchId, procCenterId);
			return new ((CCProcessingCenter)res, (CCProcessingCenterBranch)res);
		}

		public CCProcessingCenter FindProcessingCenter(int? pMInstanceID, string aCuryId)
		{
			CCProcessingCenter result;
			result = PXSelectJoin<CCProcessingCenter, InnerJoin<CustomerPaymentMethod,
				On<CustomerPaymentMethod.cCProcessingCenterID, Equal<CCProcessingCenter.processingCenterID>>>,
				Where<CustomerPaymentMethod.pMInstanceID, Equal<Required<CustomerPaymentMethod.pMInstanceID>>>>.Select(_graph, pMInstanceID);
			if (result != null)
			{
				return result;
			}
			if (aCuryId != null)
			{
				result = PXSelectJoin<CCProcessingCenter,
					InnerJoin<CCProcessingCenterPmntMethod,
						On<CCProcessingCenter.processingCenterID, Equal<CCProcessingCenterPmntMethod.processingCenterID>,
							And<CCProcessingCenter.isActive, Equal<BQLConstants.BitOn>>>,
						InnerJoin<CustomerPaymentMethod,
							On<CustomerPaymentMethod.paymentMethodID,
								Equal<CCProcessingCenterPmntMethod.paymentMethodID>,
								And<CCProcessingCenterPmntMethod.isActive, Equal<BQLConstants.BitOn>>>,
							InnerJoin<CashAccount, On<CashAccount.cashAccountID, Equal<CCProcessingCenter.cashAccountID>>>>>,
					Where<CustomerPaymentMethod.pMInstanceID, Equal<Required<CustomerPaymentMethod.pMInstanceID>>,
						And<CashAccount.curyID, Equal<Required<CashAccount.curyID>>>>,
					OrderBy<Desc<CCProcessingCenterPmntMethod.isDefault>>>.Select(_graph, pMInstanceID, aCuryId);
			}
			else
			{
				result = PXSelectJoin<CCProcessingCenter,
					InnerJoin<CCProcessingCenterPmntMethod,
						On<CCProcessingCenter.processingCenterID, Equal<CCProcessingCenterPmntMethod.processingCenterID>,
							And<CCProcessingCenter.isActive, Equal<BQLConstants.BitOn>>>,
						InnerJoin<CustomerPaymentMethod,
							On<CustomerPaymentMethod.paymentMethodID,
								Equal<CCProcessingCenterPmntMethod.paymentMethodID>,
								And<CCProcessingCenterPmntMethod.isActive, Equal<BQLConstants.BitOn>>>,
							InnerJoin<CashAccount, On<CashAccount.cashAccountID, Equal<CCProcessingCenter.cashAccountID>>>>>,
					Where<CustomerPaymentMethod.pMInstanceID, Equal<Required<CustomerPaymentMethod.pMInstanceID>>>,
					OrderBy<Desc<CCProcessingCenterPmntMethod.isDefault>>>.Select(_graph, pMInstanceID);
			}
			return result;
		}
	}
}

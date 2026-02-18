using System;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CC;
using System.Collections.Generic;
namespace PX.Objects.AR.CCPaymentProcessing.Repositories
{
	public interface ICCPaymentProcessingRepository
	{
		PXGraph Graph { get; }
		CCProcTran InsertCCProcTran(CCProcTran transaction);
		CCProcTran UpdateCCProcTran(CCProcTran transaction);
		CCProcTran InsertOrUpdateTransaction(CCProcTran procTran);
		CCProcTran InsertOrUpdateTransaction(CCProcTran procTran, ExternalTransaction extTran);
		CCProcTran InsertTransaction(CCProcTran procTran, ExternalTransaction extTran);
		CCProcTran UpdateTransaction(CCProcTran procTran, ExternalTransaction extTran);
		ExternalTransaction UpdateExternalTransaction(ExternalTransaction extTran);
		IEnumerable<CCProcTran> GetCCProcTranByTranID(int? transactionId);
		ExternalTransaction FindCapturedExternalTransaction(int? pMInstanceID, string refTranNbr);
		ExternalTransaction FindCapturedExternalTransaction(string procCenterId, string tranNbr);
		IEnumerable<ExternalTransaction> GetExternalTransactionsByPayLinkID(int? payLinkId);
		Tuple<ExternalTransaction, ARPayment> GetExternalTransactionWithPayment(string tranNbr, string procCenterId);
		Tuple<ExternalTransaction, ARPayment> GetExternalTransactionWithPaymentByApiNumber(string tranApiNbr, string procCenterId);
		Tuple<CustomerPaymentMethod, CustomerPaymentMethodDetail> GetCustomerPaymentMethodWithProfileDetail(string procCenter, string custProfileId, string paymentProfileId);
		Tuple<CustomerPaymentMethod, CustomerPaymentMethodDetail> GetCustomerPaymentMethodWithProfileDetail(int? pmInstanceId);
		CustomerPaymentMethod UpdateCustomerPaymentMethod(CustomerPaymentMethod paymentMethod);
		CustomerPaymentMethodDetail GetCustomerPaymentMethodDetail(int? pMInstanceId, string detailID);
		CustomerProcessingCenterID GetCustomerProcessingCenterByAccountAndProcCenterIDs(int? baccountId, string procCenterId);
		(CCProcessingCenter, CCProcessingCenterBranch) GetProcessingCenterBranchByBranchAndProcCenterIDs(int? branchId, string procCenterId);
		void DeletePaymentMethodDetail(CustomerPaymentMethodDetail detail);
		CCProcTran FindVerifyingCCProcTran(int? pMInstanceID);
		CCProcessingCenter GetCCProcessingCenter(string processingCenterID);
		CCProcessingCenter FindProcessingCenter(int? pMInstanceID, string aCuryId);
		CCProcessingCenter GetProcessingCenterByID(string procCenterId);
		PXResultset<CCProcessingCenterDetail> FindAllProcessingCenterDetails(string processingCenterID);
		PXResult<CustomerPaymentMethod, Customer> FindCustomerAndPaymentMethod(int? pMInstanceID);
		PaymentMethod GetPaymentMethod(string paymentMehtod);
		void Save();
	}
}

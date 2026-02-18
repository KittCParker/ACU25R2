using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.APReleaseProcessExt;
using System;

namespace PX.Objects.PM
{
	public class UpdatePOOnReleaseExt : PXGraphExtension<UpdatePOOnRelease, APReleaseProcess.MultiCurrency, APReleaseProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.CreatePPVAdjustment(APInvoice)"/>
		[PXOverride]
		public INRegister CreatePPVAdjustment(APInvoice apdoc,
			Func<APInvoice, INRegister> base_CreatePPVAdjustment)
		{
			using (new SkipDefaultingFromLocationScope())
			{
				return base_CreatePPVAdjustment(apdoc);
			}
		}

		/// Overrides <seealso cref="UpdatePOOnRelease.SetProjectForPPVTransaction(GLTran, APTran, POReceiptLine)"/>
		[PXOverride]
		public void SetProjectForPPVTransaction(GLTran ppvTran, APTran tran, POReceiptLine rctLine,
			Action<GLTran, APTran, POReceiptLine> base_SetProjectForPPVTransaction)
		{
			if (IsProjectAccount(ppvTran.AccountID))
			{
				ppvTran.ProjectID = tran.ProjectID;
				ppvTran.TaskID = tran.TaskID;
				ppvTran.CostCodeID = tran.CostCodeID;
			}
			else if (tran.TaskID != null)
			{
				Account ppvAccount = Account.PK.Find(Base, ppvTran.AccountID);
				PMProject project = PMProject.PK.Find(Base, tran.ProjectID);

				throw new PXException(Messages.PpvAccountIsNotMappedToAccountGroup, tran.LineNbr, project?.ContractCD.Trim(), ppvAccount?.AccountCD.Trim());
			}
		}

		public bool IsProjectAccount(int? accountID)
		{
			Account account = Account.PK.Find(Base, accountID);
			return account?.AccountGroupID != null;
		}
	}
}

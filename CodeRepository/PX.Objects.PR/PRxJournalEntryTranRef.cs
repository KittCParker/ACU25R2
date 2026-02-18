using PX.Common.Extensions;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.PM;
using PX.Objects.PM.GraphExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.PM.RegisterEntry;

namespace PX.Objects.PR
{
	public class PRxJournalEntryTranRef : PXGraphExtension<JournalEntryTranRef>
	{
		public SelectFrom<PMTran>
			.InnerJoin<PMRegister>
				.On<PMTran.tranType.IsEqual<PMRegister.module>
					.And<PMTran.refNbr.IsEqual<PMRegister.refNbr>>>
			.LeftJoin<GLTran>
				.On<GLTran.pMTranID.IsEqual<PMTran.tranID>
					.And<GLTran.batchNbr.IsEqual<PMTran.batchNbr>>
					.And<GLTran.tranType.IsEqual<PMTran.tranType>>>
			.Where<GLTran.pMTranID.IsNull.And<PMTran.origRefID.IsIn<P.AsGuid>>>
			.OrderBy<PMTran.tranID.Asc>
			.View TimeModulePMTransactionsToReverse;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		public delegate string GetDocType2Delegate(APInvoice apDoc, ARInvoice arDoc, GLTran glTran);
		/// Overrides <seealso cref="JournalEntryTranRef.GetDocType(APInvoice, ARInvoice, GLTran)"/>
		[PXOverride]
		public string GetDocType(APInvoice apDoc, ARInvoice arDoc, GLTran glTran,
			GetDocType2Delegate base_GetDocType) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (glTran.Module == BatchModule.PR)
			{
				switch (glTran.TranType)
				{
					case PayrollType.Regular:
						return PMOrigDocType.RegularPaycheck;
					case PayrollType.Special:
						return PMOrigDocType.SpecialPaycheck;
					case PayrollType.Adjustment:
						return PMOrigDocType.AdjustmentPaycheck;
					case PayrollType.VoidCheck:
						return PMOrigDocType.VoidPaycheck;
					case PayrollType.Final:
						return PMOrigDocType.FinalPaycheck;
					default: return null;
				}
			}

			return base_GetDocType(apDoc, arDoc, glTran);
		}

		public delegate Guid? GetNoteID2Delegate(APInvoice apDoc, ARInvoice arDoc, GLTran glTran);
		/// Overrides <seealso cref="JournalEntryTranRef.GetNoteID(APInvoice, ARInvoice, GLTran)"/>
		[PXOverride]
		public Guid? GetNoteID(APInvoice apDoc, ARInvoice arDoc, GLTran glTran,
			GetNoteID2Delegate base_GetNoteID) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (glTran.Module == BatchModule.PR)
			{
				return new SelectFrom<PRPayment>
					.Where<PRPayment.docType.IsEqual<P.AsString>
					.And<PRPayment.refNbr.IsEqual<P.AsString>>>.View(Base).SelectSingle(glTran.TranType, glTran.RefNbr).NoteID;
			}

			return base_GetNoteID(apDoc, arDoc, glTran);
		}

		public delegate void AssignCustomerVendorEmployeeDelegate(GLTran glTran, PMTran pmTran);
		/// Overrides <seealso cref="JournalEntryTranRef.AssignCustomerVendorEmployee(GLTran, PMTran)"/>
		[PXOverride]
		public void AssignCustomerVendorEmployee(GLTran glTran, PMTran pmTran,
			AssignCustomerVendorEmployeeDelegate base_AssignCustomerVendorEmployee) // TODO: use generic delegate instead (Action<...> or Func<...>)s
		{
			if (glTran.Module == BatchModule.PR)
			{
				pmTran.ResourceID = glTran.ReferenceID;
			}
			else
			{
				base_AssignCustomerVendorEmployee(glTran, pmTran);
			}
		}

		public delegate void AssignAdditionalFieldsDelegate(GLTran glTran, PMTran pmTran);
		/// Overrides <seealso cref="JournalEntryTranRef.AssignAdditionalFields(GLTran, PMTran)"/>
		[PXOverride]
		public void AssignAdditionalFields(GLTran glTran, PMTran pmTran,
			AssignAdditionalFieldsDelegate base_AssignAdditionalFields) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_AssignAdditionalFields(glTran, pmTran);

			if (glTran.Module == BatchModule.PR)
			{
				PRxPMTran pmTranExt = PXCache<PMTran>.GetExtension<PRxPMTran>(pmTran);
				PRxGLTran glTranExt = PXCache<GLTran>.GetExtension<PRxGLTran>(glTran);
				pmTranExt.PayrollWorkLocationID = glTranExt.PayrollWorkLocationID;
				pmTran.Qty = glTran.Qty;
				pmTran.BillableQty = pmTran.Qty;
				pmTran.TranCuryUnitRate = glTran.Qty != null && glTran.Qty != 0 ? (glTran.DebitAmt - glTran.CreditAmt) / glTran.Qty : 0;
				if (!string.IsNullOrEmpty(glTranExt.EarningTypeCD))
				{
					pmTran.EarningType = glTranExt.EarningTypeCD;
					EPEarningType earningType = new SelectFrom<EPEarningType>.Where<EPEarningType.typeCD.IsEqual<P.AsString>>.View(Base).SelectSingle(glTranExt.EarningTypeCD);
					pmTran.OvertimeMultiplier = earningType?.OvertimeMultiplier;
				}
			}
		}

		public delegate List<TranWithInfo> GetAdditionalProjectTransDelegate(string module, string tranType, string refNbr);
		/// Overrides <seealso cref="JournalEntryTranRef.GetAdditionalProjectTrans(string, string, string)"/>
		[PXOverride]
		public List<TranWithInfo> GetAdditionalProjectTrans(string module, string tranType, string refNbr,
			GetAdditionalProjectTransDelegate base_GetAdditionalProjectTrans) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			List<TranWithInfo> result = new List<TranWithInfo>();

			string projectCostAssignment = PRSetupHelper.GetPayrollPreferences(Base).ProjectCostAssignment;
			if (module == BatchModule.PR && projectCostAssignment != ProjectCostAssignmentType.NoCostAssigned)
			{
				RegisterEntry registerGraph = PXGraph.CreateInstance<RegisterEntry>();
				registerGraph.Clear();

				PRReleaseProcess releaseProcessGraph = PXGraph.CreateInstance<PRReleaseProcess>();

				Dictionary<Guid?, PMTimeActivity> timeActivitiesToReverse = ImportTimeActivitiesHelper.GetTimeActivitiesToReverse(Base, refNbr);

				foreach (PXResult<PMTran, PMRegister, GLTran> record in TimeModulePMTransactionsToReverse.Select(timeActivitiesToReverse.Keys.ToArray()))
				{
					PMTran pmTran = record;
					PMRegister pmRegister = record;
					PMTimeActivity timeActivity = timeActivitiesToReverse[pmTran.OrigRefID];
					Account account = null;
					PMAccountGroup accountGroup = null;

					if (!releaseProcessGraph.ShouldCreateReverseGLTran(pmRegister))
					{
						continue;
					}

					if (pmTran.AccountID != null)
					{
						account = PXSelect<Account,
							Where<Account.accountID, Equal<Required<PMTran.accountID>>,
								And<Account.accountGroupID, IsNotNull>>>.Select(Base, pmTran.AccountID);

						if (account == null)
							continue;
					}

					if (account?.AccountGroupID != null)
					{
						accountGroup = PXSelect<PMAccountGroup,
							Where<PMAccountGroup.groupID, Equal<Required<Account.accountGroupID>>,
								And<PMAccountGroup.type, NotEqual<PMAccountType.offBalance>>>>.Select(Base, account.AccountGroupID);
					}
					else if (pmTran.AccountGroupID != null)
					{
						accountGroup = PXSelect<PMAccountGroup,
							Where<PMAccountGroup.groupID, Equal<Required<PMTran.accountGroupID>>,
								And<PMAccountGroup.type, Equal<PMAccountType.offBalance>>>>.Select(Base, pmTran.AccountGroupID);
					}

					if (accountGroup == null)
						continue;

					PMProject project = PXSelect<PMProject,
						Where<PMProject.contractID, Equal<Required<PMTran.projectID>>>>.Select(Base, pmTran.ProjectID);

					if (project == null)
						continue;

					PMTask task = PXSelect<PMTask,
						Where<PMTask.projectID, Equal<Required<GLTran.projectID>>,
							And<PMTask.taskID, Equal<Required<GLTran.taskID>>>>>.Select(Base, pmTran.ProjectID, pmTran.TaskID);

					if (task == null)
						continue;

					int sign = tranType == PayrollType.VoidCheck ? 1 : -1;
					int? timeSpent = (int)(sign * Math.Round(pmTran.Qty.GetValueOrDefault() * 60m, 2, MidpointRounding.AwayFromZero));
					int? timeBillable = (int)(sign * Math.Round(pmTran.BillableQty.GetValueOrDefault() * 60m, 2, MidpointRounding.AwayFromZero));

					PMTran transactionToReverse = registerGraph.CreateTransaction(new CreatePMTran(timeActivity, pmTran.ResourceID, timeActivity.Date.Value, timeSpent, timeBillable, pmTran.TranCuryUnitRate, pmTran.OvertimeMultiplier, null, false));

					if (transactionToReverse != null)
					{
						transactionToReverse.TranType = BatchModule.PR;
						transactionToReverse.SubID = pmTran.SubID;
						transactionToReverse.OffsetAccountGroupID = pmTran.OffsetAccountGroupID;
						transactionToReverse.OffsetAccountID = pmTran.OffsetAccountID;
						transactionToReverse.OffsetSubID = pmTran.OffsetSubID;
						transactionToReverse.TranPeriodID = pmTran.TranPeriodID;
						transactionToReverse.FinPeriodID = pmTran.FinPeriodID;
						transactionToReverse.TranDate = pmTran.TranDate;
						transactionToReverse.Description = string.Format(Messages.TimeTransactionReverse, pmTran.Description).Truncate(Common.Constants.TranDescLength);
						transactionToReverse.OrigRefID = null;
						transactionToReverse.Released = true;

						transactionToReverse.BaseCuryInfoID = pmTran.BaseCuryInfoID;
						transactionToReverse.ProjectCuryInfoID = pmTran.ProjectCuryInfoID;
						transactionToReverse.ProjectCuryID = pmTran.ProjectCuryID;
						transactionToReverse.TranCuryID = pmTran.TranCuryID;
						transactionToReverse.TranCuryAmount = pmTran.TranCuryAmount * sign;
						transactionToReverse.Amount = pmTran.Amount * sign;
						transactionToReverse.ProjectCuryAmount = pmTran.ProjectCuryAmount * sign;

						result.Add(new TranWithInfo(transactionToReverse, account, accountGroup, project, task));
					}
				}
			}

			return result;
		}
	}
}

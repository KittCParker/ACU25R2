using PX.Common;
using PX.Data;
using PX.Objects.GL.Consolidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PX.Objects.GL
{
	public class GLConsolSetupMaint : PXGraph<GLConsolSetupMaint>
	{
		public PXSelect<GLSetup> GLSetupRecord;
		public PXSave<GLSetup> Save;
		public PXCancel<GLSetup> Cancel;

		public PXFilteredProcessing<GLConsolSetup, GLSetup> ConsolSetupRecords;
		public PXSelect<Account, Where<Account.gLConsolAccountCD, Equal<Required<Account.gLConsolAccountCD>>>> Accounts;
		public PXSelect<GLConsolLedger, Where<GLConsolLedger.setupID, Equal<Required<GLConsolSetup.setupID>>>> ConsolLedgers;
		public PXSelect<GLConsolBranch, Where<GLConsolBranch.setupID, Equal<Required<GLConsolBranch.setupID>>>> ConsolBranches;

		public PXSetup<GLSetup> glsetup;

		public GLConsolSetupMaint()
		{
			GLSetup setup = glsetup.Current;

			ConsolSetupRecords.SetProcessCaption(Messages.ProcSynchronize);
			ConsolSetupRecords.SetProcessAllCaption(Messages.ProcSynchronizeAll);
			ConsolSetupRecords.SetProcessDelegate<GLConsolSetupMaint>(Synchronize);
			PXUIFieldAttribute.SetEnabled(ConsolSetupRecords.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<GLConsolSetup.lastPostPeriod>(ConsolSetupRecords.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<GLConsolSetup.lastConsDate>(ConsolSetupRecords.Cache, null, false);
			ConsolSetupRecords.SetAutoPersist(true);
			ConsolSetupRecords.Cache.AllowDelete = true;
			ConsolSetupRecords.Cache.AllowInsert = true;

			PXUIFieldAttribute.SetRequired<GLConsolSetup.segmentValue>(ConsolSetupRecords.Cache, true);
			PXUIFieldAttribute.SetRequired<GLConsolSetup.sourceLedgerCD>(ConsolSetupRecords.Cache, true);

			Save.StateSelectingEvents += new PXFieldSelecting(delegate(PXCache sender, PXFieldSelectingEventArgs e)
			{
				e.ReturnState = PXButtonState.CreateInstance(e.ReturnState, null, null, null, null, null, false,
					PXConfirmationType.Unspecified, null, null, null, null, null, null, null, null, null, null, null, null);
				((PXButtonState)e.ReturnState).Enabled = !PXLongOperation.Exists(this.UID);
			});
		}

		private static void AwaitOrRethrow(params Task[] apitasks)
		{
			try
			{
				Task.WaitAll(apitasks);
			}
			catch (Exception ex)
			{
				string error = ConsolidationClient.GetServerError(ex);
				throw new PXException(error, ex);
			}
		}


		protected static void Synchronize(GLConsolSetupMaint graph, GLConsolSetup consolSetup)
		{
			using (ConsolidationClient scope = new ConsolidationClient(consolSetup.Url, consolSetup.Login, consolSetup.Password, consolSetup.HttpClientTimeout))
			{
				Task<IEnumerable<ConsolAccountAPI>> accountsTask = scope.GetConsolAccounts();
				Task<IEnumerable<OrganizationAPI>> organizationsTask = scope.GetOrganizations();
				Task<IEnumerable<BranchAPI>> branchesTask = scope.GetBranches();
				Task<IEnumerable<LedgerAPI>> ledgersTask = scope.GetLedgers();

				PXSelect<Account> accountSelect = new PXSelect<Account>(graph);
				List<Account> localAccounts = accountSelect.Select().RowCast<Account>().ToList();
				List<GLConsolLedger> localConsLedgers = graph.ConsolLedgers.Select(consolSetup.SetupID).RowCast<GLConsolLedger>().ToList();
				List<GLConsolBranch> localConsBranches = graph.ConsolBranches.Select(consolSetup.SetupID).RowCast<GLConsolBranch>().ToList();

				AwaitOrRethrow(accountsTask, organizationsTask, branchesTask, ledgersTask);
				scope.Relogin();

				foreach (ConsolAccountAPI remoteAccount in accountsTask.Result)
				{
					Account acct = new Account();
					acct.AccountCD = remoteAccount.AccountCD;
					object value = acct.AccountCD;
					accountSelect.Cache.RaiseFieldUpdating<Account.accountCD>(acct, ref value);
					acct.AccountCD = (string)value;

					acct = accountSelect.Locate(acct);
					if (acct == null)
					{
						AwaitOrRethrow(scope.DeleteConsolAccount(remoteAccount));
					}
					else
					{
						localAccounts.Remove(acct);
						if (acct.Description != remoteAccount.Description)
						{
							remoteAccount.Description = acct.Description;
							AwaitOrRethrow(scope.UpdateConsolAccount(remoteAccount));
						}
					}
				}

				foreach (LedgerAPI remoteLedger in ledgersTask.Result)
				{
					GLConsolLedger ledger = new GLConsolLedger();
					ledger.SetupID = consolSetup.SetupID;
					ledger.LedgerCD = remoteLedger.LedgerCD;
					ledger = graph.ConsolLedgers.Locate(ledger);
					if (ledger != null)
					{
						localConsLedgers.Remove(ledger);
						if (ledger.Description != remoteLedger.Descr || ledger.BalanceType != remoteLedger.BalanceType)
						{
							ledger.Description = remoteLedger.Descr;
							ledger.BalanceType = remoteLedger.BalanceType;
							graph.ConsolLedgers.Cache.SetStatus(ledger, PXEntryStatus.Updated);
						}
					}
					else
					{
						ledger = new GLConsolLedger();
						ledger.SetupID = consolSetup.SetupID;
						ledger.LedgerCD = remoteLedger.LedgerCD;
						ledger.Description = remoteLedger.Descr;
						ledger.BalanceType = remoteLedger.BalanceType;
						graph.ConsolLedgers.Insert(ledger);
					}
				}

				foreach (GLConsolLedger ledger in localConsLedgers)
				{
					graph.ConsolLedgers.Delete(ledger);
					if (consolSetup.SourceLedgerCD == ledger.LedgerCD)
					{
						consolSetup.SourceLedgerCD = null;
						graph.ConsolSetupRecords.Update(consolSetup);
					}
				}

				foreach (OrganizationAPI org in organizationsTask.Result)
				{
					GLConsolBranch localBranch = new GLConsolBranch();
					localBranch.SetupID = consolSetup.SetupID;
					localBranch.BranchCD = org.OrganizationCD;
					localBranch = graph.ConsolBranches.Locate(localBranch);
					if (localBranch != null)
					{
						localConsBranches.Remove(localBranch);

						if (localBranch.Description != org.OrganizationName
							|| localBranch.LedgerCD != org.LedgerCD
							|| localBranch.OrganizationCD != org.OrganizationCD
							|| localBranch.IsOrganization != true)
						{
							localBranch.OrganizationCD = org.OrganizationCD;
							localBranch.LedgerCD = org.LedgerCD;
							localBranch.Description = org.OrganizationName;
							localBranch.IsOrganization = true;
							graph.ConsolBranches.Cache.SetStatus(localBranch, PXEntryStatus.Updated);
						}
					}
					else
					{
						localBranch = new GLConsolBranch();
						localBranch.SetupID = consolSetup.SetupID;
						localBranch.BranchCD = org.OrganizationCD;
						localBranch.OrganizationCD = org.OrganizationCD;
						localBranch.LedgerCD = org.LedgerCD;
						localBranch.Description = org.OrganizationName;
						localBranch.IsOrganization = true;
						graph.ConsolBranches.Insert(localBranch);
					}
				}

				foreach (BranchAPI branch in branchesTask.Result)
				{
					GLConsolBranch localBranch = new GLConsolBranch();
					localBranch.SetupID = consolSetup.SetupID;
					localBranch.BranchCD = branch.BranchCD;
					localBranch = graph.ConsolBranches.Locate(localBranch);
					if (localBranch != null)
					{
						localConsBranches.Remove(localBranch);

						if (localBranch.Description != branch.AcctName || localBranch.LedgerCD != branch.LedgerCD || localBranch.OrganizationCD != branch.OrganizationCD)
						{
							localBranch.OrganizationCD = branch.OrganizationCD;
							localBranch.LedgerCD = branch.LedgerCD;
							localBranch.Description = branch.AcctName;
							graph.ConsolBranches.Cache.SetStatus(localBranch, PXEntryStatus.Updated);
						}
					}
					else
					{
						localBranch = new GLConsolBranch();
						localBranch.SetupID = consolSetup.SetupID;
						localBranch.BranchCD = branch.BranchCD;
						localBranch.OrganizationCD = branch.OrganizationCD;
						localBranch.LedgerCD = branch.LedgerCD;
						localBranch.Description = branch.AcctName;
						graph.ConsolBranches.Insert(localBranch);
					}
				}

				foreach (GLConsolBranch branch in localConsBranches)
				{
					graph.ConsolBranches.Delete(branch);
					if (consolSetup.SourceBranchCD == branch.BranchCD)
					{
						consolSetup.SourceBranchCD = null;
						graph.ConsolSetupRecords.Update(consolSetup);
					}
				}

				scope.Relogin();

				foreach (Account acct in localAccounts)
				{
					var consol = new ConsolAccountAPI();
					consol.AccountCD = acct.AccountCD;
					consol.Description = acct.Description;
					AwaitOrRethrow(scope.InsertConsolAccount(consol));
				}
			}

			graph.Save.Press();
		}

		#region GLSetupEventHandlers

		protected virtual void GLSetup_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (e.Row == null) 
				return;

			GLSetup setup = (GLSetup)e.Row;

			var consColVisible = setup.ConsolSegmentId != null;

			PXUIFieldAttribute.SetEnabled<GLConsolSetup.segmentValue>(ConsolSetupRecords.Cache, null, consColVisible);
			PXUIFieldAttribute.SetEnabled<GLConsolSetup.pasteFlag>(ConsolSetupRecords.Cache, null, consColVisible);

			PXUIFieldAttribute.SetVisible<GLConsolSetup.segmentValue>(ConsolSetupRecords.Cache, null, consColVisible);
			PXUIFieldAttribute.SetVisible<GLConsolSetup.pasteFlag>(ConsolSetupRecords.Cache, null, consColVisible);

			PXDefaultAttribute.SetPersistingCheck<GLConsolSetup.segmentValue>(ConsolSetupRecords.Cache, null,
				consColVisible ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing);
		}

		protected virtual void GLSetup_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			foreach (GLConsolSetup detail in ConsolSetupRecords.Select())
			{
				ConsolSetupRecords.Cache.MarkUpdated(detail);
			}
		}

		protected virtual void GLSetup_ConsolSegmentId_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			var glSetup = (GLSetup) e.Row;

			if (glSetup.ConsolSegmentId == null)
			{
				var glConsolSetupRows = ConsolSetupRecords
					.Select()
					.RowCast<GLConsolSetup>();

				glConsolSetupRows.ForEach(row =>
				{
					row.PasteFlag = false;
				});
			}
		}

		#endregion
		#region GLConsolSetupEbentHandlers
		protected virtual void GLConsolSetup_BranchID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			sender.SetDefaultExt<GLConsolSetup.ledgerId>(e.Row);
		}

		protected virtual void GLConsolSetup_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			GLConsolSetup setup = (GLConsolSetup)e.Row;
			if (setup != null)
			{
				PXUIFieldAttribute.SetEnabled<GLConsolSetup.selected>(sender, setup, setup.IsActive == true);
			}

			GLConsolLedger coledger = PXSelect<GLConsolLedger, Where<GLConsolLedger.setupID, Equal<Current<GLConsolSetup.setupID>>, And<GLConsolLedger.ledgerCD, Equal<Current<GLConsolSetup.sourceLedgerCD>>>>>.Select(this);
			PXUIFieldAttribute.SetEnabled<GLConsolSetup.sourceBranchCD>(sender, e.Row, coledger != null);
		}

		protected virtual void GLConsolSetup_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			GLConsolSetup setup = (GLConsolSetup)e.Row;
			if (!sender.ObjectsEqual<GLConsolSetup.sourceLedgerCD>(e.Row, e.OldRow))
			{
				string oldbranchid = (string)sender.GetValue<GLConsolSetup.sourceBranchCD>(e.Row);
				sender.SetValue<GLConsolSetup.sourceBranchCD>(e.Row, null);

				sender.SetValueExt<GLConsolSetup.sourceBranchCD>(e.Row, oldbranchid);
			}
		}

		protected virtual void GLConsolSetup_RowUpdating(PXCache sender, PXRowUpdatingEventArgs e)
		{
			var setup = (GLConsolSetup)e.NewRow;
			
			if (setup.PasteFlag == true && string.IsNullOrEmpty(setup.SegmentValue))
			{
				sender.RaiseExceptionHandling<GLConsolSetup.segmentValue>(e.NewRow, setup.SegmentValue,
					new PXSetPropertyException(setup, Messages.ConsolidationSegmentValueMayNotBeEmpty));
				e.Cancel = true;
			}
		}

		protected virtual void GLConsolSetup_IsActive_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			GLConsolSetup setup = (GLConsolSetup)e.Row;
			if (setup != null && setup.IsActive == false)
			{
				setup.Selected = false;
			}
		}

		protected virtual void GLConsolSetup_Url_FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			string value = e.NewValue as string;
			if (!String.IsNullOrEmpty(value))
			{
				string url = PXUrl.IngoreAllQueryParameters(value);
				string mainPagePath = PXUrl.MainPagePath.TrimStart('~');
				if (url.EndsWith(mainPagePath, StringComparison.OrdinalIgnoreCase))
					e.NewValue = url.Substring(0, url.Length - mainPagePath.Length);
			}
		}
		#endregion
	}
}

using PX.Data;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class POOrderEntryExt : CommitmentTracking<POOrderEntry>
	{
		[InjectDependency]
		public IProjectMultiCurrency MultiCurrencyService { get; set; }

		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public PXSetup<PMSetup> Setup;

		[Project]
		protected virtual void _(Events.CacheAttached<PMChangeOrderLine.projectID> e) { }

		public override void Initialize()
		{
			base.Initialize();
			Base.OnBeforePersist += SetBehaviorBasedOnLines;
		}

		public bool SkipProjectLockCommitmentsVerification;

		protected virtual void _(Events.FieldVerifying<POLine, POLine.projectID> e)
		{
			if (!SkipProjectLockCommitmentsVerification)
				VerifyProjectLockCommitments((int?)e.NewValue, e.Cache);

			VerifyExchangeRateExistsForProject((int?)e.NewValue);
		}

		protected virtual void _(Events.FieldVerifying<POOrder, POOrder.projectID> e)
		{
			if (!SkipProjectLockCommitmentsVerification)
				VerifyProjectLockCommitments((int?)e.NewValue,e.Cache);

			VerifyExchangeRateExistsForProject((int?)e.NewValue);
		}

		protected virtual void _(Events.FieldUpdated<POLine, POLine.lineType> e)
		{
			if (e.Row == null) return;

			POLine pOLine = e.Row;
			if (pOLine.LineType == POLineType.Description)
			{
				e.Cache.SetValueExt<POLine.projectID>(e.Row, ProjectDefaultAttribute.NonProject());
			}
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Change Order Description")]
		protected virtual void _(Events.CacheAttached<PMChangeOrder.description> e) {	}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Line Description")]
		protected virtual void _(Events.CacheAttached<PMChangeOrderLine.description> e) { }

		public virtual void VerifyProjectLockCommitments(int? newProjectID, PXCache cache)
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.changeOrder>())
				return;

			PMProject project;
			var graphType = cache.Graph.GetType().BaseType;

			if (ProjectDefaultAttribute.IsProject(Base, newProjectID, out project) && project.LockCommitments == true)
			{
				if (graphType == typeof(SubcontractEntry))
				{
					var ex = new PXSetPropertyException(PM.Messages.ProjectCommintmentsLockedForSubcontracts, project.ContractCD);
					ex.ErrorValue = project.ContractCD;

					throw ex;
				}
				else if (graphType == typeof(POOrderEntry))
				{
					var ex = new PXSetPropertyException(PM.Messages.ProjectCommintmentsLockedForPurchaseOrders, project.ContractCD);
					ex.ErrorValue = project.ContractCD;

					throw ex;
				}
				else
				{
					var ex = new PXSetPropertyException(PM.Messages.ProjectCommintmentsLocked);
					ex.ErrorValue = project.ContractCD;

					throw ex;
				}
			}
		}

		public virtual void VerifyExchangeRateExistsForProject(int? newProjectID)
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.projectMultiCurrency>())
				return;

			if (!IsCommitmentsEnabled())
				return;

			PMProject project;
			if (ProjectDefaultAttribute.IsProject(Base, newProjectID, out project) && Base.Document.Current != null)
			{
				//with throw PXException if conversion is required but rate is not defined.
				decimal result = MultiCurrencyService.GetValueInProjectCurrency(Base, project, Base.Document.Current.CuryID, Base.Document.Current.OrderDate, 100m);
			}
		}

		public static bool IsCommitmentsEnabled(PXGraph graph)
		{
			PMSetup setup = PXSelect<PMSetup>.Select(graph);
			return setup?.CostCommitmentTracking == true;
		}

		private bool IsCommitmentsEnabled()
		{
			return Setup.Current?.CostCommitmentTracking == true;
		}

		public virtual void SetBehaviorBasedOnLines(PXGraph obj)
		{
			if (Base.Document.Current != null && PXAccess.FeatureInstalled<FeaturesSet.changeOrder>())
			{
				bool changeOrderBehaviorIsRequired = false;

				var select = new PXSelect<PMChangeOrderLine,
					Where<PMChangeOrderLine.pOOrderType, Equal<Current<POOrder.orderType>>,
					And<PMChangeOrderLine.pOOrderNbr, Equal<Current<POOrder.orderNbr>>>>>(Base);

				PMChangeOrderLine link = select.SelectSingle();
				if (link != null)
				{
					changeOrderBehaviorIsRequired = true;
				}

				if (changeOrderBehaviorIsRequired && Base.Document.Current.Behavior != POBehavior.ChangeOrder)
				{
					Base.Document.Current.Behavior = POBehavior.ChangeOrder;
					Base.Document.Update(Base.Document.Current);
				}
				else if (!changeOrderBehaviorIsRequired && Base.Document.Current.Behavior == POBehavior.ChangeOrder)
				{
					Base.Document.Current.Behavior = POBehavior.Standard;
					Base.Document.Update(Base.Document.Current);
				}
			}
		}

		/// Overrides <seealso cref="POOrderEntry.CreateAPInvoice(PXAdapter)"/>
		[PXOverride]
		public IEnumerable CreateAPInvoice(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_CreateAPInvoice)
		{
			ValidatePOLinesBeforeAPInvoiceCreated();
			return base_CreateAPInvoice(adapter);
		}

		protected virtual void ValidatePOLinesBeforeAPInvoiceCreated()
		{
			bool accountValidationFailed = false;
			foreach (POLine line in Base.Transactions.Select())
			{
				Account account = Account.PK.Find(Base, line.ExpenseAcctID);
				if (account?.AccountGroupID == null && line.LineType == POLineType.Service && ProjectDefaultAttribute.IsProject(Base, line.ProjectID))
				{
					InventoryItem item = InventoryItem.PK.Find(Base, line.InventoryID);
					if (item != null && item.PostToExpenseAccount == InventoryItem.postToExpenseAccount.Sales)
						continue;

					PXTrace.WriteError(Messages.NoAccountGroup2, account.AccountCD);
					accountValidationFailed = true;
				}
			}

			if (accountValidationFailed)
			{
				throw new PXException(Messages.FailedToAddLine);
			}
		}

		/// Overrides <seealso cref="POOrderEntry.ValidateBeforeOpen"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ValidateBeforeOpen() => ValidatePOLinesBeforeOpen();

		public virtual void ValidatePOLinesBeforeOpen()
		{
			if (!IsCommitmentsEnabled()) return;

			var errors = new List<PXException>();

			foreach (POLine line in Base.Transactions.Select())
			{
				var error = ValidateProjectRelatedServiceLineAccount(Base.Transactions.Cache, line);

				if (error != null)
					errors.Add(error);

				error = ValidateProjectRelatedLineCOGSAccount(Base.Transactions.Cache, Base.Document.Current, line);

				if (error != null)
					errors.Add(error);
			}

			if (errors.Any())
				throw new PXException(Messages.FailedToCreateCommitments);
		}

		private readonly string[] OrderLineTypesToValidate = new string[]
		{
			POLineType.Service,
			POLineType.NonStock,
			POLineType.NonStockForProject,
			POLineType.GoodsForProject
		};

		public virtual PXException ValidateProjectRelatedServiceLineAccount(PXCache cache, POLine line)
		{
			if (!OrderLineTypesToValidate.Contains(line.LineType))
				return null;

			return ValidateProjectRelatedLineExpenseAccount(Base, cache, line);
		}

		public static PXException ValidateProjectRelatedLineExpenseAccount(PXGraph graph, PXCache cache, POLine line)
		{
			if (line.ExpenseAcctID == null)
				return null;

			if (!ProjectDefaultAttribute.IsProject(graph, line.ProjectID))
				return null;

			var expenseAccount = Account.PK.Find(graph, line?.ExpenseAcctID);

			if (expenseAccount != null && expenseAccount.AccountGroupID == null)
			{
				var project = PMProject.PK.Find(graph, line.ProjectID);

				var ex = new PXSetPropertyException<POLine.expenseAcctID>(
						Messages.ProjectRelatedLineWithUnmappedAccount,
						PXErrorLevel.Error,
						expenseAccount.AccountCD,
						project.ContractCD);

				PXTrace.WriteError(ex);

				cache.RaiseExceptionHandling<POLine.expenseAcctID>(line, expenseAccount.AccountCD, ex);

				return ex;
			}

			return null;
		}

		private readonly string[] RegularOrderLineTypesToValidateCOGSAccount = new string[]
		{
			POLineType.NonStock,
			POLineType.GoodsForInventory
		};


		private readonly string[] ProjectDropShipOrderLineTypesToValidateCOGSAccount = new string[]
		{
			POLineType.NonStockForProject
		};

		public virtual PXException ValidateProjectRelatedLineCOGSAccount(PXCache cache, POOrder order, POLine line)
		{
			if (order.OrderType == POOrderType.RegularOrder)
			{
				if (!RegularOrderLineTypesToValidateCOGSAccount.Contains(line.LineType))
					return null;
			}
			else if (order.OrderType == POOrderType.ProjectDropShip)
			{
				if (!ProjectDropShipOrderLineTypesToValidateCOGSAccount.Contains(line.LineType))
					return null;
			}
			else return null;

			return ValidateProjectRelatedLineCOGSAccount(Base, cache, line);
		}

		public static PXException ValidateProjectRelatedLineCOGSAccount(PXGraph graph, PXCache cache, POLine line)
		{
			if (line.InventoryID == null || !ProjectDefaultAttribute.IsProject(graph, line.ProjectID))
				return null;

			var inventoryItem = InventoryItem.PK.Find(graph, line.InventoryID);

			if (inventoryItem == null)
				return null;

			if (inventoryItem.StkItem == true && inventoryItem.COGSAcctID != null)
			{
				var itemCOGSAccount = Account.PK.Find(graph, inventoryItem.COGSAcctID);

				if (itemCOGSAccount != null && itemCOGSAccount.AccountGroupID == null)
				{
					var project = PMProject.PK.Find(graph, line.ProjectID);

					var ex = new PXSetPropertyException<POLine.expenseAcctID>(
							Messages.ProjectRelatedLineWithUnmappedCOGSAccount,
							PXErrorLevel.RowError,
							itemCOGSAccount.AccountCD,
							project.ContractCD);

					PXTrace.WriteError(ex);

					cache.RaiseExceptionHandling<POLine.expenseAcctID>(line, itemCOGSAccount.AccountCD, ex);

					return ex;
				}
			}

			return null;
		}
	}

	/// <summary>
	/// This class implements graph extension to use change order extension
	/// </summary>
	public class POOrderEntry_ChangeOrderExt : ChangeOrderExt<POOrderEntry, POOrder>
	{
		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeOrder>();
		}

		public override PXSelectBase<PMChangeOrder> ChangeOrder => ChangeOrders;

		public override PMChangeOrder CurrentChangeOrder => ChangeOrders.Select(ChangeOrderDetails.Current.RefNbr);

		[PXFilterable]
		[PXViewName(PM.Messages.ChangeOrder)]
		[PXCopyPasteHiddenView()]
		public PXSelectJoin<PMChangeOrderLine,
			InnerJoin<PMChangeOrder, On<PMChangeOrderLine.refNbr, Equal<PMChangeOrder.refNbr>>>,
			Where<PMChangeOrderLine.pOOrderType, Equal<Current<POOrder.orderType>>,
			And<PMChangeOrderLine.pOOrderNbr, Equal<Current<POOrder.orderNbr>>>>> ChangeOrderDetails;

		[PXViewName(PM.Messages.ChangeOrder)]
		[PXCopyPasteHiddenView()]
		[PXHidden]
		public PXSelect<PMChangeOrder,
			Where<PMChangeOrder.refNbr, Equal<Current<PMChangeOrderLine.refNbr>>>> ChangeOrders;

		protected virtual void _(Events.RowSelected<POOrder> e)
		{
			ChangeOrderDetails.Cache.AllowSelect = IsCommitmentsEnabled();
		}

		protected virtual void _(Events.RowDeleting<POOrder> e)
		{
			POOrder doc = e.Row;
			if (doc.Hold != true && doc.Behavior == POBehavior.ChangeOrder)
			{
				throw new PXException(PX.Objects.PO.Messages.CanNotDeleteWithChangeOrderBehavior);
			}
		}

		private bool IsCommitmentsEnabled()
		{
			return Setup.Current?.CostCommitmentTracking == true;
		}
	}
}

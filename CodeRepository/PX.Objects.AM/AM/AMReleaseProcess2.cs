#nullable enable
using PX.Data;
using PX.Objects.IN;
using PX.Objects.GL;
using System.Collections.Generic;
using System;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.Projections;
using PX.Common;
using System.Linq;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.AM.GraphExtensions;
using PX.Objects.CM;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.EP;
using PX.Objects.PM;
using PX.Objects.CS;
using PX.Objects.IN.Interfaces;
using PX.Objects.IN.DAC;

namespace PX.Objects.AM
{
	/// <summary>
	/// New release methods for the Manufacturing release process for all manufacturing document types.
	/// This graph will at some point replace <see cref="AMReleaseProcess"/>.
	/// </summary>
	public class AMReleaseProcess2 : AMReleaseProcessBase<AMReleaseProcess2>
	{
		public PXSelect<AMBatchCost> BatchCosts = null!;
		public PXSelect<AMTranCost> TranCosts = null!;

		public Lazy<MaterialEntry> BackflushMaterialGraph = new Lazy<MaterialEntry>(() =>
		{
			var matlGraph = CreateInstance<MaterialEntry>();
			matlGraph.Clear();
			matlGraph.IsImport = true;
			matlGraph.IsInternalCall = true;
			if (matlGraph.ampsetup.Current != null)
			{
				matlGraph.ampsetup.Current.RequireControlTotal = false;
				matlGraph.ampsetup.Current.HoldEntry = false;
			}

			matlGraph.Caches[typeof(AMBatch)].Adjust<INOpenPeriodAttribute>().For<AMBatch.finPeriodID>(atr => atr.RedefaultOnDateChanged = false);
			return matlGraph;
		});

		/// <summary>
		/// Are machines (<see cref="AMMach"/>) in use and should they be queried when necessary.
		/// </summary>
		public bool CanQueryMachines = false;
		/// <summary>
		/// Are tools (<see cref="AMToolMst"/>) in use and should they be queried when necessary.
		/// </summary>
		public bool CanQueryTools = false;
		/// <summary>
		/// Are overheads (<see cref="AMOverhead"/>) in use and should they be queried when necessary.
		/// </summary>
		public bool CanQueryOverheads = false;

		public bool BackflushMaterialGraphHasTransactions()
			=> BackflushMaterialGraph.IsValueCreated && BackflushMaterialGraph.Value.transactions.Cache.IsInsertedUpdatedDeleted;

		public override void InitCacheMapping(Dictionary<Type, Type> map)
		{
			base.InitCacheMapping(map);
			Caches.AddCacheMapping(typeof(AMProdMatl), typeof(AMProdMatl));
		}

		public override void ReleaseDocProc(AMBatch doc)
		{
			if (doc == null)
			{
				return;
			}

			if (doc.Hold.GetValueOrDefault())
			{
				throw new PXException(Messages.DocumentOnHoldCannotRelease);
			}

			if (doc.Released.GetValueOrDefault())
			{
				return;
			}

			BatchRecs.Current = doc;
			ReleaseDocument(BatchRecs.Cache.LocateElse2(doc), CreateDocuments(doc));
		}

		protected virtual void ReleaseDocument(AMBatch doc, IBqlTable? document)
		{
			if (document != null && document is INRegister inDoc)
			{
				ReleaseINDocument(inDoc);
				return;
			}

			using (var ts = new PXTransactionScope())
			{
				if (document != null && document is Batch glDoc)
				{
					ReleaseGLDocument(glDoc);
				}

				var inGraph = CreateInstance<INReleaseProcess>();
				var inGraphExt = inGraph.GetExtension<INReleaseProcessAMExtension>();

				var tranCosts = TranCosts.Cache.Cached.RowCast<AMTranCost>()
					.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()
						&& r.OrigDocType == doc.DocType && r.OrigBatNbr == doc.BatNbr).ToList();

				var trans = TranRecs.Cache.Cached.RowCast<AMMTran>()
				.Where(r => !TranRecs.Cache.GetStatus(r).IsDeleted()
					&& r.DocType == doc.DocType && r.BatNbr == doc.BatNbr).ToList();

				inGraphExt.ReleaseUpdateProductionOnlyDocument(doc, tranCosts, trans);

				inGraph.Persist();
				ts.Complete();
			}
			return;
		}

		protected virtual void ReleaseINDocument(INRegister inRegister)
		{
			if (inRegister == null || inRegister.RefNbr == null || inRegister.Released == true)
			{
				return;
			}

			INDocumentRelease.ReleaseDoc(new List<INRegister> { inRegister }, false, releaseFromHold: true);
		}

		protected virtual void ReleaseGLDocument(Batch glBatch)
		{
			if (glBatch == null || glBatch.BatchNbr == null || glBatch.Released == true || InventorySetup.Current?.UpdateGL != true)
			{
				return;
			}

			JournalEntry.ReleaseBatch(new List<Batch> { glBatch }, null, unholdBatch: true);
		}

		protected virtual AMBatchCost InitializeBatchCost(AMBatch doc)
		{
			var existingBatchCost = (AMBatchCost)SelectFrom<AMBatchCost>
				.Where<AMBatchCost.origDocType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMBatchCost.origBatNbr.IsEqual<@AMP.AsUnicodeString>>
					.And<AMBatchCost.released.IsEqual<False>>>
				.View.Select(this, doc.DocType, doc.BatNbr);

			if (existingBatchCost != null)
			{
				// Delete all related current documents to start with zero
				foreach (AMTranCost existingTran in SelectFrom<AMTranCost>
					.Where<AMTranCost.docType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMTranCost.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(this, existingBatchCost.DocType, existingBatchCost.BatNbr))
				{
					TranCosts.Delete(existingTran);
				}
			}

			var bc = existingBatchCost ?? BatchCosts.Insert();
			bc.Hold = false;
			bc.TranDate = doc.TranDate;
			bc.TranDesc = doc.TranDesc;
			bc.FinPeriodID = doc.FinPeriodID;
			bc.TranPeriodID = doc.TranPeriodID;
			bc.OrigBatNbr = doc.BatNbr;
			bc.OrigDocType = doc.DocType;
			bc.TranDesc = doc.TranDesc;

			BatchCosts.Cache.Current = bc;
			return bc;
		}

		protected virtual INProductionEntry CreateINProductionEntry()
		{
			var inGraph = CreateInstance<INProductionEntry>();
			inGraph.insetup.Current.RequireControlTotal = false;
			inGraph.insetup.Current.HoldEntry = true; // To avoid showing up on INReleaseDocuments
			inGraph.Caches[typeof(INRegister)].Adjust<OpenPeriodAttribute>().For<INRegister.finPeriodID>(atr => atr.RedefaultOnDateChanged = false);
			return inGraph;
		}

		protected virtual void InitializeINProductionEntryDocument(INProductionEntry? graph, AMBatch doc)
		{
			if (graph == null) return;

			graph.Clear();
			if (!string.IsNullOrWhiteSpace(doc.INRefNbr))
			{
				graph.Document.Current = graph.Document.Search<INRegister.refNbr>(doc.INRefNbr);
			}

			if (graph.Document.Current != null)
			{
				if (graph.Document.Current.Released == true)
				{
					throw new PXException(Messages.InventoryDocumentReleased,
						INDocType.ListAttribute.GetLocalizedLabel<INRegister.docType>(graph.Document.Cache, graph.Document.Current),
						graph.Document.Current.RefNbr,
						AMDocType.GetDocTypeDesc(doc.DocType),
						doc.BatNbr);
				}

				var inGraphExt = graph.GetExtension<INProductionEntryAMExtension>();
				if (inGraphExt != null)
				{
					inGraphExt.IsDocumentRebuild = true; 
				}

				var releasingTrans = SelectFrom<AMMTranINRef>
					.Where<AMMTranINRef.docType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMMTranINRef.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(this, doc.DocType, doc.BatNbr).ToFirstTableList();

				foreach (INTran inTranDelete in graph.transactions.Select())
				{
					if (releasingTrans != null && releasingTrans.Exists(r => r.INLineNbr == inTranDelete.LineNbr))
					{
						continue;
					}

					// line removed or backflush material
					graph.transactions.Delete(inTranDelete);
				}
			}
			else
			{
				graph.Document.Current = graph.Document.Insert(new INRegister { BranchID = doc.BranchID });
			}

			var inventoryDoc = graph.Document.Current;
			if (inventoryDoc == null) return;

			inventoryDoc.BranchID = doc.BranchID;
			inventoryDoc.SiteID = null;
			inventoryDoc.TranDate = doc.TranDate;
			inventoryDoc.FinPeriodID = doc.FinPeriodID;
			inventoryDoc.OrigModule = BatchModule.AM;
			inventoryDoc.TranDesc = doc.TranDesc;

			var newDocExt = PXCache<INRegister>.GetExtension<INRegisterExt>(inventoryDoc);
			if (newDocExt != null)
			{
				newDocExt.AMDocType = doc.DocType;
				newDocExt.AMBatNbr = doc.BatNbr;
			}

			graph.Document.Current = graph.Document.Update(inventoryDoc);
		}

		protected virtual IBqlTable? CreateDocuments(AMBatch doc)
		{
			if (doc == null || doc.Released == true) throw new ArgumentException(nameof(doc));

			InitializeBatchCost(doc);

			INProductionEntry? inProductionGraph = null;
			var prepareGraph = Func.Memorize(() =>
			{
				var inGraph = inProductionGraph ??= CreateINProductionEntry();
				if (inGraph != null && inGraph.insetup.Current != null && inGraph.insetup.Current.ManufacturingNumberingID == null)
				{
					throw new PXSetupNotEnteredException(ErrorMessages.SetupNotEntered, typeof(INSetup), PXMessages.LocalizeNoPrefix(IN.Messages.INSetup));
				}
				return inGraph;
			});

			var prepareINDocument = Func.Memorize(() =>
			{
				prepareGraph();

				InitializeINProductionEntryDocument(inProductionGraph, doc);
				return inProductionGraph?.Document.Current;
			});

			PXResultset<AMMTran> results = PXSelectJoin<AMMTran,
				LeftJoin<InventoryItem, On<AMMTran.inventoryID, Equal<InventoryItem.inventoryID>>,
				LeftJoin<AMOrderType, On<AMMTran.orderType, Equal<AMOrderType.orderType>>,
					LeftJoin<AMProdItem, On<AMMTran.orderType, Equal<AMProdItem.orderType>,
							And<AMMTran.prodOrdID, Equal<AMProdItem.prodOrdID>>>,
						LeftJoin<AMProdOper, On<AMMTran.orderType, Equal<AMProdOper.orderType>,
							And<AMMTran.prodOrdID, Equal<AMProdOper.prodOrdID>,
								And<AMMTran.operationID, Equal<AMProdOper.operationID>>>>>>>>,
				Where<AMMTran.docType, Equal<Required<AMMTran.docType>>,
					And<AMMTran.batNbr, Equal<Required<AMMTran.batNbr>>>>
			>.Select(this, doc.DocType, doc.BatNbr);

			var allTranSplits = PXSelect<
					AMMTranSplit,
					Where<AMMTranSplit.docType, Equal<Required<AMMTranSplit.docType>>,
						And<AMMTranSplit.batNbr, Equal<Required<AMMTranSplit.batNbr>>>>>
				.Select(this, doc.DocType, doc.BatNbr)
				.ToFirstTableList();

			RunAllDocGeneralChecks(doc, results);
			JournalEntry? je = null;

			switch (doc.DocType)
			{
				case AMDocType.Labor:
				case AMDocType.Move:
					if (inProductionGraph == null && RequiresINDocument(results))
					{
						prepareINDocument();
					}
					CanQueryMachines = SelectFrom<AMMach>.View.SelectWindowed(this, 0, 1) != null;
					CanQueryTools = SelectFrom<AMToolMst>.View.SelectWindowed(this, 0, 1) != null;
					CanQueryOverheads = SelectFrom<AMOverhead>.View.SelectWindowed(this, 0, 1) != null;
					CreateMoveDocuments(doc, results, allTranSplits, inProductionGraph);
					break;

				case AMDocType.Material:
					prepareINDocument();
					CanQueryOverheads = SelectFrom<AMOverhead>
							.Where<AMOverhead.ovhdType.IsEqual<OverheadType.varMatlCost>>
							.View.SelectWindowed(this, 0, 1) != null;
					CreateMaterialDocuments(doc, results, allTranSplits, inProductionGraph);
					break;

				case AMDocType.WipAdjust:
					je = CreateWIPAdjustmentDocuments(doc, results);
					break;

				case AMDocType.Disassembly:
					if (inProductionGraph == null)
					{
						prepareINDocument();
					}
					if (inProductionGraph != null)
					{
						CanQueryMachines = SelectFrom<AMMach>.View.SelectWindowed(this, 0, 1) != null;
						CanQueryTools = SelectFrom<AMToolMst>.View.SelectWindowed(this, 0, 1) != null;
						CanQueryOverheads = SelectFrom<AMOverhead>.View.SelectWindowed(this, 0, 1) != null;
						CreateDisassemblyDocuments(doc, results, allTranSplits, inProductionGraph); 
					}
					break;

				case AMDocType.ProdCost:
					throw new PXException(Messages.IncorrectDocTypeForProcess, AMDocType.GetDocTypeDesc(doc.DocType));

				default:
					throw new PXException(Messages.UnknownDocType, doc.DocType);
			}

			if (BackflushMaterialGraphHasTransactions())
			{
				if (inProductionGraph == null)
				{
					prepareINDocument();
				}

				AddBackflushMaterialToINDocument(inProductionGraph);
			}

			if (InventorySetup.Current.UpdateGL == true && je == null &&
				(inProductionGraph == null || (!inProductionGraph.transactions.Cache.Inserted.Any_() && !inProductionGraph.transactions.Cache.Updated.Any_())))
			{
				je = CreateNonINJournalEntry(doc, TranCosts.Cache.Cached.RowCast<AMTranCost>()
					.Where(r => r.TranAmt.GetValueOrDefault() != 0 && !TranCosts.Cache.GetStatus(r).IsDeleted()).ToList());
			}

			IBqlTable? documentReturn = null;
			using (var ts = new PXTransactionScope())
			{
				if (BackflushMaterialGraphHasTransactions())
				{
					var newBFMatlLotSerialNbrs = BackflushMaterialGraph.Value.splits.Cache.Inserted.RowCast<AMMTranSplit>()
						.Where(r => !string.IsNullOrWhiteSpace(r.AssignedNbr) && !string.IsNullOrWhiteSpace(r.LotSerialNbr)).ToList();
					try
					{
						BackflushMaterialGraph.Value.SkipReferenceDelete = true;
						BackflushMaterialGraph.Value.Save.Press();
						doc.MaterialBatNbr = BackflushMaterialGraph.Value.batch.Current?.BatNbr;
					}
					catch (Exception ex)
					{
						PXTrace.WriteError(ex);
						var msg = ex.GetOuterExceptionMsg();
						if (ex is PXOuterException oe && oe.Row != null && oe.Row is AMMTran t)
						{
							var msgDetailBuilder = new System.Text.StringBuilder(msg);
							msgDetailBuilder.Append($"{PXUIFieldAttribute.GetDisplayName<AMMTran.orderType>(BackflushMaterialGraph.Value.transactions.Cache)}: {t.OrderType}, ");
							msgDetailBuilder.Append($"{PXUIFieldAttribute.GetDisplayName<AMMTran.prodOrdID>(BackflushMaterialGraph.Value.transactions.Cache)}: {t.ProdOrdID}, ");
							msgDetailBuilder.Append($"{PXUIFieldAttribute.GetDisplayName<AMMTran.operationID>(BackflushMaterialGraph.Value.transactions.Cache)}: {BackflushMaterialGraph.Value.transactions.Cache.GetValueExt<AMMTran.operationID>(t)}, ");
							msgDetailBuilder.Append($"{PXUIFieldAttribute.GetDisplayName<AMMTran.inventoryID>(BackflushMaterialGraph.Value.transactions.Cache)}: {BackflushMaterialGraph.Value.transactions.Cache.GetValueExt<AMMTran.inventoryID>(t)}");
							msg = msgDetailBuilder.ToString();
						}

						throw new PXException(Messages.UnableToSaveBackflushBatch, AMDocType.GetDocTypeDesc(doc.DocType), doc.BatNbr, msg);
					}

					if (newBFMatlLotSerialNbrs.Count > 0 && inProductionGraph != null && inProductionGraph.transactions.Cache.IsInsertedUpdatedDeleted)
					{
						//For material which are creating new lot/serial nbrs, we need to sync the values used after persist to the inventory document.
						foreach (AMMTranSplit s in newBFMatlLotSerialNbrs
							.GroupBy(g => new { g.LineNbr })
							.Select(s => s.First()))
						{
							var tran = (AMMTran)BackflushMaterialGraph.Value.transactions.Cache.Locate(	new AMMTran
							{
								DocType = BackflushMaterialGraph.Value.batch.Current?.DocType,
								BatNbr = BackflushMaterialGraph.Value.batch.Current?.BatNbr,
								LineNbr = s.LineNbr
							});

							if (tran == null) { continue; }

							var amSplits = newBFMatlLotSerialNbrs.Where(r => r.LineNbr == tran.LineNbr).ToList();
							var inSplits = inProductionGraph.splits.Cache.Cached.RowCast<INTranSplit>()
								.Where(r => r.LineNbr == tran.INLineNbr && !inProductionGraph.splits.Cache.GetStatus(r).IsDeleted()).ToList();

							if (amSplits.Count != inSplits.Count) { throw new ArgumentException(nameof(inSplits)); }

							for (int i = 0; i < amSplits.Count; i++)
							{
								var amSplit = amSplits[i];
								var inSplit = inSplits[i];

								inSplit.LotSerialNbr = amSplit.LotSerialNbr;
								inSplit.Qty = amSplit.Qty.GetValueOrDefault();
								inSplit.UOM = amSplit.UOM;
								inProductionGraph.splits.Update(inSplit);
							}
						}
					}
				}

				if (je != null && je.GLTranModuleBatNbr.Cache.IsInsertedUpdatedDeleted)
				{
					documentReturn = PersistJournalEntry(je, doc);
				}
				else
				{
					try
					{
						if (inProductionGraph != null && inProductionGraph.transactions.Cache.IsInsertedUpdatedDeleted)
						{
							if (doc.MaterialBatNbr != null)
							{
								foreach (INTran t in inProductionGraph.transactions.Cache.Inserted)
								{
									var tExt = PXCache<INTran>.GetExtension<INTranExt>(t);
									if (tExt == null || tExt.AMDocType != AMDocType.Material)
									{
										continue;
									}

									tExt.AMBatNbr = doc.MaterialBatNbr;
									inProductionGraph.transactions.Update(t);
								}
							}

							try
							{
								inProductionGraph.Save.Press();
								if (inProductionGraph.Document.Current != null)
								{
									doc.INRefNbr = inProductionGraph.Document.Current.RefNbr;
									documentReturn = inProductionGraph.Document.Current;
								}
							}
							catch (Exception ex)
							{
								PXTrace.WriteError(ex);
								var msg = ex.GetOuterExceptionMsg();
								if (ex is PXOuterException oe && oe.Row != null && oe.Row is INTran t)
								{
									var msgDetailBuilder = new System.Text.StringBuilder(msg);
									msgDetailBuilder.Append($"{PXUIFieldAttribute.GetDisplayName<INTran.inventoryID>(inProductionGraph.transactions.Cache)}: {inProductionGraph.transactions.Cache.GetValueExt<INTran.inventoryID>(t)}");
									msg = msgDetailBuilder.ToString();
								}

								throw new PXException(Messages.UnableToSaveInventoryBatch, AMDocType.GetDocTypeDesc(doc.DocType), doc.BatNbr, msg);
							}
						}
					}
					catch (PXOuterException exception)
					{
						if (exception.Row is INTran tran)
						{
							var tranExt = PXCache<INTran>.GetExtension<INTranExt>(tran);
							if (tranExt != null)
							{
								var ammTran = AMMTran.PK.Find(this, tranExt.AMDocType, tranExt.AMBatNbr, tranExt.AMLineNbr);
								if (ammTran != null)
								{
									throw new PX.Objects.Common.Exceptions.ErrorProcessingEntityException(
										this.Caches[typeof(AMMTran)], ammTran, exception);
								}
							}
						}

						throw;
					}
				}

				if (!TranCosts.Cache.IsInsertedUpdatedDeleted)
				{
					BatchCosts.Cache.Clear();
				}

				if (!string.IsNullOrWhiteSpace(doc.INRefNbr))
				{
					foreach (AMMTran t in results)
					{
						var tc = TranRecs.Cache.LocateElse2(t);

						if (tc.INLineNbr == null) continue;

						tc.INBatNbr = doc.INRefNbr;
						TranRecs.Update(tc);
					}

					if (!string.IsNullOrWhiteSpace(doc.MaterialBatNbr))
					{
						foreach (AMMTran mt in BackflushMaterialGraph.Value.transactions.Select())
						{
							if (mt.INLineNbr == null) continue;

							mt.INBatNbr = doc.INRefNbr;
							BackflushMaterialGraph.Value.transactions.Update(mt);
						}

						if (BackflushMaterialGraph.Value.transactions.Cache.IsInsertedUpdatedDeleted)
						{
							BackflushMaterialGraph.Value.Persist();
						}
					}
				}

				CleanupCostDocument(BatchCosts.Current);

				BatchRecs.Update(doc);
				this.Persist();

				if (je != null && je.BatchModule.Current?.BatchNbr != null && BatchCosts.Current?.BatNbr != null)
				{
					foreach (GLTran tran in je.GLTranModuleBatNbr.Cache.Cached)
					{
						tran.RefNbr = BatchCosts.Current.BatNbr;
						je.GLTranModuleBatNbr.Update(tran);
					}

					if (je.GLTranModuleBatNbr.Cache.IsInsertedUpdatedDeleted)
					{
						je.Persist();
					}
				}

				ts.Complete();
			}

			return documentReturn;
		}

		protected virtual Batch? PersistJournalEntry(JournalEntry je, AMBatch doc)
		{
			try
			{
				je.Save.Press();
				if (je.BatchModule.Current != null)
				{
					doc.GLBatchNbr = je.BatchModule.Current.BatchNbr;

					foreach (var tc in TranCosts.Cache.Cached.RowCast<AMTranCost>()
						.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted() && r.GLLineNbr != null))
					{
						tc.GLModule = je.BatchModule.Current.Module;
						tc.GLBatNbr = je.BatchModule.Current.BatchNbr;
						TranCosts.Update(tc);
					}

					foreach (var t in TranRecs.Cache.Cached.RowCast<AMMTran>()
						.Where(r => r.GLLineNbr != null))
					{
						t.GLModule = je.BatchModule.Current.Module;
						t.GLBatNbr = je.BatchModule.Current.BatchNbr;
						TranRecs.Update(t);
					}

					return je.BatchModule.Current;
				}
			}
			catch (Exception ex)
			{
				PXTrace.WriteError(ex);
				throw new PXException(Messages.UnableToSaveJournalBatch, AMDocType.GetDocTypeDesc(doc.DocType), doc.BatNbr, ex.GetOuterExceptionMsg());
			}

			return null;
		}

		protected virtual void CleanupCostDocument(AMBatchCost batchCost)
		{
			if (batchCost == null) return;

			var costSum = TranCosts.Cache.Cached.RowCast<AMTranCost>()
				.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted() && r.AcctID != null)
				.Sum(s => s.TranAmt.GetValueOrDefault());
			if (costSum != batchCost.TotalAmount.GetValueOrDefault())
			{
				batchCost.TotalAmount = costSum;
				batchCost.ControlAmount = costSum;
				BatchCosts.Update(batchCost);
			}
		}

		protected virtual JournalEntry? CreateWIPAdjustmentDocuments(AMBatch doc, PXResultset<AMMTran> allTrans)
		{
			return CreateNonINJournalEntry(doc, allTrans.RowCast<AMMTran>().ToList());
		}

		protected virtual void CreateMaterialDocuments(AMBatch doc, PXResultset<AMMTran> allTrans, List<AMMTranSplit> allTranSplits, INProductionEntry? inGraph)
		{
			if (inGraph == null) throw new ArgumentNullException(nameof(inGraph));

			CheckPreassignedSerialNumbers(doc);
			var materialCostByOperation = new Dictionary<string, decimal>();
			var inGraphExt = inGraph.GetExtension<INProductionEntryAMExtension>();
			var requiresOverIssueVerify = GetOrderTypeRequiresOverIssueVerify(allTrans);
			var materialTotalQty = GetMaterialTotalQuantity(allTrans);
			var verifyExt = GetExtension<AMReleaseProcess2ValidationExt>();
			foreach (PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper> result in allTrans)
			{
				var tran = (AMMTran)result;
				var inventoryItem = (InventoryItem)result;
				var prodItemStatus = (AMProdItem)result;

				if (tran.Released == true)
				{
					continue;
				}

				if (verifyExt != null && requiresOverIssueVerify.TryGetValue(tran.OrderType, out var requiresVerify) && requiresVerify
					&& materialTotalQty.TryGetValue(MaterialTranKey(tran), out var matlAllLineQty))
				{
					var tranEx = verifyExt.CheckOverIssueMaterialException(TranRecs.Cache, tran, matlAllLineQty);
					if (tranEx != null && !tranEx.IsWarning)
					{
						throw tranEx;
					}
				}

				var splits = allTranSplits.Where(x => x.LineNbr == tran.LineNbr).ToList();
				var updatedTran = TranRecs.Update(inGraphExt.CreateTranLine(doc, tran, splits, inventoryItem));

				if (!CanQueryOverheads || prodItemStatus?.IsOnTimeOverhead != true)
				{
					continue;
				}

				var costKey = string.Join("$", tran.OrderType, tran.ProdOrdID, tran.OperationID);
				var tranAmt = updatedTran.TranAmt.GetValueOrDefault();
				if (materialCostByOperation.TryGetValue(costKey, out var currentTotal))
				{
					tranAmt += currentTotal;
				}
				materialCostByOperation[costKey] = tranAmt;
			}

			if (!CanQueryOverheads || materialCostByOperation.Count == 0)
			{
				return;
			}

			// Process material overhead
			foreach (PXResult<AMProdOverhead, AMMTranProductionOrderOperation, AMProdItem> result in SelectFrom<AMProdOverhead>
				.InnerJoin<AMMTranProductionOrderOperation>
					.On<AMProdOverhead.orderType.IsEqual<AMMTranProductionOrderOperation.orderType>
						.And<AMProdOverhead.prodOrdID.IsEqual<AMMTranProductionOrderOperation.prodOrdID>
						.And<AMProdOverhead.operationID.IsEqual<AMMTranProductionOrderOperation.operationID>>>>
				.InnerJoin<AMProdItem>
					.On<AMProdOverhead.orderType.IsEqual<AMProdItem.orderType>
						.And<AMProdOverhead.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
				.Where<AMProdOverhead.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<AMProdOverhead.ovhdType.IsEqual<OverheadType.varMatlCost>
					.And<AMMTranProductionOrderOperation.docType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTranProductionOrderOperation.batNbr.IsEqual<@AMP.AsUnicodeString>>>>>
				.View.Select(this, doc.DocType, doc.BatNbr))
			{
				var prodOverhead = result.GetItem<AMProdOverhead>();
				var costKey = string.Join("$", prodOverhead.OrderType, prodOverhead.ProdOrdID, prodOverhead.OperationID);
				if (!materialCostByOperation.TryGetValue(costKey, out var materialTotal))
				{
					continue;
				}

				var proditem = result.GetItem<AMProdItem>();
				CreateOverheadCost(doc, prodOverhead, proditem, materialTotal * prodOverhead.OFactor.GetValueOrDefault() * prodOverhead.CostRate.GetValueOrDefault());
			}
		}

		protected virtual void AddBackflushMaterialToINDocument(INProductionEntry? inGraph)
		{
			var matlBatch = BackflushMaterialGraph.Value.batch.Current;
			var matlCache = BackflushMaterialGraph.Value.transactions.Cache;
			var splitCache = BackflushMaterialGraph.Value.splits.Cache;
			var cachedSplits = splitCache.Cached.RowCast<AMMTranSplit>().Where(r => !splitCache.GetStatus(r).IsDeleted() && r.BatNbr == matlBatch?.BatNbr).ToList();
			foreach (AMMTran matlTran in matlCache.Cached)
			{
				if (matlCache.GetStatus(matlTran).IsDeleted() || matlTran.Qty == 0m || matlBatch?.BatNbr != matlTran.BatNbr)
				{
					continue;
				}

				if (inGraph == null) throw new ArgumentNullException(nameof(inGraph));

				var inGraphExt = inGraph.GetExtension<INProductionEntryAMExtension>();
				inGraphExt?.CreateTranLine(
					BackflushMaterialGraph.Value.batch.Current,
					matlTran,
					cachedSplits.Where(r => r.LineNbr == matlTran.LineNbr).ToList(),
					InventoryItem.PK.Find(this, matlTran.InventoryID));
			}
		}

		protected virtual JournalEntry? CreateNonINJournalEntry(AMBatch doc, List<AMTranCost> tranCosts)
		{
			if (tranCosts == null || !tranCosts.Any() || doc == null)
			{
				return null;
			}

			var releaseGraph = CreateInstance<INReleaseProcess>();
			if (!releaseGraph.UpdateGL)
			{
				return null;
			}

			var releaseGraphExt = releaseGraph.GetExtension<INReleaseProcessAMExtension>();
			JournalEntry je = InitGLBatch(doc, releaseGraph);

			foreach (var tranCost in tranCosts)
			{
				releaseGraphExt.AddProdCostToJournalEntry(je, tranCost);
				TranCosts.Update(tranCost);
			}
			return je;
		}

		protected virtual JournalEntry? CreateNonINJournalEntry(AMBatch doc, List<AMMTran> tranCosts)
		{
			if (tranCosts == null || !tranCosts.Any() || doc == null)
			{
				return null;
			}

			var releaseGraph = CreateInstance<INReleaseProcess>();
			if (!releaseGraph.UpdateGL)
			{
				return null;
			}

			var releaseGraphExt = releaseGraph.GetExtension<INReleaseProcessAMExtension>();
			JournalEntry je = InitGLBatch(doc, releaseGraph);

			foreach (var tranCost in tranCosts)
			{
				releaseGraphExt.AddProdCostToJournalEntry(je, tranCost);
				TranRecs.Update(tranCost);
			}
			return je;
		}

		protected virtual JournalEntry InitGLBatch(AMBatch doc, INReleaseProcess releaseGraph)
		{
			var je = releaseGraph.CreateJournalEntry();
			if (!string.IsNullOrWhiteSpace(doc.GLBatchNbr))
			{
				je.BatchModule.Current = je.BatchModule.Search<Batch.batchNbr>(doc.GLBatchNbr, BatchModule.IN); 
			}
			
			var batch = je.BatchModule.Current;
			var isExisting = batch != null;
			if (isExisting)
			{
				using (new DisableDecrementOnDeleteLineNbrScope(je.GLTranModuleBatNbr.Cache, typeof(GLTran.lineNbr)))
				{
					foreach (GLTran glTran in je.GLTranModuleBatNbr.Select())
					{
						je.GLTranModuleBatNbr.Delete(glTran);
					}
				}

			}
			else
			{
				batch = je.BatchModule.Insert(new Batch { Module = BatchModule.IN, BranchID = doc.BranchID });
			}

			if (batch == null) return je;

			batch.OrigModule = BatchModule.AM;
			batch.Released = false;
			batch.Hold = true;
			batch.DateEntered = doc.TranDate;
			batch.FinPeriodID = doc.FinPeriodID;
			batch.CuryDebitTotal = 0m;
			batch.CuryCreditTotal = 0m;
			batch.DebitTotal = 0m;
			batch.CreditTotal = 0m;
			batch.Description = doc.TranDesc;
			var batchExt = PXCache<Batch>.GetExtension<BatchExt>(batch);
			if (batchExt != null)
			{
				batchExt.AMDocType = doc.DocType;
				batchExt.AMBatNbr = doc.BatNbr;
			}

			je.BatchModule.Update(batch);

			return je;
		}

		protected virtual void CreateDisassemblyDocuments(AMBatch doc, PXResultset<AMMTran> results, List<AMMTranSplit> allTranSplits, INProductionEntry inGraph)
		{
			PXDBDefaultAttribute.SetDefaultForUpdate<AMMTran.tranDate>(TranRecs.Cache, null, false);
			BatchRecs.Cache.Current = doc;
			foreach (PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper> result in results)
			{
				var tran = TranRecs.Cache.LocateElse2(result.GetItem<AMMTran>());
				var prodItem = result.GetItem<AMProdItem>();

				if (tran == null || tran.Released.GetValueOrDefault() || tran.IsScrap.GetValueOrDefault()) continue;

				if (AMDisassembleBatch.IsDisassembleBatchTran(doc, tran))
				{
					if (prodItem?.ProdOrdID == null)
					{
						throw new PXException(Messages.InvalidProductionNbr, tran.OrderType, tran.ProdOrdID);
					}

					CreateDisassembleSupportingLines(doc, tran, allTranSplits.Where(x => x.LineNbr == tran.LineNbr).ToList(),
						result.GetItem<InventoryItem>(), result.GetItem<AMProdItem>(), result.GetItem<AMProdOper>());
				}

				CreateDisassembleInventory(doc, tran, allTranSplits.Where(x => x.LineNbr == tran.LineNbr).ToList(),
					result.GetItem<InventoryItem>(),
					result.GetItem<AMProdItem>(),
					result.GetItem<AMProdOper>(),
					inGraph);
			}
		}

		protected virtual void CreateDisassembleSupportingLines(AMBatch doc, AMMTran tran, List<AMMTranSplit> splits, InventoryItem inventoryItem,
			AMProdItem prodItem, AMProdOper prodOper)
		{
			var moveOperationQtyTotals = MoveOperationQtyBuilder.ConstructSingleBuilder(this, tran, true);
			if (moveOperationQtyTotals == null) return;
			CreateMoveTranSupportingLines(doc, tran, inventoryItem, prodItem, prodOper, moveOperationQtyTotals);
		}

		protected virtual void CreateDisassembleInventory(AMBatch doc, AMMTran tran, List<AMMTranSplit> splits, InventoryItem inventoryItem,
			AMProdItem prodItem, AMProdOper prodOper, INProductionEntry inGraph)
		{
			if (tran == null || tran.IsScrap == true) return;

			var inGraphExt = inGraph.GetExtension<INProductionEntryAMExtension>();
			var updatedTran = inGraphExt.CreateTranLine(doc, tran, splits, inventoryItem);
			if (updatedTran != null)
			{
				updatedTran.Selected = true;
				TranRecs.Update(updatedTran);
			}
		}

		protected virtual void CreateMoveDocuments(AMBatch doc, PXResultset<AMMTran> results, List<AMMTranSplit> allTranSplits, INProductionEntry? inGraph)
		{
			PXDBDefaultAttribute.SetDefaultForUpdate<AMMTran.tranDate>(TranRecs.Cache, null, false);
			BatchRecs.Cache.Current = doc;
			var moveOperationQtyBuilder = MoveOperationQtyBuilder.Construct(this, results, true);
			RunMoveTransactionChecks(doc, moveOperationQtyBuilder);

			var scrapTransactions = new List<ScrapLine>();
			var requiresINLines = new List<PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper>>();
			var hasLastOperation = false;
			foreach (PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper> result in results)
			{
				var tran = TranRecs.Cache.LocateElse2(result.GetItem<AMMTran>());
				var prodItem = result.GetItem<AMProdItem>();

				if (tran == null || tran.Released == true) continue;

				if (tran.LaborType != null && tran.LaborType == AMLaborType.Indirect)
				{
					ProcessIndirectLaborLine(tran);
					continue;
				}

				if (prodItem == null) continue;

				var moveOperTotals = moveOperationQtyBuilder?.GetMoveOperationTotals(tran);
				if (moveOperTotals == null) continue;

				CreateMoveTranSupportingLines(doc, tran,
					result.GetItem<InventoryItem>(),
					result.GetItem<AMProdItem>(),
					result.GetItem<AMProdOper>(),
					moveOperTotals);

				if (RequiresScrapTransaction(tran))
				{
					scrapTransactions.Add(new ScrapLine(doc, tran, allTranSplits.Where(x => x.LineNbr == tran.LineNbr).ToList(), moveOperTotals, result.GetItem<AMProdItem>(), result.GetItem<InventoryItem>()));
				}

				if (tran.LastOper.GetValueOrDefault() && !tran.IsScrap.GetValueOrDefault())
				{
					hasLastOperation = true;
					requiresINLines.Add(result);
					continue;
				}

				tran.Selected = true; //indicates it has been processed in this stage of release
				TranRecs.Update(tran);
			}

			foreach (PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper> requiredINLine in requiresINLines)
			{
				var tran = TranRecs.Cache.LocateElse2(requiredINLine.GetItem<AMMTran>());
				var moveOperTotals = moveOperationQtyBuilder?.GetMoveOperationTotals(tran);
				if (moveOperTotals == null) continue;

				tran.TranAmt = 0;
				tran.UnitCost = 0;

				tran = SetLastOperUnitCost(
					doc,
					tran,
					allTranSplits.Where(x => x.LineNbr == tran.LineNbr).ToList(),
					requiredINLine.GetItem<InventoryItem>(),
					requiredINLine.GetItem<AMProdItem>(),
					requiredINLine.GetItem<AMProdOper>(),
					moveOperTotals,
					inGraph);
				tran.Selected = true; //indicates it has been processed in this stage of release
				TranRecs.Update(tran);
			}

			ProcessScrapLines(scrapTransactions, inGraph);
			if(hasLastOperation)
			{
				EnsureDocNote(BatchRecs.Cache.LocateElse2(doc));
			}
		}

		protected virtual void CreateMoveTranSupportingLines(AMBatch doc, AMMTran tran, InventoryItem inventoryItem, AMProdItem prodItem,
			AMProdOper prodOper, MoveOperationQtyTotals moveOperationQtyTotals)
		{
			if (tran == null) throw new ArgumentNullException(nameof(tran));

			if (tran.Released.GetValueOrDefault())
			{
				return;
			}

			if (prodItem == null)
			{
				if (string.IsNullOrWhiteSpace(tran.ProdOrdID))
				{
					throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<AMMTran.prodOrdID>(this.TranRecs.Cache));
				}

				if (string.IsNullOrWhiteSpace(tran.OrderType))
				{
					throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<AMMTran.orderType>(this.TranRecs.Cache));
				}

				throw new PXException(Messages.RecordMissing, Common.Cache.GetCacheName(typeof(AMProdItem)));
			}
#if DEBUG
			AMDebug.TraceWriteMethodName($"Tran: {tran.DocType} - {tran.BatNbr.TrimIfNotNullEmpty()} - {tran.LineNbr} Order: {tran.OrderType.TrimIfNotNullEmpty()} - {tran.ProdOrdID.TrimIfNotNullEmpty()} - {prodOper?.OperationCD}({tran.OperationID})");
#endif

			if (prodOper?.ProdOrdID == null)
			{
				if (tran.OperationID == null)
				{
					throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<AMMTran.operationID>(TranRecs.Cache));
				}

				PXTrace.WriteError(Messages.GetLocal(Messages.InvalidProductionOperationNbr,
					tran.OrderType.TrimIfNotNullEmpty(), tran.ProdOrdID.TrimIfNotNullEmpty(), tran.OperationID));

				throw new PXException(Messages.InvalidOperationOnTransaction, AMDocType.GetDocTypeDesc(tran.DocType), tran.BatNbr, tran.LineNbr);
			}

			if (tran.ExtCost.GetValueOrDefault() != 0 || tran.LaborTime.GetValueOrDefault() != 0)
			{
				CreateLaborLineProdCost(tran, AMLaborCode.PK.Find(this, tran.LaborCodeID), AMTranType.Labor);
				tran = TranRecs.Cache.LocateElse2(tran);
			}

			BuildRelatedTransactions(doc, tran, moveOperationQtyTotals, prodItem);

			foreach (var operTotal in moveOperationQtyTotals.OperationTotals.Values.OrderBy(x => x.ProdOper.OperationCD))
			{
				if (operTotal.CurrentMoveBaseQty == 0) continue;

				var moveQtyTran = CreateProdCostFromTranNonCost(tran);
				moveQtyTran.TranType = AMTranType.OperMoveQty;
				moveQtyTran.OperationID = operTotal.ProdOper.OperationID;
				moveQtyTran.Qty = operTotal.CurrentMoveBaseQty;
				if (tran.DocType != AMDocType.Disassembly && tran.OperationEqualTo(operTotal.ProdOper))
				{
					moveQtyTran.Qty = tran.IsScrap == true ? 0m : tran.BaseQty.GetValueOrDefault();
					moveQtyTran.QtyScrapped = tran.BaseQtyScrapped.GetValueOrDefault();
				}
				moveQtyTran.BaseQty = moveQtyTran.Qty;
				moveQtyTran.BaseQtyScrapped = moveQtyTran.QtyScrapped;
				moveQtyTran.TranDesc = BuildTransactionDescription(AMTranType.OperMoveQty, operTotal.ProdOper.OperationCD);
				TranCosts.Insert(moveQtyTran);
			}
		}

		protected virtual void ProcessScrapLines(List<ScrapLine> scrapLines, INProductionEntry? inGraph)
		{
			foreach (var scrapLine in scrapLines)
			{
				ProcessScrapLine(scrapLine, inGraph);
			}
		}

		protected virtual void ProcessScrapLine(ScrapLine scrapLine, INProductionEntry? inGraph)
		{
			if (scrapLine.MoveTransaction.Released.GetValueOrDefault())
			{
				return;
			}

			var isQuarantine = scrapLine.MoveTransaction.IsScrap == true && scrapLine.MoveTransaction.ScrapAction == ScrapAction.Quarantine;
			var operations = scrapLine.MoveOperQtyTotals.OperationsList.OrderBy(x => x.OperationCD).ToList();

			//For scrap we want the total being moved for the transaction operation which will apply to that operation and all previous operations
			var tranTransactionTotalMoveBaseQty = scrapLine.MoveOperQtyTotals.GetOperationTotal(scrapLine.MoveTransaction.OrderType,
				scrapLine.MoveTransaction.ProdOrdID, scrapLine.MoveTransaction.OperationID)?.TransactionTotalMoveBaseQty ?? 0m;

			var excludedOperations = operations.Where(r => r.OperationGreaterThan(scrapLine.MoveTransaction, operations)).ToList();
			var includedOperations = operations.Where(r => !r.OperationGreaterThan(scrapLine.MoveTransaction, operations)).ToList();

			var prodOperCosts = GetScrapAmounts(scrapLine.MoveTransaction, scrapLine.InventoryItem, scrapLine.MoveOperQtyTotals, scrapLine.ProdItem, includedOperations, excludedOperations, scrapLine.MoveTransaction.UOM, tranTransactionTotalMoveBaseQty);
			foreach (var operResult in prodOperCosts.OperationResults)
			{
				CreateScrapTranCost(scrapLine.MoveTransaction, operResult.ProdOper, operResult.TotalAmount);
			}

			if (!isQuarantine || inGraph == null)
			{
				return;
			}

			var inGraphExt = inGraph.GetExtension<INProductionEntryAMExtension>();
			inGraphExt.PopulateINReceiptAttributes(scrapLine.MoveDoc);
			inGraphExt.CreateStockItemINAdjustmentLines(scrapLine.MoveDoc, scrapLine.MoveTransaction, scrapLine.MoveTransactionSplits, prodOperCosts.UnitAmount);
		}

		protected virtual ProductionOperationCostResults GetScrapAmounts(AMMTran moveTransaction, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperQtyTotals, AMProdItem prodItem,
			List<AMProdOper> includedOperations, List<AMProdOper> excludedOperations, string tranUom, decimal remainingQty)
		{
			var prodCostResults = new ProductionOperationCostResults(prodItem);
			if (moveTransaction == null || moveTransaction.QtyScrapped.GetValueOrDefault() == 0 || remainingQty == 0)
			{
				return prodCostResults;
			}
			
			if (prodItem.CostMethod == CostMethod.Actual)
			{
				foreach (var prodOper in includedOperations)
				{
					var totalMaterialCost = GetBackflushMaterialAmount(prodOper);
					var totalWipCost = GetCachedTranCostsWipTotalByOperation(prodOper);
					var estimatedWipBalance = prodOper.WIPTotal.GetValueOrDefault() + totalMaterialCost + totalWipCost - prodOper.WIPComp.GetValueOrDefault();
#if DEBUG
					AMDebug.TraceWriteMethodName($"[Actual Cost Order] BFMatl: {totalMaterialCost}; Cached WIP: {totalWipCost}; Estimated WIP {estimatedWipBalance}; remainingQty: {remainingQty}; QtyScrapped: {moveTransaction.QtyScrapped.GetValueOrDefault()}");
#endif
					var unit = estimatedWipBalance / remainingQty;
					prodCostResults.AddOperationCost(prodOper, unit, unit * moveTransaction.QtyScrapped.GetValueOrDefault());
				}

				return prodCostResults;
			}

			var prodCostCalculatorExt = this.GetExtension<ProductionCostCalculatorExt>();
			var operExpectedCost = prodCostCalculatorExt.GetEstimatedUnitCostByOperation(moveTransaction, inventoryItem, prodItem, moveOperQtyTotals, excludedOperations);
			foreach (var operResult in operExpectedCost.OperationResults)
			{
				var expectedUnitCost = operResult.ProdOper.TotalQty.GetValueOrDefault() == 0
				? 0m
				: operResult.TotalExpectedCost.GetValueOrDefault() / operResult.ProdOper.TotalQty.GetValueOrDefault();
#if DEBUG
				AMDebug.TraceWriteMethodName($"[Estimated/Standard Cost Order] operExpectedCost: {operExpectedCost}; TotalQty: {operResult.ProdOper.TotalQty.GetValueOrDefault()}; QtyScrapped: {moveTransaction.QtyScrapped.GetValueOrDefault()}");
#endif
				prodCostResults.AddOperationCost(operResult.ProdOper, expectedUnitCost, expectedUnitCost * moveTransaction.QtyScrapped.GetValueOrDefault());
			}

			return prodCostResults;
		}

		protected virtual AMTranCost CreateScrapTranCost(AMMTran moveTransaction, AMProdOper prodOper, decimal tranAmount)
		{
			if (tranAmount == 0)
			{
				return null!;
			}

			var tranType = moveTransaction.ScrapAction == ScrapAction.Quarantine
				? AMTranType.ScrapQuarantine
				: AMTranType.ScrapWriteOff;

			var reasonCode = CS.ReasonCode.PK.Find(this, moveTransaction.ReasonCodeID) ?? throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<AMMTran.reasonCodeID>(TranRecs.Cache));
			var tranCost = CreateProdCostFromTran(moveTransaction);
			if (tranCost != null)
			{
				tranCost.AcctID = reasonCode.AccountID;
				tranCost.SubID = GLAccountHelper.GetReasonCodeSubID(this, moveTransaction, reasonCode);
				tranCost.TranType = tranType;
				tranCost.OperationID = prodOper.OperationID;
				tranCost.ReasonCodeID = moveTransaction.ReasonCodeID;
				tranCost.TranDesc = Messages.GetLocal(Messages.ForOperation, AMTranType.GetTranDescription(tranType), prodOper.OperationCD);
				tranCost.ReferenceCostID = moveTransaction.ReasonCodeID;
				tranCost.Qty = moveTransaction.IsScrap.GetValueOrDefault() ? moveTransaction.Qty : moveTransaction.QtyScrapped;
				tranCost.BaseQty = moveTransaction.IsScrap.GetValueOrDefault() ? moveTransaction.BaseQty : moveTransaction.BaseQtyScrapped;
				tranCost = SetTranAmount(tranCost, tranAmount);
				var insertedTran = TranCosts.Insert(tranCost);
				if (insertedTran?.SubID == null) { throw new PXException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<AMTranCost.subID>(TranCosts.Cache)); }
				return insertedTran;
			}
			return null!;
		}

		protected virtual AMMTran SetLastOperUnitCost(AMBatch doc, AMMTran tran, List<AMMTranSplit> splits, InventoryItem inventoryItem, AMProdItem prodItem,
			AMProdOper prodOper, MoveOperationQtyTotals moveOperationQtyTotals, INProductionEntry? inGraph)
		{
			decimal? tranAmt = null;
			var repeatLastOperTran = GetFirstCachedSameOrderOperationTran(tran);
			var isRepeatLine = repeatLastOperTran != null;
			if (isRepeatLine)
			{
				tran.UnitCost = repeatLastOperTran!.UnitCost;
				if (prodItem.CostMethod != CostMethod.Standard)
				{
					CopyWipCompleteCostEntries(tran, prodOper, repeatLastOperTran);
				}

				tranAmt = repeatLastOperTran.TranAmt.GetValueOrDefault();
			}

			if (!isRepeatLine && tran.Qty.GetValueOrDefault() < 0)
			{
				var previouslyReturnedQty = GetCachedProcessedOrderBaseQty(tran);
				var returnOperationResults = CalculateOperationReturnCost(tran, prodItem, inventoryItem, moveOperationQtyTotals);
				if (prodItem.CostMethod != CostMethod.Standard)
				{
					CreateWipCompleteCostEntries(tran, prodOper, returnOperationResults);
				}

				tran.UnitCost = Math.Abs(returnOperationResults.UnitAmount);
				tranAmt = Math.Abs(returnOperationResults.TotalAmount) * -1;
			}

			if (!isRepeatLine && tran.Qty.GetValueOrDefault() > 0)
			{
				var operationResults = CalculateOperationCosts(tran, prodItem, inventoryItem, moveOperationQtyTotals,
					TranCosts.Cache.Cached.RowCast<AMTranCost>().Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()).ToList());

				// The standard cost for the item will return within the operation results unit amount. 
				//  There is no need to update the operations as standard cost items skip the update to totals by operation.
				if (prodItem.CostMethod != CostMethod.Standard)
				{
					CreateWipCompleteCostEntries(tran, prodOper, operationResults);
				}

				//a receipt can't go into inventory at a negative unit cost
				tran.UnitCost = operationResults.UnitAmount.NotLessZero();
			}

			tran.UnitCost = UomHelper.PriceCostRound(tran.UnitCost.GetValueOrDefault());
			tran = TranRecs.Update(tran);
			tranAmt ??= PXFormulaAttribute.Evaluate<AMMTran.tranAmt>(TranRecs.Cache, tran) as decimal? ?? 0m;
			
			if (tran.TranAmt != tranAmt)
			{
				tran.TranAmt = PXCurrencyAttribute.BaseRound(this, tranAmt);
			}

			if (tran.Qty.GetValueOrDefault() != 0m)
			{
				if (inGraph == null) throw new ArgumentNullException(nameof(inGraph));

				var inGraphExt = inGraph.GetExtension<INProductionEntryAMExtension>();
				inGraphExt.PopulateINReceiptAttributes(doc);
				inGraphExt?.CreateTranLine(doc, tran, splits, inventoryItem);
			}

			return tran;
		}

		/// <summary>
		/// Looking for a matching transaction already processed for the same order, operation, and qty.
		/// </summary>
		protected virtual AMMTran GetFirstCachedSameOrderOperationTran(AMMTran tran)
			=> TranRecs.Cache.Cached.RowCast<AMMTran>()
					.Where(r => !TranRecs.Cache.GetStatus(r).IsDeleted()
						&& r.DocType == tran.DocType
						&& r.BatNbr == tran.BatNbr
						&& r.OrderType == tran.OrderType
						&& r.ProdOrdID == tran.ProdOrdID
						&& r.OperationID == tran.OperationID
						&& r.InventoryID == tran.InventoryID
						&& r.SiteID == tran.SiteID
						&& r.Qty == tran.Qty
						&& r.QtyScrapped == tran.QtyScrapped
						&& r.LineNbr != tran.LineNbr
						&& r.Selected == true)
					.FirstOrDefault();

		/// <summary>
		/// For the same transaction what has already been processed for the same order.
		/// </summary>
		protected virtual decimal GetCachedProcessedOrderBaseQty(AMMTran tran)
		{
			var retBaseQty = 0m;
			var isReturnQtyCheck = tran.BaseQty.GetValueOrDefault() < 0;
			foreach (AMMTran updatedTran in this.TranRecs.Cache.Updated)
			{
				//exclude self and unselected (which is the indicator for processed). Also we are matching by same order/oper
				if (updatedTran.DocType != tran.DocType || updatedTran.BatNbr != tran.BatNbr ||
					!updatedTran.Selected.GetValueOrDefault() || updatedTran.LineNbr == tran.LineNbr ||
					updatedTran.OrderType == null || updatedTran.OrderType != tran.OrderType ||
					updatedTran.ProdOrdID != tran.ProdOrdID || updatedTran.OperationID != tran.OperationID)
				{
					continue;
				}

				if (isReturnQtyCheck && updatedTran.BaseQty.GetValueOrDefault() >= 0 ||
					!isReturnQtyCheck && updatedTran.BaseQty.GetValueOrDefault() < 0)
				{
					continue;
				}

				retBaseQty += updatedTran.BaseQty.GetValueOrDefault();
			}

			return retBaseQty;
		}

		/// <summary>
		/// Process indirect labor lines only. This is labor not linked to a production order.
		/// </summary>
		protected virtual void ProcessIndirectLaborLine(AMMTran tran)
			=> CreateLaborLineProdCost(tran, AMLaborCode.PK.Find(this, tran?.LaborCodeID), AMTranType.IndirectLabor);

		protected virtual AMTranCost? CreateLaborLineProdCost(AMMTran tran, AMLaborCode laborCode, string tranType)
		{
			if (tran == null
				|| tran.Released.GetValueOrDefault())
			{
				return null;
			}

			if (laborCode == null)
			{
				throw new PXException(Messages.GetLocal(Messages.MissingLaborCode), tran.LaborCodeID.TrimIfNotNullEmpty());
			}

			tran.AcctID = laborCode.LaborAccountID;
			tran.SubID = laborCode.LaborSubID;

			if (tranType == AMTranType.IndirectLabor)
			{
				if (laborCode.OverheadAccountID == null || laborCode.OverheadSubID == null)
				{
					throw new PXException(Messages.GetLocal(Messages.OverheadAccountRequiredIndirectLabor), tran.LaborCodeID.TrimIfNotNullEmpty());
				}

				tran.WIPAcctID = laborCode.OverheadAccountID;
				tran.WIPSubID = laborCode.OverheadSubID;
			}

			var emp = EP.EPEmployee.PK.Find(this, tran.EmployeeID);
			var descCodes = string.IsNullOrWhiteSpace(emp?.AcctCD)
				? tran.LaborCodeID
				: string.Join(",", tran.LaborCodeID.TrimIfNotNullEmpty(), emp?.AcctCD.TrimIfNotNullEmpty());

			if (tran.ExtCost.GetValueOrDefault() != 0 || tran.LaborTime.GetValueOrDefault() != 0)
			{
				var tranCost = CreateProdCostFromTran(tran);
				if (tranCost != null)
				{
					tranCost.TranType = tranType;
					tranCost.TranDesc = BuildTransactionDescription(tranType, descCodes);
					tranCost.LaborTime = tran.LaborTime.GetValueOrDefault();
					tranCost = SetTranAmount(tranCost, tran.ExtCost.GetValueOrDefault());
					tranCost.ReferenceCostID = emp?.AcctCD;
					return TranCosts.Insert(tranCost);
				}
			}

			TranRecs.Update(tran);
			return null;
		}

		public virtual AMTranCost SetTranAmount(AMTranCost tranCost, decimal? tranAmount)
		{
			if (tranAmount.GetValueOrDefault() == 0) { return tranCost; }
			tranCost.TranAmt = PXCurrencyAttribute.BaseRound(this, tranAmount);
			tranCost.IsGLEntry = tranCost.TranAmt.GetValueOrDefault() != 0;
			tranCost.IsWIPDebit = tranCost.TranAmt.GetValueOrDefault() > 0;
			return tranCost;
		}

		public virtual AMTranCost CreateProdCostFromTran(AMMTran tran)
		{
			var row = CreateProdCostFromTranNonCost(tran);
			row.AcctID = tran.AcctID;
			row.SubID = tran.SubID;
			row.WIPAcctID = tran.WIPAcctID;
			row.WIPSubID = tran.WIPSubID;
			row.ProjectID = tran.ProjectID;
			row.TaskID = tran.TaskID;
			row.CostCodeID = tran.CostCodeID;
			return row;
		}

		public virtual AMTranCost CreateProdCostFromTranNonCost(AMMTran tran)
			=> new AMTranCost
			{
				OrigDocType = tran.DocType,
				OrigBatNbr = tran.BatNbr,
				OrigLineNbr = tran.LineNbr,
				BranchID = tran.BranchID,
				FinPeriodID = tran.FinPeriodID,
				TranPeriodID = tran.TranPeriodID,
				TranDate = tran.TranDate,
				OrderType = tran.OrderType,
				ProdOrdID = tran.ProdOrdID,
				OperationID = tran.OperationID,
				InventoryID = tran.InventoryID
			};

		public virtual string BuildTransactionDescription(string tranType, string? costDesc)
		{
			string tranDesc = AMTranType.GetTranDescription(tranType);

			if (!string.IsNullOrWhiteSpace(tranDesc) && !string.IsNullOrWhiteSpace(costDesc))
			{
				tranDesc = $"{tranDesc.Trim()}: {costDesc!.Trim()}";
			}

			return tranDesc;
		}

		/// <summary>
		/// To process...
		/// - backflush labor
		/// - machine
		/// - backflush material
		/// - tool
		/// - overhead
		/// </summary>
		protected virtual void BuildRelatedTransactions(AMBatch doc, AMMTran moveTransaction, MoveOperationQtyTotals moveOperQtyTotals, AMProdItem prodItem)
		{
			if (moveTransaction == null || string.IsNullOrWhiteSpace(moveTransaction.ProdOrdID))
			{
				return;
			}

			if (prodItem == null)
			{
				throw new PXException(Messages.GetLocal(Messages.RecordMissing,
						Common.Cache.GetCacheName(typeof(AMProdItem))));
			}

			var lastOperQtyComplete = prodItem.QtytoProd.GetValueOrDefault();
			var lastOperQtyCompleteBase = prodItem.BaseQtytoProd.GetValueOrDefault();

			if (moveOperQtyTotals == null || moveOperQtyTotals.OperationTotals.Count == 0)
			{
				throw new PXArgumentException(nameof(moveOperQtyTotals));
			}

			// Operation totals are stored in reverse order of operations (highest oper first) - make sure we are processing lowest to highest order
			var operationQtyTotals = moveOperQtyTotals.OperationTotals.Values.OrderBy(x => x.ProdOper.OperationCD);

			string[] uniqueMachineWorkcenters = operationQtyTotals.Where(r => r.CurrentMoveBaseQty != 0 && r.ProdOper.MachineUnits != 0 && r.ProdOper.MachineUnitTime != 0)
				.Select(o => o.ProdOper.WcID).Distinct().ToArray() ?? new string[] { };
			string[] uniqueWorkcenters = operationQtyTotals.Where(r => r.CurrentMoveBaseQty != 0 && r.ProdOper.RunUnits != 0 && r.ProdOper.RunUnitTime != 0)
				.Select(o => o.ProdOper.WcID).Distinct().ToArray() ?? new string[] { };
			var allWcLaborData = GetAllWorkCenterLaborData(uniqueWorkcenters);

			var allWCMachines = CanQueryMachines
				? SelectFrom<AMWorkCenterMachine>
					.Where<AMWorkCenterMachine.curyIDMachine.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<AMWorkCenterMachine.curyIDWorkcenter.IsEqual<AccessInfo.baseCuryID.FromCurrent>>
					.And<AMWorkCenterMachine.wcID.IsIn<@AMP.AsUnicodeString>>>
					.View.Select(this, new[] { uniqueMachineWorkcenters }).ToFirstTableList()
				: new List<AMWorkCenterMachine>();

			var allTools = CanQueryTools
				? SelectFrom<AMProdToolMst>
					.Where<AMProdToolMst.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdToolMst.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(this, prodItem.OrderType, prodItem.ProdOrdID).ToFirstTableList()
				: new List<AMProdToolMst>();

			var allOverheads = CanQueryOverheads
				? SelectFrom<AMProdOverhead>
					.Where<AMProdOverhead.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<AMProdOverhead.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdOverhead.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>
						.View.Select(this, prodItem.OrderType, prodItem.ProdOrdID).ToFirstTableList()
				: new List<AMProdOverhead>();

			foreach (var operationQtyTotal in operationQtyTotals)
			{
				var amProdOper = operationQtyTotal.ProdOper;
				if (operationQtyTotal.CurrentMoveBaseQty != 0)
				{
					CreateBackflushLaborCost(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty,
						operationQtyTotal.CurrentMoveVarLaborTime + operationQtyTotal.CurrentMoveFixLaborTime, prodItem, allWcLaborData.Where(r => r.WcID == amProdOper.WcID).FirstOrDefault());

					CreateMachineCost(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, prodItem, allWCMachines.Where(r => r.WcID == amProdOper.WcID).ToList());
					if (doc.DocType != AMDocType.Disassembly)
					{
						CreateBackflushMaterial(doc, amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, prodItem); 
					}
					CreateToolCost(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, prodItem, allTools.Where(r => r.OperationID == amProdOper.OperationID).ToList());
				}

				if (operationQtyTotal.CurrentMoveBaseQty != 0 || prodItem.IsOnTimeOverhead.GetValueOrDefault())
				{
					CreateOverheadCost(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, prodItem, allOverheads.Where(r => r.OperationID == amProdOper.OperationID).ToList()); 
				}
			}
		}

		protected virtual List<AMWCShiftLaborCode> GetAllWorkCenterLaborData(string[] workcenterIDs)
		{
			var returnList = new List<AMWCShiftLaborCode>();
			if (workcenterIDs.Length == 0)
			{
				return returnList;
			}

			foreach (PXResult<AMWCShiftLaborCode, EPShiftCodeRate, AMWCCury> result in SelectFrom<AMWCShiftLaborCode>
				.LeftJoin<EPShiftCodeRate>
					.On<AMWCShiftLaborCode.shiftID.IsEqual<EPShiftCodeRate.shiftID>
					.And<EPShiftCodeRate.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
				.LeftJoin<AMWCCury>
					.On<AMWCShiftLaborCode.wcID.IsEqual<AMWCCury.wcID>
					.And<AMWCCury.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
				.Where<AMWCShiftLaborCode.wcID.IsIn<@AMP.AsUnicodeString>>
				.View.Select(this, new[] { workcenterIDs }))
			{
				var wc = result.GetItem<AMWCShiftLaborCode>();
				var shiftCodeRate = result.GetItem<EPShiftCodeRate>();
				var wcCury = result.GetItem<AMWCCury>();

				var wcCost = wcCury?.StdCost ?? 0m;
				if (shiftCodeRate?.CuryID != null)
				{
					(decimal? shftDiff, string diffType) = ShiftMaint.GetShiftDiffAndType(shiftCodeRate);
					wc.ShiftDifferentialCost = ShiftDiffType.GetShiftDifferentialCost(wcCost, shftDiff, diffType);
				}
				else
				{
					wc.ShiftDifferentialCost = wcCost;
				}

				returnList.Add(wc);
			}

			return returnList;
		}

		[Obsolete]
		protected virtual void CreateBackflushLaborCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, int laborTime, bool reverseCost, AMProdItem prodItem, AMWCShiftLaborCode workcenterLaborCode) { }

		protected virtual void CreateBackflushLaborCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, int laborTime, AMProdItem prodItem, AMWCShiftLaborCode workcenterLaborCode)
		{
			if (!amProdOper.BFlush.GetValueOrDefault() || currentFgQty == 0 || workcenterLaborCode == null)
			{
				return;
			}

			var tranAmount = laborTime == 0 ? 0 : UomHelper.PriceCostRound(laborTime.ToHours(9) * workcenterLaborCode.ShiftDifferentialCost.GetValueOrDefault());

			// We need this entry always for at least time even if at zero cost. The time later updates the operation time.
			var laborCostTran = CreateProdCostFromTran(productionAmmTran);
			if (laborCostTran != null)
			{
				laborCostTran.TranType = AMTranType.BFLabor;
				laborCostTran.OperationID = amProdOper.OperationID;
				laborCostTran.Qty = currentFgQty;
				laborCostTran.BaseQty = currentFgQty;
				laborCostTran.LaborTime = laborTime;
				laborCostTran.AcctID = workcenterLaborCode.LaborAccountID;
				laborCostTran.SubID = workcenterLaborCode.LaborSubID;
				laborCostTran.TranDesc = BuildTransactionDescription(AMTranType.Labor, workcenterLaborCode.WcID);
				laborCostTran.ReferenceCostID = workcenterLaborCode.WcID;
				laborCostTran.CostRefNoteID = workcenterLaborCode.NoteID;
				laborCostTran.LaborCodeID = workcenterLaborCode.LaborCodeID;
				TranCosts.Insert(SetTranAmount(laborCostTran, tranAmount));
			}
		}

		[Obsolete]
		protected virtual void CreateOverheadCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty,
			bool reverseCost, AMProdItem prodItem, List<AMProdOverhead> productionOverheads) { }

		protected virtual void CreateOverheadCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, AMProdItem prodItem, List<AMProdOverhead> productionOverheads)
		{
			var scrapQty = productionAmmTran.OrderType.EqualsWithTrim(amProdOper.OrderType) &&
						   productionAmmTran.ProdOrdID.EqualsWithTrim(amProdOper.ProdOrdID) &&
						   productionAmmTran.OperationID == amProdOper.OperationID
				? productionAmmTran.BaseQtyScrapped.GetValueOrDefault()
				: 0m;

			var relatedTranCosts = productionOverheads.Count == 0 ? new List<AMTranCost>() : GetCachedTranCosts(productionAmmTran);
			foreach(var prodOverhead in productionOverheads)
			{
				if (prodOverhead.CostRate.GetValueOrDefault() == 0m ||
					(currentFgQty == 0 && !prodOverhead.OvhdType.IsIn(OverheadType.VarLaborHrs, OverheadType.VarLaborCost)))
				{
					continue;
				}

				var ovhdAmt = CalcOverheadAmount(productionAmmTran, prodOverhead, currentFgQty.GetValueOrDefault(), scrapQty, relatedTranCosts);
				if (ovhdAmt == 0)
				{
					continue;
				}

				var tranType = prodOverhead.OvhdType == OverheadType.FixedType
					? AMTranType.FixOvhd
					: AMTranType.VarOvhd;

				var overheadCostTran = CreateProdCostFromTran(productionAmmTran);
				if (overheadCostTran != null)
				{
					overheadCostTran.TranType = tranType;
					overheadCostTran.OperationID = amProdOper.OperationID;
					overheadCostTran.Qty = currentFgQty;
					overheadCostTran.BaseQty = currentFgQty;
					overheadCostTran.AcctID = prodOverhead.AcctID;
					overheadCostTran.SubID = prodOverhead.SubID;
					overheadCostTran.TranDesc = BuildTransactionDescription(tranType, prodOverhead.OvhdID);
					overheadCostTran.ReferenceCostID = prodOverhead.OvhdID;
					overheadCostTran.CostRefNoteID = prodOverhead.NoteID;
					TranCosts.Insert(SetTranAmount(overheadCostTran, ovhdAmt));
				}
			}
		}

		protected virtual void CreateOverheadCost(AMBatch doc, AMProdOverhead prodOverhead, AMProdItem prodItem, decimal overheadAmount)
		{
			if (overheadAmount == 0)
			{
				return;
			}

			var tranType = prodOverhead.OvhdType == OverheadType.FixedType
				? AMTranType.FixOvhd
				: AMTranType.VarOvhd;

			var tranCost = new AMTranCost
			{
				OrigDocType = doc.DocType,
				OrigBatNbr = doc.BatNbr,
				BranchID = doc.BranchID,
				FinPeriodID = doc.FinPeriodID,
				TranPeriodID = doc.TranPeriodID,
				TranDate = doc.TranDate,
				OrderType = prodOverhead.OrderType,
				ProdOrdID = prodOverhead.ProdOrdID,
				OperationID = prodOverhead.OperationID,
				InventoryID = prodItem.InventoryID,
				TranType = tranType,
				AcctID = prodOverhead.AcctID,
				SubID = prodOverhead.SubID,
				WIPAcctID = prodItem.WIPAcctID,
				WIPSubID = prodItem.WIPSubID,
				TranDesc = BuildTransactionDescription(tranType, prodOverhead.OvhdID),
				ReferenceCostID = prodOverhead.OvhdID,
				CostRefNoteID = prodOverhead.NoteID,
				ProjectID = ProjectDefaultAttribute.NonProject()
			};

			if (prodItem.UpdateProject.GetValueOrDefault())
			{
				tranCost.ProjectID = prodItem.ProjectID;
				tranCost.TaskID = prodItem.TaskID;
				tranCost.CostCodeID = prodItem.CostCodeID;
			}

			TranCosts.Insert(SetTranAmount(tranCost, overheadAmount));
		}

		[Obsolete]
		protected virtual decimal CalcOverheadAmount(AMMTran productionAmmTran, AMProdOverhead prodOverhead, decimal baseMoveQty, decimal scrapQty, List<AMTranCost> relatedTranCosts, bool isReturn) { throw new NotImplementedException(); }

		protected virtual decimal CalcOverheadAmount(AMMTran productionAmmTran, AMProdOverhead prodOverhead, decimal baseMoveQty, decimal scrapQty, List<AMTranCost> relatedTranCosts)
		{
			if (prodOverhead == null || string.IsNullOrWhiteSpace(prodOverhead.OvhdID) || relatedTranCosts == null)
			{
				return 0;
			}

			var ovhdAmt = 0m;
			var factorCostRate = prodOverhead.OFactor.GetValueOrDefault() * prodOverhead.CostRate.GetValueOrDefault();
			switch (prodOverhead.OvhdType)
			{
				case OverheadType.FixedType:
					if (prodOverhead.TotActCost.GetValueOrDefault() == 0)
					{
						//Look to see if fixed amount already pushed to another line for this operation. Fixed is only posted once.
						var existingFixedCost = TranCosts.Cache.Cached.RowCast<AMTranCost>()
							.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()
								&& r.OrderType == prodOverhead.OrderType
								&& r.ProdOrdID == prodOverhead.ProdOrdID
								&& r.OperationID == prodOverhead.OperationID
								&& r.CostRefNoteID == prodOverhead.NoteID)
							.FirstOrDefault();
						if (existingFixedCost?.TranAmt == null)
						{
							ovhdAmt = factorCostRate;
						}
					}
					break;

				case OverheadType.VarLaborHrs:
					var laborTime = relatedTranCosts.Where(r => r.OperationID == prodOverhead.OperationID
						&& r.TranType.IsIn(AMTranType.Labor, AMTranType.BFLabor)).Sum(s => s.LaborTime.GetValueOrDefault());
					ovhdAmt = factorCostRate * laborTime.ToHours(9);
					break;

				case OverheadType.VarMachHrs:
					// Qty for machine entry stored in machines hours.
					var machineHours = relatedTranCosts.Where(r => r.OperationID == prodOverhead.OperationID
						&& r.TranType == AMTranType.Machine).Sum(s => s.Qty.GetValueOrDefault());
					ovhdAmt = factorCostRate * machineHours;
					break;

				case OverheadType.VarLaborCost:
					var laborCost = relatedTranCosts.Where(r => r.OperationID == prodOverhead.OperationID
						&& r.TranType.IsIn(AMTranType.Labor, AMTranType.BFLabor)).Sum(s => s.TranAmt.GetValueOrDefault());
					ovhdAmt = factorCostRate * laborCost;
					break;

				case OverheadType.VarMatlCost:
					var totalMaterialCost = productionAmmTran.DocType == AMDocType.Disassembly
						? GetDisassemblyMaterialAmount(productionAmmTran, prodOverhead.OperationID)
						: GetBackflushMaterialAmount(productionAmmTran, prodOverhead.OperationID);
					ovhdAmt = factorCostRate * totalMaterialCost;
					break;

				case OverheadType.VarQtyComp:
					if (Math.Abs(scrapQty) > Math.Abs(baseMoveQty))
					{
						break;
					}
					var qtyComp = baseMoveQty - scrapQty;
					ovhdAmt = factorCostRate * qtyComp;
					break;

				default:
					ovhdAmt = factorCostRate * baseMoveQty;
					break;
			}

			return ovhdAmt;
		}

		protected virtual void CreateBackflushMaterial(AMBatch doc, AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, AMProdItem prodItem)
		{
			var exceptionList = new List<string>();
			var matlbuilder = new MaterialTranBuilder(this)
			{
				IsBackflush = true
			};
			var ammTrans = new List<AMMTran>();

			if (BackflushMaterialGraph.IsValueCreated)
			{
				foreach (var t in GetMatlGraphInsertedTrans(BackflushMaterialGraph.Value))
				{
					matlbuilder.AddBuiltTranLine(t);
				} 
			}

			foreach (PXResult<AMProdMatl, AMOrderType, InventoryItem, INLotSerClass> result in PXSelectJoin<AMProdMatl,
				InnerJoin<AMOrderType, On<AMProdMatl.orderType, Equal<AMOrderType.orderType>>,
				InnerJoin<InventoryItem, On<AMProdMatl.inventoryID, Equal<InventoryItem.inventoryID>>,
				LeftJoin<INLotSerClass, On<InventoryItem.lotSerClassID, Equal<INLotSerClass.lotSerClassID>>>>>,
				Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
					And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
					And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
					And<AMProdMatl.bFlush, Equal<True>>>>>
				>.Select(this, amProdOper.OrderType, amProdOper.ProdOrdID, amProdOper.OperationID))
			{
				var amProdMatlBflush = result.GetItem<AMProdMatl>();
				var inventoryItem = result.GetItem < InventoryItem>();
				var orderType = result.GetItem < AMOrderType>();

				if (amProdMatlBflush == null || string.IsNullOrWhiteSpace(amProdMatlBflush.ProdOrdID) || string.IsNullOrWhiteSpace(inventoryItem?.InventoryCD))
				{
					continue;
				}

				var siteId = prodItem.SiteID;
				int? locationId = null;
				if (amProdMatlBflush.SiteID != null)
				{
					siteId = amProdMatlBflush.SiteID;
					locationId = amProdMatlBflush.LocationID;
				}

				var trans = matlbuilder.BuildTransactions(
						amProdMatlBflush,
						inventoryItem,
						(INLotSerClass)result,
						GetQuantityToIssue(amProdMatlBflush, currentFgQty),
						amProdMatlBflush.UOM,
						siteId,
						locationId,
						out var newException
					);

				if (newException != null && orderType != null && orderType.BackflushUnderIssueMaterial == SetupMessage.ErrorMsg)
				{
					exceptionList.Add(newException);
				}

				if (trans != null && trans.Count > 0)
				{
					ammTrans.AddRange(trans);
				}
			}

			if (exceptionList.Count > 0)
			{
				throw new PXException(string.Join("; ", exceptionList));
			}

			if (ammTrans == null || ammTrans.Count == 0)
			{
				return;
			}

			if (!BackflushMaterialGraph.IsValueCreated && ammTrans.Count > 0)
			{
				var existingBFMatlBatch = GetExistingBackflushMatlBatch(doc);
				if (existingBFMatlBatch?.BatNbr != null)
				{
					BackflushMaterialGraph.Value.batch.Current = existingBFMatlBatch;
					foreach (AMMTran existingTran in BackflushMaterialGraph.Value.transactions.Select())
					{
						BackflushMaterialGraph.Value.transactions.Delete(existingTran);
					}
				}

				SyncMaterialGraph(doc);
			}

			MaterialTranBuilder.CacheProdMatlToGraph(BackflushMaterialGraph.Value, matlbuilder.CachedProdMatl);
			MaterialTranBuilder.CreateMaterialTransaction(BackflushMaterialGraph.Value, ammTrans, productionAmmTran);
		}

		[Obsolete]
		protected virtual void CreateMachineCost(AMProdOper prodOper, AMMTran productionAmmTran, decimal currentFgQty,
			bool reverseCost, AMProdItem prodItem, List<AMWorkCenterMachine> workCenterMachines) { }

		protected virtual void CreateMachineCost(AMProdOper prodOper, AMMTran productionAmmTran, decimal currentFgQty, AMProdItem prodItem, List<AMWorkCenterMachine> workCenterMachines)
		{
			if (prodOper.MachineUnitTime == 0 || !workCenterMachines.Any())
			{
				return;
			}

			var newHours = 0m;
			var machUnitsPerHour = UomHelper.Round(60m * prodOper.MachineUnits.GetValueOrDefault() / prodOper.MachineUnitTime.GetValueOrDefault(), 10);
			if (currentFgQty != 0m && machUnitsPerHour != 0m)
			{
				newHours = currentFgQty / machUnitsPerHour;
			}

			if (newHours == 0)
			{
				return;
			}

			var machineTime = (newHours * 60).ToCeilingInt();
			foreach (var wcMachine in workCenterMachines)
			{
				if (wcMachine == null || string.IsNullOrWhiteSpace(wcMachine.MachID))
				{
					continue;
				}

				if (!wcMachine.ActiveFlg.GetValueOrDefault())
				{
					PXTrace.WriteInformation(Messages.GetLocal(Messages.MachineIsInactive, wcMachine.MachID));
					continue;
				}

				var machineAcctID = wcMachine.MachAcctID;
				var machineSubID = wcMachine.MachSubID;
				var standardCost = wcMachine.StdCostMachine.GetValueOrDefault();
				if (wcMachine.MachineOverride.GetValueOrDefault())
				{
					standardCost = wcMachine.StdCostWorkcenter.GetValueOrDefault();
					machineAcctID = wcMachine.WCMachAcctID;
					machineSubID = wcMachine.WCMachSubID;
				}

				var tranAmount = newHours * standardCost;
				var machineCostTran = CreateProdCostFromTran(productionAmmTran);
				if (machineCostTran != null)
				{
					machineCostTran.TranType = AMTranType.Machine;
					machineCostTran.OperationID = prodOper.OperationID;
					machineCostTran.LaborTime = machineTime;
					machineCostTran.Qty = newHours;
					machineCostTran.BaseQty = newHours;
					machineCostTran.AcctID = machineAcctID;
					machineCostTran.SubID = machineSubID;
					machineCostTran.TranDesc = BuildTransactionDescription(AMTranType.Machine, wcMachine.MachID);
					machineCostTran.ReferenceCostID = wcMachine.MachID;
					machineCostTran.CostRefNoteID = wcMachine.NoteID;
					TranCosts.Insert(SetTranAmount(machineCostTran, tranAmount));
				}
			}
		}

		[Obsolete]
		protected virtual void CreateToolCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, bool reverseCost, AMProdItem prodItem, List<AMProdToolMst> productionTools) { }

		protected virtual void CreateToolCost(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, AMProdItem prodItem, List<AMProdToolMst> productionTools)
		{
			foreach (var productionTool in productionTools)
			{
				if (productionTool == null || string.IsNullOrWhiteSpace(productionTool.ToolID))
				{
					continue;
				}

				var actualUses = currentFgQty.GetValueOrDefault() * productionTool.QtyReq.GetValueOrDefault();
				if (actualUses == 0)
				{
					continue;
				}

				var tranAmount =  actualUses * productionTool.UnitCost.GetValueOrDefault();

				// Even if cost is zero, we still need this entry to update tools later if qty/usage is set
				var toolCostTran = CreateProdCostFromTran(productionAmmTran);
				if (toolCostTran != null)
				{
					toolCostTran.TranType = AMTranType.Tool;
					toolCostTran.OperationID = amProdOper.OperationID;
					toolCostTran.Qty = actualUses;
					toolCostTran.BaseQty = actualUses;
					toolCostTran.AcctID = productionTool.AcctID;
					toolCostTran.SubID = productionTool.SubID;
					toolCostTran.TranDesc = BuildTransactionDescription(AMTranType.Tool, productionTool.ToolID);
					toolCostTran.ReferenceCostID = productionTool.ToolID;
					toolCostTran.CostRefNoteID = productionTool.NoteID;
					TranCosts.Insert(SetTranAmount(toolCostTran, tranAmount));
				}
			}
		}

		/// <summary>
		/// Grab the current <see cref="AMMTran"/> and <see cref="AMMTranSplit"/> inserted into cache and return as a list to use for processing additional transactions
		/// </summary>
		/// <returns></returns>
		protected virtual List<AMMTran> GetMatlGraphInsertedTrans(MaterialEntry? materialEntryGraph)
		{
			var list = new List<AMMTran>();
			if (materialEntryGraph == null)
			{
				return list;
			}

			foreach (AMMTranSplit insertedProdMatlSplit in materialEntryGraph.splits.Cache.Inserted)
			{
				var tranFromSplit = (AMMTran)insertedProdMatlSplit;
				if (tranFromSplit == null)
				{
					continue;
				}

				var parent = (AMMTran)materialEntryGraph.transactions.Cache.Locate(tranFromSplit);
				if (parent != null)
				{
					if (parent.Qty.GetValueOrDefault() < 0 && tranFromSplit.Qty.GetValueOrDefault() > 0)
					{
						tranFromSplit.Qty *= -1;
						tranFromSplit.BaseQty *= -1;
					}

					tranFromSplit.OrderType = parent.OrderType;
					tranFromSplit.ProdOrdID = parent.ProdOrdID;
					tranFromSplit.OperationID = parent.OperationID;
					tranFromSplit.MatlLineId = parent.MatlLineId;
				}

				list.Add(tranFromSplit);
			}

			return list;
		}

		protected virtual decimal GetQuantityToIssue(AMProdMatl prodMatl, decimal? productionMoveQty)
			=> prodMatl == null || (prodMatl.QtyActual.GetValueOrDefault() != 0 && prodMatl.IsFixedMaterial.GetValueOrDefault())
					? 0m
					: UomHelper.QuantityRound(prodMatl.GetTotalReqQty(productionMoveQty.GetValueOrDefault()));

		protected virtual AMBatch? GetExistingBackflushMatlBatch(AMBatch doc)
			=> doc?.MaterialBatNbr == null ? null : SelectFrom<AMBatch>
			.Where<AMBatch.released.IsEqual<False>
				.And<AMBatch.docType.IsEqual<AMDocType.material>>
				.And<AMBatch.batNbr.IsEqual<@AMP.AsUnicodeString>>>
			.View.Select(this, doc.MaterialBatNbr);

		protected virtual void SyncMaterialGraph(AMBatch origDoc)
		{
			var batch = BackflushMaterialGraph.Value.batch.Current;
			batch ??= BackflushMaterialGraph.Value.batch.Insert();

			batch.TranDate = origDoc.TranDate;
			batch.TranPeriodID = origDoc.TranPeriodID;
			batch.FinPeriodID = origDoc.FinPeriodID;
			batch.OrigDocType = origDoc.DocType;
			batch.OrigBatNbr = origDoc.BatNbr;
			batch.TranDesc = origDoc.TranDesc;
			BackflushMaterialGraph.Value.batch.Current = BackflushMaterialGraph.Value.batch.Update(batch);
		}

		protected virtual void CreateWipCompleteCostEntries(AMMTran tran, AMProdOper prodOper, ProductionOperationCostResults operationResults)
		{
			if (operationResults.TotalAmount <= 0 && tran.Qty.GetValueOrDefault() > 0)
			{
				return;
			}

			foreach (var operationResult in operationResults.OperationResults)
			{
				CreateWipCompleteCostEntry(tran, operationResult);
			}
		}

		protected virtual void CopyWipCompleteCostEntries(AMMTran tran, AMProdOper prodOper, AMMTran copyTran)
		{
			foreach (var copyTranWipComplete in TranCosts.Cache.Cached.RowCast<AMTranCost>()
					.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()
						&& r.OrigLineNbr == copyTran.LineNbr
						&& r.TranType == AMTranType.OperWIPComplete))
			{
				var newWipComplete = CreateWipCompleteCostEntry(tran, null);
				if (newWipComplete == null) continue;

				newWipComplete.OperationID = copyTranWipComplete.OperationID;
				newWipComplete.TranDesc = copyTranWipComplete.TranDesc;
				newWipComplete.TranAmt = copyTranWipComplete.TranAmt;
				TranCosts.Insert(newWipComplete);
			}
		}

		protected virtual AMTranCost? CreateWipCompleteCostEntry(AMMTran tran, ProductionOperationCostResults.OperationCostResult operationResult)
		{
			if (operationResult.TotalAmount == 0 || tran.Qty.GetValueOrDefault() == 0m) return null;

			var tranAmount = PXCurrencyAttribute.BaseRound(this, operationResult.UnitAmount * tran.Qty.GetValueOrDefault());
#if DEBUG
			AMDebug.TraceWriteMethodName($"[{tran.DebuggerDisplay}]-[UnitAmount={operationResult.UnitAmount}; moveQty={tran.Qty.GetValueOrDefault()}; tranAmount={tranAmount}]");
#endif
			if (tranAmount == 0) return null;

			var tranCost = CreateWipCompleteCostEntry(tran, operationResult.ProdOper);
			if (tranCost == null) return null;

			tranCost.TranAmt = tranAmount;
			return TranCosts.Insert(tranCost);
		}

		protected virtual AMTranCost? CreateWipCompleteCostEntry(AMMTran tran, AMProdOper? prodOper)
		{
			var tranCost = CreateProdCostFromTranNonCost(tran);
			tranCost.Qty = tran.Qty.GetValueOrDefault();

			if (prodOper != null)
			{
				tranCost.OperationID = prodOper.OperationID;
				tranCost.TranDesc = BuildTransactionDescription(AMTranType.OperWIPComplete, prodOper.OperationCD);
			}

			tranCost.TranType = AMTranType.OperWIPComplete;
			return tranCost;
		}

		protected virtual ProductionOperationCostResults CalculateOperationCosts(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals, List<AMTranCost> tranCosts)
		{
			//Override via extension
			return new ProductionOperationCostResults(prodItem);
		}

		protected virtual ProductionOperationCostResults CalculateOperationReturnCost(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals)
		{
			//Override via extension
			return new ProductionOperationCostResults(prodItem);
		}

		#region Internal cache lookup

		internal virtual List<AMTranCost> GetCachedTranCosts(AMMTran tran)
			=> TranCosts.Cache.Cached.RowCast<AMTranCost>()
					.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()
						&& r.OrigLineNbr == tran.LineNbr)
					.ToList();

		internal virtual decimal GetCachedTranCostsWipTotalByOperation(IProdOper prodOper)
			=> TranCosts.Cache.Cached.RowCast<AMTranCost>()
					.Where(r => !TranCosts.Cache.GetStatus(r).IsDeleted()
						&& r.OrderType == prodOper.OrderType && r.ProdOrdID == prodOper.ProdOrdID && r.OperationID == prodOper.OperationID
						&& r.IsGLEntry == true)
					.Sum(s => s.TranAmt.GetValueOrDefault());

		internal decimal GetDisassemblyMaterialAmount(AMMTran disassemblyTran, int? operationID)
			=> this.TranRecs.Cache.Cached.RowCast<AMMTran>()
			.Where(r => !this.TranRecs.Cache.GetStatus(r).IsDeleted()
				&& r.DocType == disassemblyTran?.DocType && r.BatNbr == disassemblyTran?.BatNbr && r.LineNbr != disassemblyTran?.LineNbr
				&& !r.IsScrap.GetValueOrDefault() && r.OperationID == operationID)
			.Sum(s => (s.TranAmt.GetValueOrDefault() * s.InvtMult.GetValueOrDefault()));

		internal decimal GetBackflushMaterialAmount(AMMTran tran, int? operationID)
			=> (!BackflushMaterialGraphHasTransactions() || tran == null || operationID == null)
			? 0m
			: BackflushMaterialGraph.Value.transactions.Cache.Cached.RowCast<AMMTran>()
			.Where(r => !BackflushMaterialGraph.Value.transactions.Cache.GetStatus(r).IsDeleted()
			&& r.BatNbr == BackflushMaterialGraph.Value.batch.Current?.BatNbr
			&& r.OrigDocType == tran.DocType && r.OrigBatNbr == tran.BatNbr && r.OrigLineNbr == tran.LineNbr && r.OperationID == operationID)
			.Sum(s => s.TranAmt.GetValueOrDefault());

		internal decimal GetBackflushMaterialAmount(IProdOper prodOper)
			=> !BackflushMaterialGraphHasTransactions()
			? 0m
			: BackflushMaterialGraph.Value.transactions.Cache.Cached.RowCast<AMMTran>()
			.Where(r => !BackflushMaterialGraph.Value.transactions.Cache.GetStatus(r).IsDeleted()
			&& r.BatNbr == BackflushMaterialGraph.Value.batch.Current?.BatNbr
			&& r.OrderType == prodOper.OrderType && r.ProdOrdID == prodOper.ProdOrdID && r.OperationID == prodOper.OperationID)
			.Sum(s => s.TranAmt.GetValueOrDefault());

		internal bool RequiresINDocument(PXResultset<AMMTran> results) => results?.ToFirstTable()
			.Where(r => AMDocType.IsDocTypeMove(r.DocType) && r.Qty.GetValueOrDefault() != 0m && (r.LastOper.GetValueOrDefault() || r.IsScrap.GetValueOrDefault()))
			.Any() == true;

		#endregion

		protected override void RunAllDocGeneralChecks(AMBatch doc, PXResultset<AMMTran> results)
		{
			if (doc.DocType == AMDocType.WipAdjust)
			{
				if (doc.CreatedByScreenID != CloseOrderProcess.SCREENID)
				{
					var wipGraph = CreateInstance<WIPAdjustmentEntry>();
					foreach (AMMTran tran in TransByProdOrder(results))
					{
						RaiseProdOrdIDVerifying(wipGraph.transactions.Cache, tran);
					} 
				}
				return;
			}

			base.RunAllDocGeneralChecks(doc, results);
		}

		public sealed class ScrapLine
		{
			public AMBatch MoveDoc;
			public AMMTran MoveTransaction;
			public List<AMMTranSplit> MoveTransactionSplits;
			public MoveOperationQtyTotals MoveOperQtyTotals;
			public AMProdItem ProdItem;
			public InventoryItem InventoryItem;

			public ScrapLine(AMBatch doc, AMMTran tran, List<AMMTranSplit> tranSplits, MoveOperationQtyTotals moveOperQtyTotals, AMProdItem prodItem, InventoryItem inventoryItem)
			{
				MoveDoc = doc ?? throw new ArgumentNullException(nameof(doc));
				MoveTransaction = tran ?? throw new ArgumentNullException(nameof(tran));
				MoveTransactionSplits = tranSplits ?? new List<AMMTranSplit>();
				MoveOperQtyTotals = moveOperQtyTotals ?? throw new ArgumentNullException(nameof(moveOperQtyTotals));
				ProdItem = prodItem ?? throw new ArgumentNullException(nameof(prodItem));
				InventoryItem = inventoryItem ?? throw new ArgumentNullException(nameof(inventoryItem));
			}
		}
	}
}

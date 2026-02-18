using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.Common;
using PX.Objects.IN;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM
{
	public abstract class ECCBaseGraph<TGraph, TPrimary> : PXGraphExtension<TGraph>
		where TPrimary : class, IBqlTable, IECCItem, new()
		where TGraph : PXGraph, new()
	{
		[PXHidden]
        public PXSelect<INItemSite> ItemSiteRecord;

		public override void Initialize()
		{
			base.Initialize();

			Base.RowUpdated.AddHandler<TPrimary>(PrimaryRowUpdated);
			Base.RowSelected.AddHandler<TPrimary>(PrimaryRowSelected);
			Base.FieldVerifying.AddHandler(typeof(TPrimary), nameof(IECCItem.RevisionID), ECCRevisionIDFieldVerifying);
		}

		protected abstract string ECCRev { get; }

		public PXAction<TPrimary> BOMCompare;
        [PXUIField(DisplayName = "Compare BOM", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable bOMCompare(PXAdapter adapter)
        {
            var item = (TPrimary)Base.Caches<TPrimary>().Current;
            if (item != null)
            {
                var graph = PXGraph.CreateInstance<BOMCompareInq>();

				if(item is AMECRItem)
				{
					graph.Filter.Current.IDType1 = BOMCompareInq.IDTypes.ECR;
					graph.Filter.Current.ECRID1 = item.ID;
				}

				if(item is AMECOItem)
				{
					graph.Filter.Current.IDType1 = BOMCompareInq.IDTypes.ECO;
					graph.Filter.Current.ECOID1 = item.ID;
				}

				// required to set bomid also for the compare screen to function
				graph.Filter.Current.BOMID1 = item.ID;
                graph.Filter.Current.RevisionID1 = ECCRev;

                graph.Filter.Current.IDType2 = BOMCompareInq.IDTypes.BOM;
                graph.Filter.Current.BOMID2 = item.BOMID;
                graph.Filter.Current.RevisionID2 = item.BOMRevisionID;
                throw new PXRedirectRequiredException(graph, Messages.BOMCompare);
            }

            return adapter.Get();
        }

		protected virtual void PrimaryRowSelected(PXCache sender, PXRowSelectedEventArgs e)
        {
            var item = (TPrimary)e.Row;
            if (item == null)
            {
                return;
            }

			BOMCompare.SetEnabled(!sender.IsRowInserted(item));
        }

		protected virtual void ECCRevisionIDFieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
        {
            var row = (TPrimary)e.Row;
            if(row == null || e.NewValue == null)
            {
                return;
            }
            var bomItem = AMBomItem.PK.Find(Base, row.BOMID, (string)e.NewValue);
            if (bomItem != null)
            {
                e.Cancel = true;
                throw new PXSetPropertyException(Messages.GetLocal(Messages.BomRevisionExists), PXErrorLevel.Error, row.BOMID, e.NewValue);
            }
        }

		protected virtual void _(Events.FieldUpdated<AMBomMatl, AMBomMatl.materialType> e)
        {
            if (e.Row?.MaterialType == null)
            {
                return;
            }
            
            if (e.Row.MaterialType != AMMaterialType.Subcontract)
            {
                e.Cache.SetValueExt<AMBomMatl.subcontractSource>(e.Row, AMSubcontractSource.None);
                return;
            }

            e.Cache.SetValueExt<AMBomMatl.subcontractSource>(e.Row, AMSubcontractSource.Purchase);
        }

		protected virtual void AMBomMatl_SubcontractSource_FieldVerifying(PXCache cache, PXFieldVerifyingEventArgs e)
		{
			var bomMatl = (AMBomMatl)e.Row;
			var newContractSource = (int)e.NewValue;
			if (bomMatl?.MaterialType == null)
			{
				return;
			}

			if (bomMatl?.MaterialType != AMMaterialType.Subcontract && newContractSource != AMSubcontractSource.None)
			{
				e.NewValue = AMSubcontractSource.None;
				e.Cancel = true;
				return;
			}

			if (bomMatl?.MaterialType == AMMaterialType.Subcontract && newContractSource == AMSubcontractSource.None)
			{
				e.NewValue = bomMatl?.SubcontractSource;
				e.Cancel = true;
			}

			if (bomMatl?.MaterialType == AMMaterialType.Subcontract && newContractSource == AMSubcontractSource.PurchaseAndMove)
			{				
				foreach (AMBomMatl sibling in PXParentAttribute.SelectSiblings(cache, bomMatl, typeof(AMBomOper)))
				{
					if (sibling != null && sibling.MaterialType == AMMaterialType.Subcontract && sibling.SubcontractSource == AMSubcontractSource.PurchaseAndMove)
					{
						cache.RaiseExceptionHandling<AMBomMatl.subcontractSource>(e.Row, AMSubcontractSource.None,
							new PXSetPropertyException<AMBomMatl.subcontractSource>(Messages.OnePoNMoveLinePerOper));
						e.NewValue = AMSubcontractSource.None;
						e.Cancel = true;
						break;
					}
				}
			}
			var currentValue = (int)e.NewValue;
			if (bomMatl?.MaterialType == AMMaterialType.Subcontract && currentValue == AMSubcontractSource.None && bomMatl?.SubcontractSource != AMSubcontractSource.None)
			{
				e.NewValue = bomMatl?.SubcontractSource;
				e.Cancel = true;
			}
		}

		protected virtual void PrimaryRowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
        {
            var row = (TPrimary) e.Row;
            if (row?.BOMID == null || row.BOMRevisionID == null)
            {
                return;
            }

			var oldRow = (TPrimary) e.OldRow;
			if (row.BOMID == oldRow?.BOMID && row.BOMRevisionID == oldRow?.BOMRevisionID)
            {
                return;
            }

            CopyBomToECC(cache, row, AMBomItem.PK.Find(Base, row.BOMID, row.BOMRevisionID));
        }

		protected virtual void CopyBomToECC(PXCache cache, TPrimary item, AMBomItem sourceBOM)
        {
            if (sourceBOM?.BOMID == null || item == null)
            {
                return;
            }

            DeleteAllCurrentECCDetail(item);

			cache.SetValueExt(item, nameof(item.RevisionID), AutoNumberHelper.NextNumber(GetMaxRevForBOM(sourceBOM.BOMID)));
			cache.SetValueExt(item, nameof(item.InventoryID), sourceBOM.InventoryID);
            if (sourceBOM.SubItemID != null)
            {
				cache.SetValueExt(item, nameof(item.SubItemID), sourceBOM.SubItemID);
            }
			cache.SetValueExt(item, nameof(item.SiteID), sourceBOM.SiteID);
			cache.SetValueExt(item, nameof(item.Descr), sourceBOM.Descr);
			cache.SetValueExt(item, nameof(item.BOMID), sourceBOM.BOMID);
			cache.SetValueExt(item, nameof(item.BOMRevisionID), sourceBOM.RevisionID);

            PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomItem>(), sourceBOM, cache, item);

            CopyBomOper(sourceBOM, item.ID, ECCRev, true);
            CopyBomMatl(sourceBOM, item.ID, ECCRev, true, item.SiteID);
            CopyBomStep(sourceBOM, item.ID, ECCRev, true);
            CopyBomRef(sourceBOM, item.ID, ECCRev);
            CopyBomTool(sourceBOM, item.ID, ECCRev, true);
            CopyBomOvhd(sourceBOM, item.ID, ECCRev, true);
            CopyBomAttributes(sourceBOM, item.ID, ECCRev);
        }

		protected virtual void DeleteAllCurrentECCDetail(TPrimary item)
        {
            foreach (AMBomAttribute bomAttribute in PXSelect<AMBomAttribute,
                Where<AMBomAttribute.bOMID, Equal<Required<AMBomAttribute.bOMID>>,
                    And<AMBomAttribute.revisionID, Equal<Required<AMBomAttribute.revisionID>>>>
            >.Select(Base, item.ID, ECCRev))
            {
                Base.Caches<AMBomAttribute>().Delete(bomAttribute);
            }

            foreach (AMBomOper bomOper in PXSelect<AMBomOper,
                Where<AMBomOper.bOMID, Equal<Required<AMBomOper.bOMID>>,
                    And<AMBomOper.revisionID, Equal<Required<AMBomOper.revisionID>>>>
            >.Select(Base, item.ID, ECCRev))
            {
                Base.Caches<AMBomOper>().Delete(bomOper);
            }
        }

		protected virtual void CopyBomOper(AMBomItem sourceBOM, string newBOMID, string newRevisionID, bool copyNotes)
		{
			CopyBomOper(sourceBOM?.BOMID, sourceBOM?.RevisionID, newBOMID, newRevisionID, copyNotes, true);
		}

		public virtual void CopyBomOper(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool copyNotes, bool initRowStatus)
		{
			using (new DisableFormulaCalculationScope(Base.Caches<AMBomOper>(), typeof(AMBomOper.queueTime), typeof(AMBomOper.finishTime), typeof(AMBomOper.moveTime)))
			using (new DisableSelectorValidationScope(Base.Caches<AMBomOper>()))
			using (new DisableSelectorValidationScope(Base.Caches<AMBomOperCury>()))
			{
				var fromRows = PXSelect<AMBomOper,
				Where<AMBomOper.bOMID, Equal<Required<AMBomOper.bOMID>>,
					And<AMBomOper.revisionID, Equal<Required<AMBomOper.revisionID>>>>
					>.Select(Base, srcBOMID, srcRevisionID);

				foreach (AMBomOper fromRow in fromRows)
				{
					var toRow = PXCache<AMBomOper>.CreateCopy(fromRow);
					toRow.BOMID = newBOMID;
					toRow.RevisionID = newRevisionID;
					toRow.NoteID = null;
					toRow = Base.Caches<AMBomOper>().Insert(toRow);
					if (initRowStatus)
					{
						toRow.RowStatus = AMRowStatus.Unchanged;
						toRow = Base.Caches<AMBomOper>().Update(toRow);
					}

					if (copyNotes)
					{
						PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomOper>(), fromRow, Base.Caches<AMBomOper>(), toRow);
						Base.Caches<AMBomOper>().Update(toRow);
					}

					foreach (PXResult<AMBomOperCury> fromCury in SelectFrom<AMBomOperCury>
						.Where<AMBomOperCury.bOMID.IsEqual<@AMP.AsUnicodeString>
						.And<AMBomOperCury.revisionID.IsEqual<@AMP.AsUnicodeString>>
						.And<AMBomOperCury.operationID.IsEqual<@P.AsInt>>>
						.View.Select(Base, fromRow.BOMID, fromRow.RevisionID, fromRow.OperationID))
					{
						var toCury = PXCache<AMBomOperCury>.CreateCopy(fromCury);
						toCury.BOMID = newBOMID;
						toCury.RevisionID = newRevisionID;
						if (Base.Caches<AMBomOperCury>().GetStatus(toCury) == PXEntryStatus.Inserted)
						{
							Base.Caches<AMBomOperCury>().Update(toCury);
							continue;
						}
						Base.Caches<AMBomOperCury>().Insert(toCury);
					}
				}
			}
        }

		protected virtual void CopyBomMatl(AMBomItem sourceBOM, string newBOMID, string newRevisionID, bool copyNotes, int? defaultSiteID)
		{
			CopyBomMatl(sourceBOM?.BOMID, sourceBOM?.RevisionID, newBOMID, newRevisionID, copyNotes, defaultSiteID, true);
		}

		public virtual void CopyBomMatl(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool copyNotes, int? defaultSiteID, bool initRowStatus)
        {
			using (new DisableSelectorValidationScope(Base.Caches<AMBomMatl>()))
			using (new DisableSelectorValidationScope(Base.Caches<AMBomMatlCury>()))
			{
				foreach (PXResult<AMBomMatl, InventoryItem, INItemSite> result in PXSelectJoin<
					AMBomMatl,
					InnerJoin<InventoryItem,
						On<AMBomMatl.inventoryID, Equal<InventoryItem.inventoryID>>,
					LeftJoin<INItemSite,
						On<AMBomMatl.inventoryID, Equal<INItemSite.inventoryID>,
						And<Required<INItemSite.siteID>, Equal<INItemSite.siteID>>>>>,
					Where<AMBomMatl.bOMID, Equal<Required<AMBomMatl.bOMID>>,
						And<AMBomMatl.revisionID, Equal<Required<AMBomMatl.revisionID>>,
						And<Where<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.inactive>,
							And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.markedForDeletion>>>>>>,
					OrderBy<
						Asc<AMBomMatl.sortOrder,
						Asc<AMBomMatl.lineID>>>
					>
					.Select(Base, defaultSiteID, srcBOMID, srcRevisionID))
				{
					var fromRow = (AMBomMatl)result;
					var inventoryItem = (InventoryItem)result;

					if (fromRow == null || inventoryItem == null ||
						fromRow.ExpDate.GetValueOrDefault(Common.Dates.BeginOfTimeDate) != Common.Dates.BeginOfTimeDate
						&& fromRow.ExpDate.GetValueOrDefault() < Base.Accessinfo.BusinessDate.GetValueOrDefault())
					{
						//no point in copying expired material
						continue;
					}

					var toRow = PXCache<AMBomMatl>.CreateCopy(fromRow);
					toRow.BOMID = newBOMID;
					toRow.RevisionID = newRevisionID;
					toRow.NoteID = null;

					if (toRow.CompBOMID != null && !IsValidBom(toRow.CompBOMID, toRow.CompBOMRevisionID))
					{
						toRow.CompBOMID = null;
						toRow.CompBOMRevisionID = null;
					}

					try
					{
						toRow = Base.Caches<AMBomMatl>().Insert(toRow);
						if (initRowStatus)
						{
							toRow.RowStatus = AMRowStatus.Unchanged;
						}

						if (copyNotes)
						{
							PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomMatl>(), fromRow, Base.Caches<AMBomMatl>(), toRow);
						}

						if (initRowStatus || copyNotes)
						{
							toRow = Base.Caches<AMBomMatl>().Update(toRow);
						}

						// The result uses the bom siteid, so if material has a site id we still want to call DefaultItemSite
						var materialItemSite = (INItemSite)result;
						if (toRow.SiteID != null || materialItemSite?.SiteID == null)
						{
							DefaultItemSite(toRow.InventoryID, toRow.SiteID ?? defaultSiteID);
						}

						foreach (PXResult<AMBomMatlCury> fromCury in SelectFrom<AMBomMatlCury>
							.Where<AMBomMatlCury.bOMID.IsEqual<@AMP.AsUnicodeString>
							.And<AMBomMatlCury.revisionID.IsEqual<@AMP.AsUnicodeString>>
							.And<AMBomMatlCury.operationID.IsEqual<@P.AsInt>>
							.And<AMBomMatlCury.lineID.IsEqual<@P.AsInt>>>
							.View.Select(Base, fromRow.BOMID, fromRow.RevisionID, fromRow.OperationID, fromRow.LineID))
						{
							var toCury = PXCache<AMBomMatlCury>.CreateCopy(fromCury);
							toCury.BOMID = newBOMID;
							toCury.RevisionID = newRevisionID;
							if (Base.Caches<AMBomMatlCury>().GetStatus(toCury) == PXEntryStatus.Inserted)
							{
								Base.Caches<AMBomMatlCury>().Update(toCury);
								continue;
							}
							Base.Caches<AMBomMatlCury>().Insert(toCury);
						}
					}
					catch (Exception exception)
					{
						PXTrace.WriteError(
								Messages.GetLocal(Messages.UnableToCopyMaterialFromToBomID),
								inventoryItem?.InventoryCD.TrimIfNotNullEmpty(),
								fromRow?.BOMID,
								fromRow?.RevisionID,
								toRow?.BOMID,
								toRow?.RevisionID,
								exception.Message);
						throw;
					}
				} 
			}
        }

        protected virtual void CopyBomStep(AMBomItem sourceBOM, string newBOMID, string newRevisionID, bool copyNotes)
		{
			CopyBomStep(sourceBOM.BOMID, sourceBOM.RevisionID, newBOMID, newRevisionID, copyNotes, true);
		}

		public virtual void CopyBomStep(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool copyNotes, bool initRowStatus)
        {
            var fromRows = PXSelect<AMBomStep,
                Where<AMBomStep.bOMID, Equal<Required<AMBomStep.bOMID>>,
                    And<AMBomStep.revisionID, Equal<Required<AMBomStep.revisionID>>
                    >>>.Select(Base, srcBOMID, srcRevisionID);

            foreach (AMBomStep fromRow in fromRows)
            {
                var toRow = PXCache<AMBomStep>.CreateCopy(fromRow);
                toRow.BOMID = newBOMID;
                toRow.RevisionID = newRevisionID;
                toRow.NoteID = null;
                toRow = Base.Caches<AMBomStep>().Insert(toRow);
				if (initRowStatus)
				{
					toRow.RowStatus = AMRowStatus.Unchanged;
				}

                if (copyNotes)
                {
                    PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomStep>(), fromRow, Base.Caches<AMBomStep>(), toRow);
                }

				if (initRowStatus || copyNotes)
				{
					Base.Caches<AMBomStep>().Update(toRow);
				}
            }
        }

        protected virtual void CopyBomRef(AMBomItem sourceBOM, string newBOMID, string newRevisionID)
		{
			CopyBomRef(sourceBOM.BOMID, sourceBOM.RevisionID, newBOMID, newRevisionID, true);
		}

		public virtual void CopyBomRef(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool initRowStatus)
        {
            var fromRows = PXSelect<AMBomRef,
                Where<AMBomRef.bOMID, Equal<Required<AMBomRef.bOMID>>,
                    And<AMBomRef.revisionID, Equal<Required<AMBomRef.revisionID>>
                    >>>.Select(Base, srcBOMID, srcRevisionID);

            foreach (AMBomRef fromRow in fromRows)
            {
                var toRow = PXCache<AMBomRef>.CreateCopy(fromRow);
                toRow.BOMID = newBOMID;
                toRow.RevisionID = newRevisionID;
                toRow.NoteID = null;
                toRow = Base.Caches<AMBomRef>().Insert(toRow);
				if (initRowStatus)
				{
					toRow.RowStatus = AMRowStatus.Unchanged;
					Base.Caches<AMBomRef>().Update(toRow); 
				}
            }
        }

        protected virtual void CopyBomTool(AMBomItem sourceBOM, string newBOMID, string newRevisionID, bool copyNotes)
		{
			CopyBomTool(sourceBOM.BOMID, sourceBOM.RevisionID, newBOMID, newRevisionID, copyNotes, true);
		}

		public virtual void CopyBomTool(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool copyNotes, bool initRowStatus)
        {
			using (new DisableSelectorValidationScope(Base.Caches<AMBomTool>()))
			using (new DisableSelectorValidationScope(Base.Caches<AMBomToolCury>()))
			{
				var fromRows = PXSelectJoin<AMBomTool,
						InnerJoin<AMToolMst, On<AMBomTool.toolID, Equal<AMToolMst.toolID>>>,
						Where<AMBomTool.bOMID, Equal<Required<AMBomTool.bOMID>>,
							And<AMBomTool.revisionID, Equal<Required<AMBomTool.revisionID>>
							>>>.Select(Base, srcBOMID, srcRevisionID);

				foreach (AMBomTool fromRow in fromRows)
				{
					var toRow = PXCache<AMBomTool>.CreateCopy(fromRow);
					toRow.BOMID = newBOMID;
					toRow.RevisionID = newRevisionID;
					toRow.NoteID = null;
					toRow = Base.Caches<AMBomTool>().Insert(toRow);
					if (initRowStatus)
					{
						toRow.RowStatus = AMRowStatus.Unchanged;
					}
					if (copyNotes)
					{
						PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomTool>(), fromRow, Base.Caches<AMBomTool>(), toRow);
					}
					if (initRowStatus || copyNotes)
					{
						toRow = Base.Caches<AMBomTool>().Update(toRow);
					}

					foreach (PXResult<AMBomToolCury> fromCury in SelectFrom<AMBomToolCury>
						.Where<AMBomToolCury.bOMID.IsEqual<@AMP.AsUnicodeString>
						.And<AMBomToolCury.revisionID.IsEqual<@AMP.AsUnicodeString>>
						.And<AMBomToolCury.operationID.IsEqual<@P.AsInt>>
						.And<AMBomToolCury.lineID.IsEqual<@P.AsInt>>>
						.View.Select(Base, fromRow.BOMID, fromRow.RevisionID, fromRow.OperationID, fromRow.LineID))
					{
						var toCury = PXCache<AMBomToolCury>.CreateCopy(fromCury);
						toCury.BOMID = newBOMID;
						toCury.RevisionID = newRevisionID;
						if (Base.Caches<AMBomToolCury>().GetStatus(toCury) == PXEntryStatus.Inserted)
						{
							Base.Caches<AMBomToolCury>().Update(toCury);
							continue;
						}
						Base.Caches<AMBomToolCury>().Insert(toCury);
					}
				} 
			}
        }

        protected virtual void CopyBomOvhd(AMBomItem sourceBOM, string newBOMID, string newRevisionID, bool copyNotes)
		{
			CopyBomOvhd(sourceBOM.BOMID, sourceBOM.RevisionID, newBOMID, newRevisionID, copyNotes, true);
		}

		public virtual void CopyBomOvhd(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool copyNotes, bool initRowStatus)
        {
			using (new DisableSelectorValidationScope(Base.Caches<AMBomOvhd>()))
			{
				var fromRows = PXSelectJoin<AMBomOvhd,
					InnerJoin<AMOverhead, On<AMBomOvhd.ovhdID, Equal<AMOverhead.ovhdID>>>,
					Where<AMBomOvhd.bOMID, Equal<Required<AMBomOvhd.bOMID>>,
						And<AMBomOvhd.revisionID, Equal<Required<AMBomOvhd.revisionID>>
						>>>.Select(Base, srcBOMID, srcRevisionID);

				foreach (AMBomOvhd fromRow in fromRows)
				{
					var toRow = PXCache<AMBomOvhd>.CreateCopy(fromRow);
					toRow.BOMID = newBOMID;
					toRow.RevisionID = newRevisionID;
					toRow.NoteID = null;
					toRow = Base.Caches<AMBomOvhd>().Insert(toRow);
					if (initRowStatus)
					{
						toRow.RowStatus = AMRowStatus.Unchanged;
					}
					if (copyNotes)
					{
						PXNoteAttribute.CopyNoteAndFiles(Base.Caches<AMBomOvhd>(), fromRow, Base.Caches<AMBomOvhd>(), toRow);
					}
					if (initRowStatus || copyNotes)
					{
						Base.Caches<AMBomOvhd>().Update(toRow);
					}
				} 
			}
        }

        protected virtual void CopyBomAttributes(AMBomItem sourceBOM, string newBOMID, string newRevisionID)
		{
			CopyBomAttributes(sourceBOM.BOMID, sourceBOM.RevisionID, newBOMID, newRevisionID, true);
		}

		public virtual void CopyBomAttributes(string srcBOMID, string srcRevisionID, string newBOMID, string newRevisionID, bool initRowStatus)
        {
			using (new DisableSelectorValidationScope(Base.Caches<AMBomAttribute>()))
			{
				foreach (PXResult<AMBomAttribute, AMBomOper> result in PXSelectJoin<AMBomAttribute,
					LeftJoin<AMBomOper, On<AMBomAttribute.bOMID, Equal<AMBomOper.bOMID>,
							And<AMBomAttribute.revisionID, Equal<AMBomOper.revisionID>,
						And<AMBomAttribute.operationID, Equal<AMBomOper.operationID>>>>>,
					Where<AMBomAttribute.bOMID, Equal<Required<AMBomAttribute.bOMID>>,
						And<AMBomAttribute.revisionID, Equal<Required<AMBomAttribute.revisionID>>>>>
					.Select(Base, srcBOMID, srcRevisionID))
				{
					var fromBomAttribute = (AMBomAttribute)result;
					var fromBomAttOper = (AMBomOper)result;

					int? newOperationId = null;
					if (fromBomAttOper?.OperationCD != null)
					{
						var newOperation = FindInsertedBomOperByCd(fromBomAttOper.OperationCD);
						if (newOperation?.OperationID == null)
						{
							continue;
						}

						newOperationId = newOperation.OperationID;
					}

					var newBomAtt = PXCache<AMBomAttribute>.CreateCopy(fromBomAttribute);
					newBomAtt.BOMID = newBOMID;
					newBomAtt.RevisionID = newRevisionID;
					newBomAtt.OperationID = newOperationId;

					var insertedAttribute = Base.Caches<AMBomAttribute>().Insert(newBomAtt);
					if (insertedAttribute != null && initRowStatus)
					{
						insertedAttribute.RowStatus = AMRowStatus.Unchanged;
						Base.Caches<AMBomAttribute>().Update(insertedAttribute);
						continue;
					}
				} 
			}
        }

        private AMBomOper FindInsertedBomOperByCd(string operationCd)
        {
			return Base.Caches<AMBomOper>()?.Inserted.RowCast<AMBomOper>()
                ?.Where(r => r.OperationCD == operationCd)
                ?.First();
        }

		public virtual string GetMaxRevForBOM(string bomid)
        {
            List<string> list = new List<string>();

            AMBomItem item = PXSelectGroupBy<AMBomItem, Where<AMBomItem.bOMID, Equal<Required<AMBomItem.bOMID>>>,
                Aggregate<Max<AMBomItem.revisionID>>>.Select(Base, bomid);
            list.Add(item != null ? item.RevisionID : "");

            AMECRItem ecr = PXSelectGroupBy<AMECRItem, Where<AMECRItem.bOMID, Equal<Required<AMECRItem.bOMID>>>,
                Aggregate<Max<AMECRItem.revisionID>>>.Select(Base, bomid);
            list.Add(ecr != null ? ecr.RevisionID : "");

            AMECOItem eco = PXSelectGroupBy<AMECOItem, Where<AMECOItem.bOMID, Equal<Required<AMECOItem.bOMID>>>,
            Aggregate<Max<AMECOItem.revisionID>>>.Select(Base, bomid);
            list.Add(eco != null ? eco.RevisionID : "");

            return list.Max();
        }

		protected bool IsValidBom(string bomId, string revisionId)
        {
            if (string.IsNullOrWhiteSpace(bomId))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(revisionId))
            {
                return (AMBomItem)PXSelect<
                    AMBomItem,
                    Where<AMBomItem.bOMID, Equal<Required<AMBomItem.bOMID>>,
                        And<AMBomItem.status, NotEqual<AMBomStatus.archived>>>>
                    .SelectWindowed(Base, 0, 1, bomId) != null;
            }

            return (AMBomItem)PXSelect<AMBomItem,
                    Where<AMBomItem.bOMID, Equal<Required<AMBomItem.bOMID>>,
                        And<AMBomItem.revisionID, Equal<Required<AMBomItem.revisionID>>,
                        And<AMBomItem.status, NotEqual<AMBomStatus.archived>>>>>
                .SelectWindowed(Base, 0, 1, bomId, revisionId) != null;
        }

        /// <summary>
        /// Create an INItemSite record if one doesn't exist for the bom item/site
        /// </summary>
        protected virtual void DefaultItemSite(int? inventoryID, int? siteID)
        {
            if (inventoryID == null || siteID == null || !InventoryHelper.MultiWarehousesFeatureEnabled)
            {
                return;
            }

            if (InventoryHelper.MakeItemSiteByItem(Base, inventoryID, siteID, out var inItemSite))
            {
                INItemSite itemSite = ItemSiteRecord.Locate(inItemSite);
                if (itemSite == null)
                {
                    ItemSiteRecord.Insert(inItemSite);
                }
            }
        }
	}
}

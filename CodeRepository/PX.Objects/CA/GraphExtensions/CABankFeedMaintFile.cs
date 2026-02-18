using PX.Api;
using PX.Api.Models;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA.BankFeed;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Web.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CA.GraphExtensions
{
	public class CABankFeedMaintFile : PXGraphExtension<CABankFeedMaint>
	{
		public PXSelect<CABankFeedFieldMapping, Where<CABankFeedFieldMapping.bankFeedID, Equal<Current<CABankFeed.bankFeedID>>>> BankFeedFileFieldMapping;

		[PXVirtualDAC]
		public PXSelectOrderBy<BankFeedTransaction, OrderBy<Desc<BankFeedTransaction.date>>> BankFeedFileTransactions;
		public IEnumerable bankFeedFileTransactions()
		{
			foreach (var item in BankFeedFileTransactions.Cache.Cached)
			{
				yield return item;
			}
		}
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();

		/// <summary>
		/// Defines the filter that contains a list of files from the shared folder.
		/// </summary>
		[PXCacheName("ShowFileTransactionsFilter")]
		public class ShowFileTransactionsFilter : PXBqlTable, IBqlTable
		{
			public abstract class fileName : PX.Data.BQL.BqlGuid.Field<fileName> { }

			/// <summary>
			/// The file name from the shared folder.
			/// </summary>
			[PXString]
			[CABankFeedFile]
			[PXUIField(DisplayName = "File with Transactions")]
			public virtual string FileName { get; set; }
		}

		/// <summary>
		/// Defines the filter that contains a list of files from the shared folder.
		/// </summary>
		[PXCacheName("LoadFileManuallyFilter")]
		public class LoadFileTransactionsFilter : PXBqlTable, IBqlTable
		{
			public abstract class fileName : PX.Data.BQL.BqlGuid.Field<fileName> { }

			/// <summary>
			/// The file name from the shared folder.
			/// </summary>
			[PXString]
			[CABankFeedFile]
			[PXUIField(DisplayName = "File with Transactions")]
			public virtual string FileName { get; set; }

			public abstract class ignoreDates : PX.Data.BQL.BqlBool.Field<ignoreDates> { }

			/// <summary>
			/// Specifies that the import of transactions ignores the dates of the latest transactions in bank statements.
			/// </summary>
			[PXBool]
			[PXDefault(false)]
			[PXUIField(DisplayName = "Create Transactions Before Import Transactions From Date")]
			public virtual bool? IgnoreDates { get; set; }
		}

		public PXFilter<ShowFileTransactionsFilter> ShowFileTransactions;

		public PXFilter<LoadFileTransactionsFilter> LoadFileTransactions;

		[InjectDependency]
		internal Func<string, FileBankFeedManager> FileBankFeedManagerProvider
		{
			get;
			set;
		}

		private FileBankFeedManager _fileBankFeedManager;

		/// Overrides <seealso cref="CABankFeedMaint.ActivateFeed(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ActivateFeed(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ActivateFeed)
		{
			CABankFeed bankfeed = Base.BankFeed.Current;
			if (bankfeed == null) return base_ActivateFeed(adapter);

			if (bankfeed.Type == CABankFeedType.File)
			{
				CheckFileSettings(bankfeed);
				CheckDataProvider(bankfeed);
				CheckMapping(bankfeed);
			}

			return base_ActivateFeed(adapter);
		}

		/// Overrides <seealso cref="CABankFeedMaint.CheckConnection(PXAdapter)"/>
		[PXOverride]
		public IEnumerable CheckConnection(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_CheckConnection)
		{
			var bankFeed = Base.BankFeed.Current;
			if (bankFeed != null && bankFeed.Type == CABankFeedType.File)
			{
				CheckFileSettings(bankFeed);
				CheckDataProvider(bankFeed);
				CheckMapping(bankFeed);

				var manager = GetFileSpecificManager(bankFeed);
				var copy = CopyBankFeedRecord(bankFeed);
				Base.Caches[typeof(BankFeedFile)].Clear();

				PXLongOperation.StartOperation(this, () =>
				{
					var files = manager.GetSharedFolderFiles(copy);
					PXLongOperation.SetCustomInfo(new BankFeedShowPopupWithFilesCustomInfo(files,
						BankFeedShowPopupWithFilesCustomInfo.PopupType.ShowTransactions));
				});
			}
			else
			{
				return base_CheckConnection(adapter);
			}
			return Enumerable.Empty<CABankFeed>();
		}

		/// Overrides <seealso cref="CABankFeedMaint.LoadTransactions(PXAdapter)"/>
		[PXOverride]
		public IEnumerable LoadTransactions(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_LoadTransactions)
		{
			var bankFeed = Base.BankFeed.Current;
			if (bankFeed == null) return base_LoadTransactions(adapter);

			if (bankFeed.Type == CABankFeedType.File)
			{
				ShowTransactionsFromFile(bankFeed);
				return adapter.Get();
			}
			else
			{
				return base_LoadTransactions(adapter);
			}
		}

		public PXAction<CABankFeed> checkFileFolder;
		[PXUIField(DisplayName = "Test Connection")]
		[PXButton]
		public virtual IEnumerable CheckFileFolder(PXAdapter adapter)
		{
			var bankFeed = Base.BankFeed.Current;
			if (bankFeed == null) return adapter.Get();

			Base.Save.Press();

			CheckFileSettings(bankFeed);

			var manager = GetFileSpecificManager(bankFeed);
			var copy = CopyBankFeedRecord(bankFeed);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.CheckConnection(bankFeed);
			});
			return adapter.Get();
		}

		public PXAction<CABankFeed> setUpDataProvider;
		[PXUIField(DisplayName = "Set Up Data Provider")]
		[PXButton]
		public virtual IEnumerable SetUpDataProvider(PXAdapter adapter)
		{
			var bankFeed = Base.BankFeed.Current;
			if (bankFeed == null) return adapter.Get();

			Base.Save.Press();

			CheckFileSettings(bankFeed);

			var copy = CopyBankFeedRecord(bankFeed);
			var manager = GetFileSpecificManager(bankFeed);

			PXLongOperation.StartOperation(this, () =>
			{
				manager.SetUpDataProvider(bankFeed);
			});

			return adapter.Get();
		}

		public PXAction<CABankFeed> loadTransactionsFromFile;
		[PXUIField(DisplayName = "Load File Manually")]
		[PXButton(Category = CS.ActionCategories.Processing)]
		public virtual IEnumerable LoadTransactionsFromFile(PXAdapter adapter)
		{
			var bankFeed = Base.BankFeed.Current;
			var loadFilter = LoadFileTransactions.Current;
			if (loadFilter != null && bankFeed != null && bankFeed.Type == CABankFeedType.File)
			{
				if (LoadFileTransactions.View.Answer == WebDialogResult.OK)
				{
					ImportTransactionsFromSpecificFile(loadFilter, bankFeed);
				}
				else
				{
					OpenLoadTransactionsFromFileDialog(bankFeed);
				}
			}
			return adapter.Get();
		}

		/// Overrides <seealso cref="CABankFeedMaint.GetCorpCardFilters(CABankFeed)"/>
		[PXOverride]
		public (string, string)[] GetCorpCardFilters(CABankFeed bankFeed,
			Func<CABankFeed, (string, string)[]> base_GetCorpCardFilters)
		{
			if (bankFeed != null && bankFeed.Type == CABankFeedType.File)
			{
				var manager = GetFileSpecificManager(bankFeed);
				return manager.AvailableCorpCardFilters;
			}
			else
			{
				return base_GetCorpCardFilters(bankFeed);
			}
		}

		/// Overrides <seealso cref="CABankFeedMaint.HandleCopyPaste(bool, List{Command}, List{Container})"/>
		[PXOverride]
		public void HandleCopyPaste(bool isImportSimple, List<Command> script, List<Container> containers,
			Action<bool, List<Command>, List<Container>> base_HandleCopyPaste)
		{
			// Don't copy any field mapping for a bankFeed.type = file, don't copy file field mapping for other bankFeed types
			var indexes = (Base.BankFeed?.Current?.Type == CABankFeedType.File)
				? script
					.SelectIndexesWhere(_ => _.ObjectName == nameof(BankFeedFileFieldMapping) || _.ObjectName == nameof(Base.BankFeedFieldMapping))
					.Reverse()
				: script
					.SelectIndexesWhere(_ => _.ObjectName == nameof(BankFeedFileFieldMapping))
					.Reverse();
			foreach (var index in indexes)
			{
				script.RemoveAt(index);
				containers.RemoveAt(index);
			}
		}

		internal void AddFileFieldsMapping(CABankFeed bankFeed)
		{
			var manager = GetFileSpecificManager(bankFeed);
			var mappingFields = manager.AvailableFieldsForMapping(Base.BankFeed.Current);
			var reqMappingFields = manager.ReqiredFieldsForMapping;
			var defaultMapping = manager.DefaultFieldMapping;
			foreach (var row in mappingFields)
			{
				var field = row.Item1;
				var bankFeedMapping = new CABankFeedFieldMapping();
				bankFeedMapping.TargetField = field;
				bankFeedMapping.Active = reqMappingFields.Contains(field) ? true : false;
				bankFeedMapping.SourceFieldOrValue = defaultMapping.ContainsKey(field) ? defaultMapping[field] : "";
				BankFeedFileFieldMapping.Insert(bankFeedMapping);
			}
		}

		internal void ClearFileFieldsMapping()
		{
			foreach (var item in Base.BankFeedFieldMapping.Select())
			{
				Base.BankFeedFieldMapping.Delete(item);
			}
		}

		internal void ClearCurrentFileId()
		{
			foreach (CABankFeedDetail detail in Base.BankFeedDetail.Select())
			{
				ClearCurrentFileId(detail);
				Base.BankFeedDetail.Update(detail);
			}
		}

		internal void ClearCurrentFileId(CABankFeedDetail detail)
		{
			detail.FileID = null;
			detail.FileDateTime = null;
			detail.FileRevisionID = null;
		}

		protected virtual void _(Events.RowSelected<CABankFeed> e)
		{
			CABankFeed bankFeed = e.Row;
			PXCache cache = e.Cache;
			if (bankFeed == null) return;

			bool isFileIntegration = bankFeed.Type == CABankFeedType.File;
			bool isSetupReq = bankFeed.Status == CABankFeedStatus.SetupRequired;
			BankFeedFileFieldMapping.AllowSelect = isFileIntegration;
			checkFileFolder.SetVisible(isFileIntegration);
			setUpDataProvider.SetVisible(isFileIntegration);
			loadTransactionsFromFile.SetVisible(isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.folderPath>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.fileFormat>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.folderLogin>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.folderPassword>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.sshCertificateName>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.fileAmountFormat>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.debitLabel>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.creditLabel>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetVisible<CABankFeed.providerID>(cache, bankFeed, isFileIntegration);
			PXUIFieldAttribute.SetEnabled<CABankFeed.institution>(cache, bankFeed, isFileIntegration);

			if (isFileIntegration)
			{
				var mappingCache = BankFeedFileFieldMapping.Cache;
				var manager = GetFileSpecificManager(bankFeed);
				var targetFields = manager.AvailableFieldsForMapping(bankFeed);

				var providerDefined = bankFeed.ProviderID != null;
				var needToSetAmountFormat = manager.PredefinedAmountFormat == null;
				var amtFormatDependsOnValue = bankFeed.FileAmountFormat == CABankFeedFileAmountFormat.DependsOnParameter;
				
				PXStringListAttribute.SetList<CABankFeedFieldMapping.targetField>(mappingCache, null, targetFields);
				BankFeedFileFieldMapping.AllowDelete = false;
				BankFeedFileFieldMapping.AllowInsert = false;

				PXUIFieldAttribute.SetVisible<CABankFeed.fileAmountFormat>(cache, bankFeed, needToSetAmountFormat && providerDefined);
				PXUIFieldAttribute.SetVisible<CABankFeed.debitLabel>(cache, bankFeed, amtFormatDependsOnValue && providerDefined);
				PXUIFieldAttribute.SetVisible<CABankFeed.creditLabel>(cache, bankFeed, amtFormatDependsOnValue && providerDefined);
				PXUIFieldAttribute.SetEnabled<CABankFeed.institution>(cache, bankFeed, isSetupReq);
				PXUIFieldAttribute.SetRequired<CABankFeed.institution>(cache, true);
				PXUIFieldAttribute.SetEnabled<CABankFeedFieldMapping.targetField>(mappingCache, null, false);

				var fileManager = GetFileSpecificManager(bankFeed);
				PXStringListAttribute.SetList<CABankFeedExpense.matchField>(Base.BankFeedExpense.Cache, null, fileManager.AvailableExpenseReceiptFilters);

				ShowProviderWarnIfNeeded(cache, bankFeed);
			}
		}

		protected virtual void _(Events.RowSelected<CABankFeedCorpCard> e)
		{
			var corpCard = e.Row;
			var cache = e.Cache;
			if (corpCard == null) return;
			SetMatchFieldWarningIfNeeded(corpCard, cache);

		}

		protected virtual void _(Events.RowSelected<ShowFileTransactionsFilter> e)
		{
			PXCache transCache = BankFeedFileTransactions.Cache;
			ShowFileTransactionsFilter filter = e.Row;
			CABankFeed bankFeed = Base.BankFeed.Current;
			if (filter == null || bankFeed?.BankFeedID == null) return;

			var fields = GetAvailableFileTransactionFields(bankFeed);
			if (fields != null)
			{
				foreach (var field in fields)
				{
					PXUIFieldAttribute.SetVisible(transCache, null, field, true);
				}
			}
		}

		protected virtual void _(Events.RowSelected<CABankFeedFieldMapping> e)
		{
			var row = e.Row;
			var cache = e.Cache;
			var bankFeed = Base.BankFeed.Current;
			if (row == null || bankFeed == null) return;


			if (bankFeed.Type == CABankFeedType.File)
			{
				var fileManager = GetFileSpecificManager(bankFeed);
				var reqFields = fileManager.ReqiredFieldsForMapping;
				var canChangeReqFieldsMapping = fileManager.CanChangeRequiredFieldsMapping;
				var isOptField = !reqFields.Contains(row.TargetField);
				var providerDefined = bankFeed.ProviderID != null;

				PXUIFieldAttribute.SetEnabled<CABankFeedFieldMapping.active>(cache, row, isOptField);
				PXUIFieldAttribute.SetEnabled<CABankFeedFieldMapping.sourceFieldOrValue>(cache, row, providerDefined && (canChangeReqFieldsMapping || isOptField));
			}
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.fileAmountFormat> e)
		{
			var bankFeed = e.Row as CABankFeed;
			if (bankFeed == null) return;

			ClearFileFieldsMapping();
			if (bankFeed.ProviderID != null)
				AddFileFieldsMapping(bankFeed);
			bankFeed.Status = CABankFeedStatus.SetupRequired;
		}

		protected virtual void _(Events.FieldUpdated<CABankFeedFieldMapping.sourceFieldOrValue> e)
		{
			var row = e.Row as CABankFeedFieldMapping;
			var bankFeed = Base.BankFeed.Current;
			if (row == null || bankFeed == null) return;

			var newVal = e.NewValue as string;

			var fileManager = GetFileSpecificManager(bankFeed);
			var reqFields = fileManager.ReqiredFieldsForMapping;
			if (reqFields.Contains(row.TargetField))
			{
				SetSetupRequiredStatusIfNeeded(bankFeed, newVal);
			}
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.fileFormat> e)
		{
			var bankFeed = e.Row as CABankFeed;
			if (bankFeed == null) return;

			var fileManager = GetFileSpecificManager(bankFeed);
			var amountFormat = fileManager.PredefinedAmountFormat;

			if (amountFormat != null)
			{
				Base.BankFeed.Cache.SetValueExt<CABankFeed.fileAmountFormat>(bankFeed, amountFormat);
			}
			else
			{
				Base.BankFeed.Cache.SetDefaultExt<CABankFeed.fileAmountFormat>(bankFeed);
			}
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.type> e)
		{
			CABankFeed bankFeed = e.Row as CABankFeed;
			if (bankFeed == null) return;

			var newVal = e.NewValue as string;
			var oldVal = e.OldValue as string;
			var status = CABankFeedStatus.Disconnected;
			if (newVal == CABankFeedType.File)
			{
				status = CABankFeedStatus.SetupRequired;
				DeleteMapping();
				DeleteExpenseReceiptsMapping();
				if (bankFeed.ProviderID != null)
				{
					AddFileFieldsMapping(bankFeed);
				}
			}
			if (oldVal == CABankFeedType.File)
			{
				Base.UnmapBankFeedDetails();
				Base.DeleteAccounts();
				DeleteMapping();
				DeleteExpenseReceiptsMapping();
			}
			Base.BankFeed.Cache.SetValue<CABankFeed.status>(bankFeed, status);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeedDetail.accountName> e)
		{
			var row = e.Row as CABankFeedDetail;
			var bankFeed = Base.BankFeed.Current;
			if (row == null || bankFeed == null) return;

			var newVal = e.NewValue as string;

			if (bankFeed.Type == CABankFeedType.File)
			{
				row.AccountID = newVal;
				ClearCurrentFileId(row);

				if (newVal != null && bankFeed.MultipleMapping == true && bankFeed.InstitutionID != null && row.CashAccountID != null)
				{
					Base.UnmapBankFeedDetail(row);
					Base.AddOrUpdateFeedAccountCashAccountMapping(row, Base.GetStoredMappingForInstitution(bankFeed));
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<CABankFeedDetail.cashAccountID> e)
		{
			CABankFeedDetail row = e.Row as CABankFeedDetail;
			if (row == null) return;

			ClearCurrentFileId(row);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.folderPath> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			SetSetupRequiredStatusIfNeeded(row, newVal);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.folderLogin> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			SetSetupRequiredStatusIfNeeded(row, newVal);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.folderPassword> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			SetSetupRequiredStatusIfNeeded(row, newVal);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.creditLabel> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			SetSetupRequiredStatusIfNeeded(row, newVal);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.debitLabel> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			SetSetupRequiredStatusIfNeeded(row, newVal);
		}

		protected virtual void _(Events.FieldUpdated<CABankFeed.institution> e)
		{
			var row = e.Row as CABankFeed;
			if (row == null) return;

			var newVal = e.NewValue as string;
			if (row.Type == CABankFeedType.File)
			{
				if (row.MultipleMapping == true && newVal != null)
				{
					if (Base.BankFeed.Ask(Messages.ChangeFinInstitutionWarn, MessageButtons.OKCancel) == WebDialogResult.OK)
					{
						row.InstitutionID = newVal;
						foreach (CABankFeedDetail det in Base.BankFeedDetail.Select())
						{
							if (det.CashAccountID == null) continue;

							Base.UnmapBankFeedDetail(det);
							if (row.InstitutionID != null)
							{
								Base.AddOrUpdateFeedAccountCashAccountMapping(det, Base.GetStoredMappingForInstitution(row));
							}
						}
					}
				}
				else
				{
					row.InstitutionID = newVal;
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<CABankFeed.type> e)
		{
			CABankFeed bankFeed = e.Row as CABankFeed;
			if (bankFeed == null) return;

			var oldVal = e.OldValue as string;

			if (oldVal == CABankFeedType.File &&
				Base.CurrentBankFeed.View.AskOKCancelWithCallback(null, Messages.Warning, Messages.ConfirmChangingBankFeedType, MessageIcon.Warning) != WebDialogResult.OK)
			{
				e.Cancel = true;
				e.NewValue = oldVal;
			}
		}

		protected virtual void _(Events.RowPersisting<CABankFeed> e)
		{
			var bankFeed = e.Row;
			if (e.Operation != PXDBOperation.Delete && bankFeed.Type == CABankFeedType.File)
			{
				if (string.IsNullOrEmpty(bankFeed.Institution))
				{
					var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.institution>(e.Cache));
					e.Cache.RaiseExceptionHandling<CABankFeed.institution>(bankFeed, bankFeed.Institution, ex);
					throw ex;
				}

				foreach (CABankFeedDetail det in Base.BankFeedDetail.Select())
				{
					CheckFileBankFeedAccount(bankFeed, det);
				}
			}
		}

		protected virtual void _(Events.RowPersisting<CABankFeedFieldMapping> e)
		{
			var row = e.Row;
			var cache = e.Cache;
			var bankFeed = Base.BankFeed.Current;
			if (row == null || bankFeed == null) return;

			var fileManager = GetFileSpecificManager(bankFeed);
			var reqFields = fileManager.ReqiredFieldsForMapping;
			var isOptField = !reqFields.Contains(row.TargetField);

			PXDefaultAttribute.SetPersistingCheck<CABankFeedFieldMapping.sourceFieldOrValue>(cache, row,
				(bankFeed.Type != CABankFeedType.File || (row.Active == true && isOptField)) ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing);
		}

		protected virtual void _(Events.RowPersisting<CABankFeedDetail> e)
		{
			if (e.Operation == PXDBOperation.Delete)
				return;

			var row = e.Row;
			var bankFeed = Base.BankFeed.Current;

			if (bankFeed.Type == CABankFeedType.File)
			{
				CheckFileBankFeedAccount(bankFeed, row);
			}
		}

		protected virtual void _(Events.RowDeleted<CABankFeedDetail> e)
		{
			var bankFeed = Base.BankFeed.Current;
			var bankFeedDetail = e.Row;
			if (bankFeedDetail == null || bankFeed == null) return;

			if (bankFeed.Type == CABankFeedType.File)
			{
				Base.UnmapBankFeedDetail(bankFeedDetail);

				var rowCnt = Base.BankFeedDetail.Select().RowCast<CABankFeedDetail>().Count();
				if (rowCnt == 0)
				{
					Base.BankFeed.Cache.SetValue<CABankFeed.status>(bankFeed, CABankFeedStatus.SetupRequired);
				}
			}
		}

		protected virtual FileBankFeedManager GetFileSpecificManager(CABankFeed bankFeed)
		{
			if (_fileBankFeedManager == null
				|| _fileBankFeedManager.FileFormat != bankFeed.FileFormat)
			{
				_fileBankFeedManager = FileBankFeedManagerProvider(bankFeed.FileFormat);
			}
			return _fileBankFeedManager;
		}

		protected virtual void DeleteMapping()
		{
			foreach (CABankFeedFieldMapping row in Base.BankFeedFieldMapping.Select())
			{
				Base.BankFeedFieldMapping.Delete(row);
			}
		}

		protected virtual void DeleteExpenseReceiptsMapping()
		{
			foreach (CABankFeedExpense row in Base.BankFeedExpense.Select())
			{
				Base.BankFeedExpense.Delete(row);
			}
		}

		private void ImportTransactionsFromSpecificFile(LoadFileTransactionsFilter loadFilter, CABankFeed bankFeed)
		{
			if (loadFilter.FileName == null)
			{
				var cache = LoadFileTransactions.Cache;
				var ex = new PXSetPropertyException(loadFilter, ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<LoadFileTransactionsFilter.fileName>(cache));
				cache.RaiseExceptionHandling<LoadFileTransactionsFilter.fileName>(loadFilter, loadFilter.FileName, ex);
				throw ex;
			}

			var copy = CopyBankFeedRecord(bankFeed);
			var manager = GetFileSpecificManager(bankFeed);
			var fileName = loadFilter.FileName;
			var ignoreDates = loadFilter.IgnoreDates;
			var guid = (Guid)Base.UID;

			PXLongOperation.StartOperation(Base, () =>
			{
				var graph = PXGraph.CreateInstance<CABankFeedImport>();
				var graphExt = graph.GetExtension<CABankFeedImportFile>();
				var opts = new CABankFeedImportFile.LoadSpecificFileOptions();
				opts.FileName = fileName;
				opts.IgnoreDates = ignoreDates.GetValueOrDefault();
				graphExt.LoadSpecificFile = opts;
				graph.DoImportTransactions(new List<CABankFeed>() { copy }, guid).GetAwaiter().GetResult();
			});
		}

		private void OpenLoadTransactionsFromFileDialog(CABankFeed bankFeed)
		{
			CheckFileSettings(bankFeed);
			CheckDataProvider(bankFeed);
			CheckMapping(bankFeed);

			if (Base.Caches[typeof(BankFeedFile)].Cached.Count() == 0)
			{
				var manager = GetFileSpecificManager(bankFeed);
				var copy = CopyBankFeedRecord(bankFeed);
				var files = manager.GetSharedFolderFiles(copy);
				foreach (BankFeedFile item in files)
				{
					Base.Caches[typeof(BankFeedFile)].Hold(item);
				}
			}

			LoadFileTransactions.AskExt((graph, view) =>
			{
				LoadFileTransactions.Cache.Clear();
			}, true);
		}

		private void ShowTransactionsFromFile(CABankFeed bankFeed)
		{
			var fileFilter = ShowFileTransactions.Current;
			if (fileFilter == null) return;

			if (fileFilter.FileName == null)
			{
				var ex = new PXSetPropertyException(fileFilter, ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<ShowFileTransactionsFilter.fileName>(ShowFileTransactions.Cache));
				ShowFileTransactions.Cache.RaiseExceptionHandling<ShowFileTransactionsFilter.fileName>(fileFilter, fileFilter.FileName, ex);
				throw ex;
			}

			var input = new LoadTransactionsData();
			input.TransactionsOrder = LoadTransactionsData.Order.DescDate;
			input.TestMode = true;
			var manager = GetFileSpecificManager(bankFeed);
			var bankFeedFile = PXSelectorAttribute.Select(ShowFileTransactions.Cache, fileFilter, nameof(ShowFileTransactionsFilter.fileName)) as BankFeedFile;
			var fileCopy = Base.Caches[typeof(BankFeedFile)].CreateCopy(bankFeedFile) as BankFeedFile;
			var bankFeedCopy = CopyBankFeedRecord(bankFeed);
			BankFeedFileTransactions.Cache.Clear();

			PXLongOperation.ClearStatus(Base.UID);
			PXLongOperation.StartOperation(this, () =>
			{
				try
				{
					var result = manager.GetTransactions(input, bankFeedCopy, fileCopy);
					PXLongOperation.SetCustomInfo(result, "Transactions");
				}
				catch (Exception ex)
				{
					PXLongOperation.SetCustomInfo(ex, "Error");
				}
			});
			PXLongOperation.WaitCompletion(Base.UID);

			object error = PXLongOperation.GetCustomInfo(Base.UID, "Error");
			if (error != null && error is Exception)
			{
				PXLongOperation.ClearStatus(Base.UID);
				throw (Exception)error;
			}

			var result = PXLongOperation.GetCustomInfo(Base.UID, "Transactions") as IEnumerable<BankFeedTransaction>;
			if (result != null)
			{
				PXLongOperation.ClearStatus(Base.UID);

				foreach (BankFeedTransaction item in result)
				{
					BankFeedFileTransactions.Cache.Hold(item);
				}
			}
		}

		private void CheckFileSettings(CABankFeed bankFeed)
		{
			var cache = Base.BankFeed.Cache;
			const string sftpSchema = "sftp://";

			if (string.IsNullOrEmpty(bankFeed.FolderPath))
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.folderPath>(cache));
				cache.RaiseExceptionHandling<CABankFeed.folderPath>(bankFeed, bankFeed.FolderPath, ex);
				throw ex;
			}

			if (!bankFeed.FolderPath.StartsWith(sftpSchema))
			{
				var ex = new PXSetPropertyException(bankFeed, Messages.DefineUriScheme,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.folderPath>(cache), sftpSchema);
				cache.RaiseExceptionHandling<CABankFeed.folderPath>(bankFeed, bankFeed.FolderPath, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(bankFeed.FolderLogin))
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.folderLogin>(cache));
				cache.RaiseExceptionHandling<CABankFeed.folderLogin>(bankFeed, bankFeed.FolderLogin, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(bankFeed.FolderPassword)
				&& string.IsNullOrEmpty(bankFeed.SshCertificateName))
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.folderPassword>(cache));
				cache.RaiseExceptionHandling<CABankFeed.folderPassword>(bankFeed, bankFeed.FolderPassword, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(bankFeed.DebitLabel)
				&& bankFeed.FileAmountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.debitLabel>(cache));
				cache.RaiseExceptionHandling<CABankFeed.debitLabel>(bankFeed, bankFeed.DebitLabel, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(bankFeed.CreditLabel)
				&& bankFeed.FileAmountFormat == CABankFeedFileAmountFormat.DependsOnParameter)
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.creditLabel>(cache));
				cache.RaiseExceptionHandling<CABankFeed.creditLabel>(bankFeed, bankFeed.CreditLabel, ex);
				throw ex;
			}
		}

		private void CheckDataProvider(CABankFeed bankFeed)
		{
			var cache = Base.BankFeed.Cache;
			if (bankFeed.ProviderID == null)
			{
				var ex = new PXSetPropertyException(bankFeed, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeed.providerID>(cache));
				cache.RaiseExceptionHandling<CABankFeed.providerID>(bankFeed, bankFeed.ProviderID, ex);
				throw ex;
			}
		}

		private void CheckMapping(CABankFeed bankFeed)
		{
			var manager = GetFileSpecificManager(bankFeed);
			var reqFields = manager.ReqiredFieldsForMapping;
			var cache = BankFeedFileFieldMapping.Cache;
			foreach (var item in BankFeedFileFieldMapping.Select().RowCast<CABankFeedFieldMapping>())
			{
				if (reqFields.Contains(item.TargetField) && string.IsNullOrEmpty(item.SourceFieldOrValue))
				{
					var ex = new PXSetPropertyException(item, ErrorMessages.FieldIsEmpty,
					PXUIFieldAttribute.GetDisplayName<CABankFeedFieldMapping.sourceFieldOrValue>(cache));
					cache.RaiseExceptionHandling<CABankFeedFieldMapping.sourceFieldOrValue>(item, item.SourceFieldOrValue, ex);
					throw ex;
				}
			}
		}

		private void CheckFileBankFeedAccount(CABankFeed bankFeed, CABankFeedDetail det)
		{
			var cache = Base.BankFeedDetail.Cache;
			CABankFeed duplBankFeed = null;
			CABankFeedDetail duplDet = null;
			CheckFileBankFeedAccountFields(det);

			var accName = det.AccountName.Trim().ToLowerInvariant();

			foreach (CABankFeedDetail cachedDet in Base.Caches[typeof(CABankFeedDetail)].Cached)
			{
				var cachedName = cachedDet.AccountName.Trim().ToLowerInvariant();
				if (cachedDet.LineNbr != det.LineNbr && cachedDet.BankFeedID == bankFeed.BankFeedID
					&& cachedName == accName)
				{
					var status = Base.BankFeedDetail.Cache.GetStatus(cachedDet);
					if (status != PXEntryStatus.Deleted && status != PXEntryStatus.InsertedDeleted)
					{
						duplDet = cachedDet;
						duplBankFeed = bankFeed;
						break;
					}
				}
			}

			if (duplDet != null)
			{
				var ex = new PXSetPropertyException(det, Messages.AccountWithoutMaskAlreadyLinked, PXErrorLevel.RowError, duplDet.AccountName,
					duplBankFeed.BankFeedID);
				cache.RaiseExceptionHandling<CABankFeedDetail.accountName>(det, null, ex);
				throw ex;
			}

			Base.CheckFeedAccountAlreadyExists(Base.GetBankFeedDetailsByInstitution(bankFeed.InstitutionID), accName, null);
		}

		private void CheckFileBankFeedAccountFields(CABankFeedDetail det)
		{
			var cache = Base.BankFeedDetail.Cache;
			if (string.IsNullOrEmpty(det.AccountName))
			{
				var ex = new PXSetPropertyException(det, ErrorMessages.FieldIsEmpty,
				PXUIFieldAttribute.GetDisplayName<CABankFeedDetail.accountName>(cache));
				cache.RaiseExceptionHandling<CABankFeedDetail.accountName>(det, det.AccountName, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(det.AccountID))
			{
				var ex = new PXSetPropertyException(det, ErrorMessages.FieldIsEmpty,
				PXUIFieldAttribute.GetDisplayName<CABankFeedDetail.accountID>(cache));
				cache.RaiseExceptionHandling<CABankFeedDetail.accountID>(det, det.AccountID, ex);
				throw ex;
			}

			if (string.IsNullOrEmpty(det.Currency))
			{
				var ex = new PXSetPropertyException(det, ErrorMessages.FieldIsEmpty,
				PXUIFieldAttribute.GetDisplayName<CABankFeedDetail.currency>(cache));
				cache.RaiseExceptionHandling<CABankFeedDetail.currency>(det, det.Currency, ex);
				throw ex;
			}
		}

		private void SetMatchFieldWarningIfNeeded(CABankFeedCorpCard corpCard, PXCache cache)
		{
			PXSetPropertyException ex = null;
			if (corpCard.AccountID != null && corpCard.MatchField != CABankFeedMatchField.Empty)
			{
				var field = corpCard.MatchField;
				string targetField = null;
				switch (field)
				{
					case CABankFeedMatchField.UserDesc:
						targetField = CABankFeedMappingTarget.UserDesc;
						break;
					case CABankFeedMatchField.CardNumber:
						targetField = CABankFeedMappingTarget.CardNumber;
						break;
					case CABankFeedMatchField.PayerName:
						targetField = CABankFeedMappingTarget.PayeeName;
						break;
				}

				if (targetField != null)
				{
					var mappingRow = BankFeedFileFieldMapping.Select().RowCast<CABankFeedFieldMapping>()
						.Where(i => i.TargetField == targetField).FirstOrDefault();
					if (mappingRow.Active == false)
					{
						ex = new PXSetPropertyException(corpCard, Messages.MappingWasNotSetWarn,
							PXErrorLevel.Warning);
					}
				}
			}
			cache.RaiseExceptionHandling<CABankFeedCorpCard.matchField>(corpCard, corpCard.MatchField, ex);
		}
		private string[] GetAvailableFileTransactionFields(CABankFeed bankFeed)
		{
			if (bankFeed.Type == CABankFeedType.File)
			{
				var manager = GetFileSpecificManager(bankFeed);
				var fields = manager.AvailableFieldsForMapping(bankFeed).Select(i => i.Item1).ToArray();
				return fields;
			}
			return null;
		}

		private void SetSetupRequiredStatusIfNeeded(CABankFeed bankFeed, string newValue)
		{
			if (bankFeed.Type == CABankFeedType.File && string.IsNullOrEmpty(newValue))
			{
				Base.BankFeed.Cache.SetValue<CABankFeed.status>(bankFeed, CABankFeedStatus.SetupRequired);
			}
		}

		private void ShowProviderWarnIfNeeded(PXCache cache, CABankFeed bankFeed)
		{
			var providerId = bankFeed.ProviderID;
			if (providerId != null)
			{
				bool providerExist = SelectFrom<SYProvider>.Where<SYProvider.providerID.IsEqual<@P.AsGuid>>
						.View.Select(Base, providerId).Any();

				if (!providerExist)
				{
					var ex = new PXSetPropertyException(bankFeed, Messages.ProviderNotFound, PXErrorLevel.Warning);
					cache.RaiseExceptionHandling<CABankFeed.providerID>(bankFeed, providerId, ex);
				}
			}
		}

		private bool NeedSetupFileIntegration(CABankFeed bankFeed)
		{
			return bankFeed.Type == CABankFeedType.File && bankFeed.Status == CABankFeedStatus.SetupRequired;
		}

		private CABankFeed CopyBankFeedRecord(CABankFeed bankFeed)
		{
			return (CABankFeed)Base.BankFeed.Cache.CreateCopy(bankFeed);
		}
	}
}

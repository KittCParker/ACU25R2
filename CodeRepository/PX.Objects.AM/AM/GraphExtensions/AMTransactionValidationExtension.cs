#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions
{
	public class MoveEntryValidationExt : MoveEntryBaseValidationExtension<MoveEntry> { public static bool IsActive() => true; }
	public class LaborEntryValidationExt : MoveEntryBaseValidationExtension<LaborEntry> { public static bool IsActive() => true; }

	public abstract class MoveEntryBaseValidationExtension<TGraph> : AMTransactionValidationExtension<TGraph>
		where TGraph : PXGraph, new()
	{
		protected virtual void _(Events.RowPersisting<AMMTran> e)
		{
			if (e.Row == null || string.IsNullOrWhiteSpace(e.Row.ProdOrdID) || e.Operation == PXDBOperation.Delete || e.Cancel) { return; }

			var orderType = AMOrderType.PK.Find(Base, e.Row.OrderType);
			var prodItem = AMProdItem.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID);
			var prodOper = AMProdOper.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID, e.Row.OperationID);

			if (VerifyMoveOnCompletedOrder(e.Cache, e.Row, prodItem, prodOper, orderType, null)) { return; }
			if (VerifyOverCompletedOrders(e.Cache, e.Row, prodItem, orderType)) {return; }
			if (VerifyOverCompletedOperation(e.Cache, e.Row, prodOper, orderType)) {return; }
			VerifyUnderIssuedMaterial(e.Cache, e.Row, orderType);
		}
	}

	public class MaterialEntryValidationExt : AMTransactionValidationExtension<MaterialEntry>
	{
		public static bool IsActive() => true;

		protected virtual void _(Events.FieldVerifying<AMMTran, AMMTran.inventoryID> e)
		{
			if (e.Row == null || e.Cancel || Base.IsInternalCall) { return; }
			VerifyOnTheFlyMaterial(e.Cache, e.Row, Convert.ToInt32(e.NewValue), null);
		}
	}

	public class DisassemblyEntryValidationExt : AMTransactionValidationExtension<DisassemblyEntry>
	{
		public static bool IsActive() => true;

		public override decimal GetUnreleasedMaterialQty(PXCache cache, AMProdMatl prodMatl, string? tranUom, AMMTran excludingTran)
		{
			return 0m;
		}

		protected virtual void _(Events.RowPersisting<AMDisassembleBatch> e)
		{
			if (e.Row == null || string.IsNullOrWhiteSpace(e.Row.ProdOrdID) || e.Operation == PXDBOperation.Delete || e.Cancel == true) { return; }

			var orderType = AMOrderType.PK.Find(Base, e.Row.OrderType);
			var prodItem = AMProdItem.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID);
			var asAMTran = (AMMTran)e.Row;
			if (VerifyMoveOnCompletedOrder(e.Cache, asAMTran, prodItem, AMProdOper.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID, e.Row.OperationID), orderType, e.Row)) { return; }
			VerifyOverCompletedOrders(e.Cache, asAMTran, prodItem, orderType, e.Row);
		}
	}

	public class AMReleaseProcessValidationExt : AMReleaseProcessBaseValidationExtension<AMReleaseProcess> { public static bool IsActive() => true; }
	public class AMReleaseProcess2ValidationExt : AMReleaseProcessBaseValidationExtension<AMReleaseProcess2> { public static bool IsActive() => true; }

	public abstract class AMReleaseProcessBaseValidationExtension<TGraph> : AMTransactionValidationExtension<TGraph>
		where TGraph : PXGraph, new()
	{
		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [This is an abstract class and will be reused]
		/// Overrides <seealso cref="AMReleaseProcessBase{TGraph}.CheckOverCompletedOrders(AMMTran, AMProdOper, AMProdItem, AMOrderType, decimal)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void CheckOverCompletedOrders(AMMTran ammTran, AMProdOper prodOper, AMProdItem prodItem, AMOrderType orderType, decimal moveQty)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			var tran1Ext = VerifyOverCompletedOperation(ammTran, prodOper, orderType.ExceedQtyOperations, moveQty);
			if (tran1Ext != null && !tran1Ext.IsWarning)
			{
				throw tran1Ext;
			}

			var tran2Ext = VerifyOverCompletedOrders(ammTran, prodItem, orderType.OverCompleteOrders, moveQty);
			if (tran2Ext != null && !tran2Ext.IsWarning)
			{
				throw tran2Ext;
			}
		}

		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [This is an abstract class and will be reused]
		/// Overrides <seealso cref="AMReleaseProcessBase{TGraph}.CheckMoveOnCompletedOrder(List{PXResult{AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper}})"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void CheckMoveOnCompletedOrder(List<PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper>> results)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (results == null)
			{
				return;
			}

			foreach (var result in results)
			{
				var tranException = VerifyMoveOnCompletedOrder(Base.Caches<AMMTran>(),
					result.GetItem<AMMTran>(),
					result.GetItem<AMProdItem>(),
					result.GetItem<AMProdOper>(),
					result.GetItem<AMOrderType>()?.MoveCompletedOrders
					);

				if (tranException != null && !tranException.IsWarning)
				{
					throw tranException;
				}
			}
		}

		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [This is an abstract class and will be reused]
		/// Overrides <seealso cref="AMReleaseProcessBase{TGraph}.CheckUnderIssuedMaterial(MoveOperationQtyBuilder)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void CheckUnderIssuedMaterial(MoveOperationQtyBuilder builder)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (builder == null)
			{
				return;
			}

			foreach (var result in builder.AllTranRows)
			{
				var ammTran = (AMMTran)result;
				var orderType = (AMOrderType)result;
				var prodItem = (AMProdItem)result;

				if (ammTran == null
					|| string.IsNullOrWhiteSpace(ammTran.ProdOrdID)
					|| string.IsNullOrWhiteSpace(ammTran.DocType)
					|| orderType == null || orderType.OrderType == null
					|| prodItem == null || prodItem.ProdOrdID == null
					|| ammTran.Released == true)
				{
					continue;
				}

				if (ammTran.DocType != AMDocType.Labor
					&& ammTran.DocType != AMDocType.Move)
				{
					break;
				}

				var tranException = VerifyUnderIssuedMaterial(ammTran, orderType.UnderIssueMaterial, builder.GetMoveOperationTotals(ammTran));
				if (tranException != null && !tranException.IsWarning)
				{
					throw tranException;
				}
			}
		}
	}

	public class VendorShipmentEntryValidationExt : AMTransactionValidationExtension<VendorShipmentEntry>
	{
		public static bool IsActive() => true;

		protected virtual void _(Events.RowPersisting<AMVendorShipLine> e)
		{
			if (e.Row == null || string.IsNullOrWhiteSpace(e.Row.ProdOrdID) || e.Operation == PXDBOperation.Delete || e.Cancel)
			{
				return;
			}

			var asAMTran = (AMMTran)e.Row;
			if (asAMTran == null) { return; }

			if (e.Row.LineType == AMShipLineType.WIP)
			{
				var orderType = AMOrderType.PK.Find(Base, e.Row.OrderType);
				var prodItem = AMProdItem.PK.Find(Base, asAMTran.OrderType, asAMTran.ProdOrdID);
				if (prodItem == null) { return; }
				asAMTran.LastOper = asAMTran.OperationID != null && prodItem.LastOperationID != null && asAMTran.OperationID == prodItem.LastOperationID;

				VerifyOverCompletedOperation(e.Cache, asAMTran, AMProdOper.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID, e.Row.OperationID), orderType, e.Row);
				VerifyOverCompletedOrders(e.Cache, asAMTran, prodItem, orderType, e.Row);
			}

			if (e.Row.LineType == AMShipLineType.Material)
			{
				CheckOverIssueMaterialException(e.Cache, asAMTran, e.Row.Qty, true, e.Row);
			}
		}

		protected virtual void _(Events.FieldVerifying<AMVendorShipLine, AMVendorShipLine.inventoryID> e)
		{
			if (e.Row == null || e.Row.LineType != AMShipLineType.Material) { return; }
			var asAMTran = (AMMTran)e.Row;
			VerifyOnTheFlyMaterial(e.Cache, asAMTran, Convert.ToInt32(e.NewValue), e.Row);
		}
	}

	/// <summary>
	/// Manufacturing extension to implement validation for <see cref="AMOrderType"/> data entry settings.
	/// </summary>
	public abstract class AMTransactionValidationExtension<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
	{
		#region SHARED
		protected virtual AMPSetup GetCurrentSetup()
		{
			var setup = (AMPSetup?)Base.Caches[typeof(AMPSetup)]?.Current;
			if (setup == null)
			{
				setup = (AMPSetup)SelectFrom<AMPSetup>.View.Select(Base);
				Base.Caches[typeof(AMPSetup)].Current = setup;
			}

			return setup;
		}

		protected virtual PXSetPropertyException? ConvertToSetPropertyException(AMTransactionFailedCheckException? tranFailedCheckException)
			=> tranFailedCheckException == null ? null : new PXSetPropertyException(tranFailedCheckException.Message, tranFailedCheckException.IsWarning ? PXErrorLevel.Warning : PXErrorLevel.Error);
		#endregion

		#region AMOrderType.OverCompleteOrders - "Excess Qty. for Orders"

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.OverCompleteOrders"/> - "Excess Qty. for Orders"
		/// </summary>
		protected virtual bool VerifyOverCompletedOrders(PXCache cache, AMMTran row, AMProdItem prodItem, AMOrderType orderType)
			=> VerifyOverCompletedOrders(cache, row, prodItem, orderType, null);

		/// <inheritdoc cref="VerifyOverCompletedOrders(PXCache, AMMTran, AMProdItem, AMOrderType)"/>
		protected virtual bool VerifyOverCompletedOrders(PXCache cache, AMMTran row, AMProdItem prodItem, AMOrderType orderType, object? origRow)
		{
			if (row?.OrderType == null || !row.LastOper.GetValueOrDefault() || (row.Qty.GetValueOrDefault() == 0 && row.QtyScrapped.GetValueOrDefault() == 0) || row.Released == true)
			{
				return false;
			}

			if (prodItem == null) { throw new ArgumentNullException(nameof(prodItem)); }

			var amOrderType = orderType ?? AMOrderType.PK.Find(Base, row.OrderType);
			if (amOrderType == null
				|| amOrderType.OverCompleteOrders == SetupMessage.AllowMsg)
			{
				return false;
			}

			var tranException = VerifyOverCompletedOrders(row, prodItem, amOrderType.OverCompleteOrders, GetCurrentSetup().InclScrap.GetValueOrDefault());
			if (tranException != null)
			{
				cache.RaiseExceptionHandling(
					nameof(AMMTran.Qty),
					origRow ?? row,
					row.Qty,
					ConvertToSetPropertyException(tranException));

				if (tranException.IsWarning && !Base.IsImport && !Base.IsContractBasedAPI)
				{
					PXTrace.WriteWarning(tranException.Message);
				}
				return !tranException.IsWarning;
			}
			return false;
		}

		/// <inheritdoc cref="VerifyOverCompletedOrders(PXCache, AMMTran, AMProdItem, AMOrderType)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.CheckOverCompletedOrders(PXCache, AMMTran, AMProdItem, string, bool, out AMTransactionFailedCheckException)"/></remarks>
		protected virtual AMTransactionFailedCheckException? VerifyOverCompletedOrders(AMMTran ammTran, AMProdItem prodItem, string setupMessageLevel, bool includeScrapInCompletion)
		{
			var tranQty = ammTran.IsScrap == true ? 0 : ammTran.Qty.GetValueOrDefault();
			var moveQty = tranQty + (includeScrapInCompletion ? ammTran.QtyScrapped.GetValueOrDefault() : 0m);
			return VerifyOverCompletedOrders(ammTran, prodItem, setupMessageLevel, moveQty);
		}

		/// <inheritdoc cref="VerifyOverCompletedOrders(AMMTran, AMProdItem, string, bool)"/>
		public virtual AMTransactionFailedCheckException? VerifyOverCompletedOrders(AMMTran ammTran, AMProdItem prodItem, string setupMessageLevel, decimal moveQty)
		{
			if (ammTran == null
				|| ammTran.DocType == null
				|| ammTran.OrderType == null
				|| ammTran.ProdOrdID == null
				|| moveQty == 0
				|| !ammTran.LastOper.GetValueOrDefault()
				|| string.IsNullOrWhiteSpace(setupMessageLevel)
				|| setupMessageLevel == SetupMessage.AllowMsg
				|| (setupMessageLevel == SetupMessage.WarningMsg
					&& (Base.IsImport || Base.IsContractBasedAPI))
				|| prodItem == null
				|| prodItem.QtyRemaining.GetValueOrDefault() >= moveQty)
			{
				return null;
			}

			return new AMTransactionFailedCheckException(
				Messages.GetLocal(Messages.TransactionQtyOverCompleteRemaining,
				ammTran.UOM.TrimIfNotNullEmpty(),
				UomHelper.FormatQty(moveQty),
				UomHelper.FormatQty(prodItem.QtyRemaining.GetValueOrDefault()),
				ammTran.OrderType.TrimIfNotNullEmpty(),
				ammTran.ProdOrdID.TrimIfNotNullEmpty()))
			{
				IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
			};
		}
		#endregion
		#region AMOrderType.ExceedQtyOperations - "Excess Qty. for Operations"

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.ExceedQtyOperations"/> - "Excess Qty. for Operations"
		/// </summary>
		protected virtual bool VerifyOverCompletedOperation(PXCache cache, AMMTran row, AMProdOper prodOper, AMOrderType orderType)
			=> VerifyOverCompletedOperation(cache, row, prodOper, orderType, null);

		/// <inheritdoc cref="VerifyOverCompletedOperation(PXCache, AMMTran, AMProdOper, AMOrderType)"/>
		protected virtual bool VerifyOverCompletedOperation(PXCache cache, AMMTran row, AMProdOper prodOper, AMOrderType orderType, object? origRow)
		{
			if (row?.OrderType == null || row.Qty.GetValueOrDefault() == 0 && row.QtyScrapped.GetValueOrDefault() == 0 || row.Released == true)
			{
				return false;
			}

			var amOrderType = orderType ?? (AMOrderType)PXSelectorAttribute.Select<AMMTran.orderType>(cache, row);
			if (amOrderType == null
				|| amOrderType.ExceedQtyOperations == SetupMessage.AllowMsg)
			{
				return false;
			}

			var tranException = VerifyOverCompletedOperation(row, prodOper, amOrderType.ExceedQtyOperations, GetCurrentSetup().InclScrap.GetValueOrDefault());
			if (tranException != null)
			{
				cache.RaiseExceptionHandling(
					nameof(AMMTran.Qty),
					origRow ?? row,
					row.Qty,
					ConvertToSetPropertyException(tranException));

				if (tranException.IsWarning && !Base.IsImport && !Base.IsContractBasedAPI)
				{
					PXTrace.WriteWarning(tranException.Message);
				}
				return !tranException.IsWarning;
			}
			return false;
		}

		/// <inheritdoc cref="VerifyOverCompletedOperation(PXCache, AMMTran, AMProdOper, AMOrderType)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.CheckOverCompletedOperation(PXCache, AMMTran, AMProdOper, string, bool, out AMTransactionFailedCheckException)"/></remarks>
		protected virtual AMTransactionFailedCheckException? VerifyOverCompletedOperation(AMMTran ammTran, AMProdOper prodOper, string setupMessageLevel, bool includeScrapInCompletion)
		{
			var tranQty = ammTran.IsScrap == true ? 0 : ammTran.Qty.GetValueOrDefault();
			var moveQty = tranQty + (includeScrapInCompletion ? ammTran.QtyScrapped.GetValueOrDefault() : 0m);
			return VerifyOverCompletedOperation(ammTran, prodOper, setupMessageLevel, moveQty);
		}

		/// <inheritdoc cref="VerifyOverCompletedOperation(AMMTran, AMProdOper, string, bool)"/>
		public virtual AMTransactionFailedCheckException? VerifyOverCompletedOperation(AMMTran ammTran, AMProdOper prodOper, string setupMessageLevel, decimal moveQty)
		{
			if (ammTran == null || ammTran.OrderType == null || ammTran.ProdOrdID == null || ammTran.OperationID == null ||
				moveQty == 0 ||
				string.IsNullOrWhiteSpace(setupMessageLevel) ||
				setupMessageLevel == SetupMessage.AllowMsg || (setupMessageLevel == SetupMessage.WarningMsg
				&& (Base.IsImport || Base.IsContractBasedAPI)) ||
				prodOper == null || moveQty <= prodOper.QtyRemaining.GetValueOrDefault())
			{
				return null;
			}

			return new AMTransactionFailedCheckException(Messages.GetLocal(
					setupMessageLevel == SetupMessage.WarningMsg
						? Messages.TransactionQtyOverCompleteOperWarning
						: Messages.TransactionQtyOverCompleteOperError,
					prodOper.OperationCD.TrimIfNotNullEmpty(),
					ammTran.OrderType.TrimIfNotNullEmpty(),
					ammTran.ProdOrdID.TrimIfNotNullEmpty(),
					UomHelper.FormatQty(prodOper.QtyRemaining.GetValueOrDefault())))
			{
				IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
			};
		}
		#endregion
		#region AMOrderType.MoveCompletedOrders - "Move on Completed Operations"

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.MoveCompletedOrders"/> - "Move on Completed Operations"
		/// </summary>
		protected virtual bool VerifyMoveOnCompletedOrder(PXCache cache, AMMTran tran, AMProdItem prodItem, AMProdOper prodOper, AMOrderType orderType, object? origRow)
		{
			if (string.IsNullOrWhiteSpace(tran?.ProdOrdID)
				|| string.IsNullOrWhiteSpace(tran!.DocType)
				|| orderType?.MoveCompletedOrders == null
				|| tran.Released == true
				|| (tran.DocType != AMDocType.Labor
					&& tran.DocType != AMDocType.Move))
			{
				return false;
			}

			var tranException =  VerifyMoveOnCompletedOrder(cache, tran, prodItem, prodOper, orderType.MoveCompletedOrders);
			if (tranException != null)
			{
				cache.RaiseExceptionHandling(
					nameof(AMMTran.Qty),
					origRow ?? tran,
					tran.Qty,
					ConvertToSetPropertyException(tranException));

				if (tranException.IsWarning && !Base.IsImport && !Base.IsContractBasedAPI)
				{
					PXTrace.WriteWarning(tranException.Message);
				}
				return !tranException.IsWarning;
			}
			return false;
		}

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.MoveCompletedOrders"/> - "Move on Completed Operations"
		/// </summary>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.CheckMoveOnCompletedOperation(PXCache, AMMTran, AMProdOper, AMProdItem, string, out AMTransactionFailedCheckException)"/></remarks>
		public virtual AMTransactionFailedCheckException? VerifyMoveOnCompletedOrder(PXCache cache, AMMTran ammTran, AMProdItem prodItem, AMProdOper prodOper, string? setupMessageLevel)
		{
			if (ammTran == null
				|| ammTran.DocType == null
				|| ammTran.OrderType == null
				|| ammTran.ProdOrdID == null
				|| (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
				|| string.IsNullOrWhiteSpace(setupMessageLevel)
				|| setupMessageLevel == SetupMessage.AllowMsg
				|| (setupMessageLevel == SetupMessage.WarningMsg
					&& (Base.IsImport || Base.IsContractBasedAPI))
				|| prodOper == null
				|| prodItem == null)
			{
				return null;
			}

			var isWarning = setupMessageLevel == SetupMessage.WarningMsg ||
							ammTran.Qty.GetValueOrDefault() < 0 ||
							ammTran.QtyScrapped.GetValueOrDefault() < 0;

			if (prodItem.Completed == true)
			{
				return new AMTransactionFailedCheckException(
				Messages.GetLocal(Messages.ProductionComplete,
				Messages.GetLocal(Messages.Order),
				prodOper.OrderType.TrimIfNotNullEmpty(),
				prodOper.ProdOrdID.TrimIfNotNullEmpty(),
				string.Empty))
				{
					IsWarning = isWarning
				};
			}

			if (prodOper.StatusID == ProductionOrderStatus.Completed)
			{
				return new AMTransactionFailedCheckException(
				Messages.GetLocal(Messages.ProductionComplete,
				Messages.GetLocal(Messages.Operation),
				prodOper.OrderType.TrimIfNotNullEmpty(),
				prodOper.ProdOrdID.TrimIfNotNullEmpty(),
				prodOper.OperationCD))
				{
					IsWarning = isWarning
				};
			}

			return null;
		}

		#endregion
		#region AMOrderType.OverIssueMaterial - "Over Issue Material"

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.OverIssueMaterial"/> - "Over Issue Material"
		/// </summary>
		public virtual bool CheckOverIssueMaterialException(PXCache cache, AMMTran ammTran, decimal? newQty, bool raiseExceptionHandling)
			=> CheckOverIssueMaterialException(cache, ammTran, newQty, raiseExceptionHandling, null);

		/// <inheritdoc cref="CheckOverIssueMaterialException(PXCache, AMMTran, decimal?, bool)"/>
		public virtual bool CheckOverIssueMaterialException(PXCache cache, AMMTran ammTran, decimal? newQty, bool raiseExceptionHandling, object? origRow)
		{
			if (ammTran?.ProdOrdID == null || ammTran.OperationID == null || ammTran.InventoryID == null || ammTran.Released == true)
			{
				return false;
			}

			var setPropertyException = ConvertToSetPropertyException(CheckOverIssueMaterialException(Base.Caches[typeof(AMMTran)], ammTran, newQty));
			if (setPropertyException == null) { return false; }

			if (raiseExceptionHandling)
			{
				cache.RaiseExceptionHandling(
					nameof(AMMTran.Qty),
					origRow ?? ammTran,
					ammTran.Qty,
					setPropertyException);
			}

			return setPropertyException?.ErrorLevel == PXErrorLevel.Error || setPropertyException?.ErrorLevel == PXErrorLevel.RowError;
		}

		public virtual decimal GetUnreleasedMaterialQty(PXCache cache, AMProdMatl prodMatl, string? tranUom, AMMTran excludingTran)
			=> ProductionTransactionHelper.GetUnreleasedMaterialQty(cache, prodMatl, tranUom, excludingTran);

		/// <inheritdoc cref="CheckOverIssueMaterialException(PXCache, AMMTran, decimal?, bool)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.TryCheckOverIssueMaterialSetPropertyException(PXCache, AMMTran, decimal?, out PXSetPropertyException)"/></remarks>
		public virtual AMTransactionFailedCheckException? CheckOverIssueMaterialException(PXCache cache, AMMTran ammTran, decimal? newQty)
		{
			if (ammTran == null ||ammTran.DocType == null || ammTran.OrderType == null || ammTran.ProdOrdID == null || newQty.GetValueOrDefault() == 0)
			{
				return null;
			}

			var amOrderType = (AMOrderType)PXSelect<AMOrderType,
				Where<AMOrderType.orderType, Equal<Required<AMOrderType.orderType>>>>
				.Select(Base, ammTran.OrderType);

			if (ProductionTransactionHelper.CanSkipOrderTypeCheck<AMOrderType.overIssueMaterial>(Base, amOrderType))
			{
				return null;
			}

			AMProdMatl amProdMatl = PXSelect<AMProdMatl,
				Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
					And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
					And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
					And<AMProdMatl.lineID, Equal<Required<AMProdMatl.lineID>>>>>>>
				.Select(Base, ammTran.OrderType, ammTran.ProdOrdID, ammTran.OperationID, ammTran.MatlLineId);

			if (amProdMatl == null)
			{
				return null;
			}

			var qtyRemaining = amProdMatl.QtyRemaining.GetValueOrDefault();
			if (!amProdMatl.UOM.EqualsWithTrim(ammTran.UOM))
			{
				//Convert production UOM qty remaining...
				if (UomHelper.TryConvertFromToQty<AMProdMatl.inventoryID>(Base.Caches<AMProdMatl>(), amProdMatl,
					amProdMatl.UOM, ammTran.UOM, qtyRemaining, out var convertedQty))
				{
					qtyRemaining = convertedQty.GetValueOrDefault();
				}
			}

			var unreleasedQty = amOrderType.IncludeUnreleasedOverIssueMaterial.GetValueOrDefault()
				? GetUnreleasedMaterialQty(cache, amProdMatl, ammTran.UOM, ammTran)
				: 0m;

			qtyRemaining -= unreleasedQty;

			if ((amProdMatl.IsByproduct == false && newQty.GetValueOrDefault() <= qtyRemaining) || (amProdMatl.IsByproduct == true && newQty.GetValueOrDefault() >= qtyRemaining))
			{
				return null;
			}

			var currentInventoryId = cache.GetStateExt(ammTran, nameof(AMMTran.InventoryID));
			var currentOperationCd = cache.GetStateExt(ammTran, nameof(AMMTran.OperationID));
			var msgParams = new List<object>
			{
				ammTran.UOM,
				UomHelper.FormatQty(newQty.GetValueOrDefault()),
				UomHelper.FormatQty(qtyRemaining.NotLessZero()),
				$"{ammTran.OrderType} {ammTran.ProdOrdID.TrimIfNotNullEmpty()}",
				currentOperationCd ?? ammTran.OperationID.GetValueOrDefault(),
				currentInventoryId == null ? string.Empty : Convert.ToString(currentInventoryId).TrimIfNotNullEmpty(),
				amProdMatl?.LineNbr ?? 0
			};
			var containsUnreleasedQty = unreleasedQty != 0m;

			if (containsUnreleasedQty)
			{
				msgParams.Add(UomHelper.FormatQty(unreleasedQty));
			}

			var exceptionMsg =
				Messages.GetLocal(
					containsUnreleasedQty
						? Messages.MaterialQuantityOverIssueWithUnreleasedQty
						: Messages.MaterialQuantityOverIssue,
					msgParams.ToArray());

			return new AMTransactionFailedCheckException(exceptionMsg) { IsWarning = amOrderType.OverIssueMaterial == SetupMessage.WarningMsg };
		}
		#endregion
		#region AMOrderType.IssueMaterialOnTheFly - "Issue Material Not On Order"

		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.IssueMaterialOnTheFly"/> - "Issue Material Not On Order"
		/// </summary>
		public virtual void VerifyOnTheFlyMaterial(PXCache cache, AMMTran row, int? inventoryID, object? origRow)
		{
			if (row == null || inventoryID == null || row.Released == true) { return; }

			var orderType = (AMOrderType)PXSelectorAttribute.Select(cache, origRow ?? row, nameof(AMMTran.OrderType));
			if (orderType == null || ProductionTransactionHelper.CanSkipOrderTypeCheck<AMOrderType.issueMaterialOnTheFly>(cache.Graph, orderType)
				|| IsInventoryOnProductionOrder( inventoryID, row.OrderType, row.ProdOrdID))
			{
				return;
			}

			InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, inventoryID);

			var errorLevel = orderType.IssueMaterialOnTheFly == SetupMessage.ErrorMsg
				? PXErrorLevel.Error
				: PXErrorLevel.Warning;

			var setPropertyEx = new PXSetPropertyException(Messages.ItemNotOnProductionOrder,
				errorLevel,
				item?.InventoryCD, row.OrderType, row.ProdOrdID)
			{
				ErrorValue = item?.InventoryCD
			};

			if (errorLevel == PXErrorLevel.Error)
			{
				throw setPropertyEx;
			}

			cache.RaiseExceptionHandling(nameof(AMMTran.InventoryID), origRow ?? row, row.InventoryID, setPropertyEx);
		}

		/// <inheritdoc cref="VerifyOnTheFlyMaterial(PXCache, AMMTran, int?, object?)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.IsInventoryOnProductionOrder(PXGraph, int?, string, string)"/></remarks>
		public virtual bool IsInventoryOnProductionOrder(int? inventoryId, string orderType, string prodOrdId)
		{
			if (inventoryId == null || string.IsNullOrWhiteSpace(orderType) ||
				string.IsNullOrWhiteSpace(prodOrdId))
			{
				return false;
			}

			return (AMProdMatl)PXSelect<AMProdMatl,
				Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
					And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
						And<AMProdMatl.inventoryID, Equal<Required<AMProdMatl.inventoryID>>>>>>
				.SelectWindowed(Base, 0, 1, orderType, prodOrdId, inventoryId) != null;
		}

		#endregion
		#region AMOrderType.UnderIssueMaterial - "Under Issue Material"
		/// <summary>
		/// Production order type check validation <see cref="AMOrderType.UnderIssueMaterial"/> - "Under Issue Material"
		/// </summary>
		public virtual bool VerifyUnderIssuedMaterial(PXCache sender, AMMTran row, AMOrderType orderType)
		{
			if (row == null
				|| row.Qty.GetValueOrDefault() <= 0
				|| row.Released == true)
			{
				return false;
			}

			var amOrderType = orderType ?? (AMOrderType)PXSelectorAttribute.Select<AMMTran.orderType>(sender, row);
			if (amOrderType == null || amOrderType.UnderIssueMaterial == SetupMessage.AllowMsg)
			{
				return false;
			}

			var tranException = VerifyUnderIssuedMaterial(row, amOrderType.UnderIssueMaterial, null);
			if (tranException != null)
			{
				sender.RaiseExceptionHandling<AMMTran.qty>(
					row,
					row.Qty,
					ConvertToSetPropertyException(tranException));

				if (tranException.IsWarning && !Base.IsImport && !Base.IsContractBasedAPI)
				{
					PXTrace.WriteWarning(tranException.Message);
				}
				return !tranException.IsWarning;
			}
			return false;
		}

		protected virtual bool SkipVerifyUnderIssuedMaterial(AMMTran ammTran, string setupMessageLevel)
			=> ammTran?.DocType == null
				|| ammTran.OrderType == null
				|| ammTran.ProdOrdID == null
				|| (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
				|| string.IsNullOrWhiteSpace(setupMessageLevel)
				|| setupMessageLevel == SetupMessage.AllowMsg
				|| (setupMessageLevel == SetupMessage.WarningMsg
					&& (Base.IsImport || Base.IsContractBasedAPI))
				|| (ammTran.DocType != AMDocType.Move
				&& ammTran.DocType != AMDocType.Labor
				&& ammTran.DocType != AMDocType.Disassembly);

		/// <inheritdoc cref="VerifyUnderIssuedMaterial(PXCache, AMMTran, AMOrderType)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.CheckUnderIssuedMaterial(PXGraph, AMMTran, MoveOperationQtyTotals, string, bool, out AMTransactionFailedCheckException)"/></remarks>
		public virtual AMTransactionFailedCheckException? VerifyUnderIssuedMaterial(AMMTran ammTran, string setupMessageLevel, MoveOperationQtyTotals? operationTotals)
		{
			if (SkipVerifyUnderIssuedMaterial(ammTran, setupMessageLevel)) { return null; }

			if (operationTotals == null)
			{
				operationTotals = MoveOperationQtyBuilder.ConstructSingleBuilder(Base, ammTran);
			}

			if (operationTotals == null || operationTotals.OperationTotals.Count == 0) { return null; }

			var transactionTotal = operationTotals.GetTransactionOperationTotal();
			if (transactionTotal?.ProdOper == null) { return null; }

			return VerifyUnderIssuedMaterial(ammTran, setupMessageLevel, operationTotals, 8,
				PXSelect<
				AMProdMatlInventory,
				Where<AMProdMatlInventory.orderType, Equal<Required<AMProdMatlInventory.orderType>>,
					And<AMProdMatlInventory.prodOrdID, Equal<Required<AMProdMatlInventory.prodOrdID>>,
					And<AMProdMatlInventory.operationCD, LessEqual<Required<AMProdMatlInventory.operationCD>>,
					And<AMProdMatlInventory.bFlush, Equal<False>>>>>>
				.Select(Base, transactionTotal.ProdOper.OrderType, transactionTotal.ProdOper.ProdOrdID, transactionTotal.ProdOper.OperationCD).ToFirstTableList());
		}

		/// <inheritdoc cref="VerifyUnderIssuedMaterial(PXCache, AMMTran, AMOrderType)"/>
		/// <remarks>Previously found in <see cref="ProductionTransactionHelper.CheckUnderIssuedMaterial(PXGraph, AMMTran, MoveOperationQtyTotals, string, bool, out AMTransactionFailedCheckException)"/></remarks>
		protected virtual AMTransactionFailedCheckException? VerifyUnderIssuedMaterial(
			AMMTran ammTran, string setupMessageLevel, MoveOperationQtyTotals operationTotals, int maxMaterial, List<AMProdMatlInventory> prodMaterials)
		{
			if (prodMaterials == null || maxMaterial <= 0 ) { return null; }

			var materialCntr = 0;
			var sb = new StringBuilder();
			foreach (var prodMatl in prodMaterials)
			{
				if (prodMatl?.ProdOrdID == null ||
				prodMatl.QtyReq.GetValueOrDefault() <= 0)
				{
					continue;
				}

				var oper = operationTotals.GetOperationTotal(prodMatl);
				if (oper == null)
				{
					continue;
				}

				//Using the BaseQtyComplete from the MoveOperationQtyTotal will contain the total from previous and current transaction
				var totalExpected = prodMatl.GetTotalReqQtyCompanyRounded(oper.ProdOper?.BaseQtyComplete ?? 0m);
				if (UomHelper.QuantityRound(prodMatl.QtyActual.GetValueOrDefault()) >= totalExpected || totalExpected <= 0)
				{
					continue;
				}

				sb.AppendLine(Messages.GetLocal(
					Messages.UnderIssuedMaterial,
					prodMatl.InventoryCD.TrimIfNotNullEmpty(),
					prodMatl.OrderType.TrimIfNotNullEmpty(),
					prodMatl.ProdOrdID.TrimIfNotNullEmpty(),
					prodMatl.OperationCD,
					prodMatl.LineID.GetValueOrDefault(),
					prodMatl.UOM.TrimIfNotNullEmpty(),
					UomHelper.FormatQty(prodMatl.QtyActual),
					UomHelper.FormatQty(totalExpected)));

				materialCntr++;

				if (materialCntr >= maxMaterial)
				{
					break;
				}
			}

			if (sb.Length == 0)
			{
				return null;
			}

			return new AMTransactionFailedCheckException(sb.ToString())
			{
				IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
			};
		}
		#endregion
	}
}

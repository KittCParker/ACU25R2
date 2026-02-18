using System.Collections.Generic;
using System.Diagnostics;
using PX.Objects.AM.Attributes;
using PX.Data;
using System;
using System.Linq;

namespace PX.Objects.AM
{
    public sealed class ProductionOperationCostResults
    {
        public readonly AMProdItem ProdItem;
        public readonly string CostType;
        public decimal UnitAmount;
        public decimal TotalAmount;

        private List<OperationCostResult> _operationResults;
        public List<OperationCostResult> OperationResults => _operationResults;

        public ProductionOperationCostResults(AMProdItem amProdItem)
        {
            if (amProdItem == null
                || string.IsNullOrWhiteSpace(amProdItem.OrderType)
                || string.IsNullOrWhiteSpace(amProdItem.ProdOrdID))
            {
                throw new PXArgumentException(nameof(amProdItem));
            }

            ProdItem = amProdItem;
            CostType = AMTranType.OperWIPComplete;

            _operationResults = new List<OperationCostResult>();
        }

        public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount)
        {
            AddOperationCost(prodOper, unitAmount, totalAmount, true);
        }

		[Obsolete]
        public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty)
        {
            AddOperationCost(prodOper, unitAmount, totalAmount, processQty, true);
        }

		public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty, decimal processBaseQty)
        {
            AddOperationCost(prodOper, unitAmount, totalAmount, processQty, processBaseQty, true);
        }

        public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, bool includeInTotal)
        {
            AddOperationCost(prodOper, unitAmount, totalAmount, 0m, includeInTotal);
        }

        public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty, bool includeInTotal)
        {
            AddOperationCost(new OperationCostResult(prodOper, unitAmount, totalAmount, processQty, CostType), includeInTotal);
        }

		public void AddOperationCost(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty, decimal processBaseQty, bool includeInTotal)
        {
            AddOperationCost(new OperationCostResult(prodOper, unitAmount, totalAmount, processQty, processBaseQty, CostType), includeInTotal);
        }

        public void AddOperationCost(OperationCostResult operationCostResult, bool includeInTotal)
        {
            _operationResults.Add(operationCostResult);
            if (includeInTotal)
            {
                UnitAmount += operationCostResult.UnitAmount;
                TotalAmount += operationCostResult.TotalAmount;
            }
        }

		public void CalculateTotal()
		{
			decimal unitAmnt = 0m;
			decimal totalAmnt = 0m;
			decimal qty = 0m;
			foreach(var operResult in _operationResults)
			{
				totalAmnt += operResult.TotalAmount;
				qty += operResult.ProcessQty;
			}
			if(Math.Abs(qty) > 0) unitAmnt = totalAmnt / qty;
			UnitAmount = unitAmnt;
			TotalAmount = totalAmnt;
		}

		public void CalculateTotal(decimal qty)
		{
			TotalAmount = _operationResults.Sum(s => s.TotalAmount);
			UnitAmount = qty == 0m ? 0m : (TotalAmount / qty);
		}

        [DebuggerDisplay("[{ProdOper.OrderType}:{ProdOper.ProdOrdID}:{ProdOper.OperationID}] UnitAmount = {UnitAmount}; TotalAmount = {TotalAmount}")]
        public struct OperationCostResult
        {
            public AMProdOper ProdOper;
            public decimal UnitAmount;
            public decimal TotalAmount;
            public string CostType;
            public decimal ProcessQty;
			public decimal ProcessBaseQty;
			public decimal? TotalExpectedCost;

            public OperationCostResult(AMProdOper prodOper, decimal unitAmount, decimal totalAmount)
            {
                if (string.IsNullOrWhiteSpace(prodOper?.OrderType) || string.IsNullOrWhiteSpace(prodOper.ProdOrdID) || prodOper.OperationID == null)
                {
                    throw new PXArgumentException(nameof(prodOper));
                }

                ProdOper = prodOper;
                UnitAmount = unitAmount;
                TotalAmount = totalAmount;
                CostType = AMTranType.OperWIPComplete;
                ProcessQty = 0m;
				ProcessBaseQty = 0m;
				TotalExpectedCost = null;
            }

			public OperationCostResult(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal? totalExpectedCost)
			{
				if (string.IsNullOrWhiteSpace(prodOper?.OrderType) || string.IsNullOrWhiteSpace(prodOper.ProdOrdID) || prodOper.OperationID == null)
				{
					throw new PXArgumentException(nameof(prodOper));
				}

				ProdOper = prodOper;
				UnitAmount = unitAmount;
				TotalAmount = totalAmount;
				CostType = AMTranType.OperWIPComplete;
				ProcessQty = 0m;
				ProcessBaseQty = 0m;
				TotalExpectedCost = totalExpectedCost;
			}

			public OperationCostResult(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty, string costType)
            {
                if (string.IsNullOrWhiteSpace(prodOper?.OrderType) || string.IsNullOrWhiteSpace(prodOper.ProdOrdID) || prodOper.OperationID == null)
                {
                    throw new PXArgumentException(nameof(prodOper));
                }

                ProdOper = prodOper;
                UnitAmount = unitAmount;
                TotalAmount = totalAmount;
                CostType = costType;
                ProcessQty = processQty;
				ProcessBaseQty = processQty;
				TotalExpectedCost = null;
			}

			public OperationCostResult(AMProdOper prodOper, decimal unitAmount, decimal totalAmount, decimal processQty, decimal processBaseQty, string costType)
            {
                if (string.IsNullOrWhiteSpace(prodOper?.OrderType) || string.IsNullOrWhiteSpace(prodOper.ProdOrdID) || prodOper.OperationID == null)
                {
                    throw new PXArgumentException(nameof(prodOper));
                }

                ProdOper = prodOper;
                UnitAmount = unitAmount;
                TotalAmount = totalAmount;
                CostType = costType;
                ProcessQty = processQty;
				ProcessBaseQty = processBaseQty;
				TotalExpectedCost = null;
			}
        }
    }
}

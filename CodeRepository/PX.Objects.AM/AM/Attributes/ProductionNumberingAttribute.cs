using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// AM - Production Order ID Numbering Attribute
	/// </summary>
    public class ProductionNumberingAttribute : AutoNumberAttribute
    {
        public ProductionNumberingAttribute()
                : base(typeof(Search<AMOrderType.prodNumberingID, Where<AMOrderType.orderType, Equal<Current<AMProdItem.orderType>>>>), typeof(AMProdItem.prodDate))
        {
        }

		/// <summary>
		/// Symbol that seperates the production order and the suffix used for subassemblies
		/// ex: AM000001-002
		/// </summary>
		public string Separator = "-";

		/// <summary>
		/// Flag used to override GetNewNumberSymbol() to help add suffix in production nbr
		/// </summary>
		protected bool ForceUserNumbering = false;

		/// <summary>
		/// Overrides <seealso cref="AutoNumberAttribute.GetNewNumberSymbol()"/> <br/>
		/// <inheritdoc cref="AutoNumberAttribute.GetNewNumberSymbol()"/>
		/// </summary>
		protected override string GetNewNumberSymbol() => ForceUserNumbering ? null : base.GetNewNumberSymbol();

		/// <summary>
		/// Overrides <seealso cref="AutoNumberAttribute.RowPersisting(PXCache, PXRowPersistingEventArgs)"/>
		/// </summary>
		public override void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			var prodItem = e.Row as AMProdItem;
			if (prodItem == null
				|| (e.Operation & PXDBOperation.Command) != PXDBOperation.Insert
				|| UserNumbering == true /* No suffix when manual numbering */
				|| AMOrderType.PK.Find(sender.Graph, prodItem.OrderType)?.AddSubassemblySuffix != true)
			{
				base.RowPersisting(sender, e);
				return;
			}
 
			var isChildOrder = prodItem.ProductOrdID != null;
			if (isChildOrder)
			{
				ForceUserNumbering = true;
				// Acuminator disable once PX1043 SavingChangesInEventHandlers [Same implementation as AutoNumberAttribute.GetNextNumber()]
				var nextChildNumber = GetNextChildOrderNbr(prodItem.ProductOrderType.Trim(), prodItem.ProductOrdID.Trim(), prodItem);
				NewNumber = null;
				prodItem.ProdOrdID = FormatNextNumber(GetBaseOrderNumber(prodItem.ProductOrdID.Trim()), nextChildNumber);
			}
 
			try
			{
				base.RowPersisting(sender, e);
			}
			finally
			{
				ForceUserNumbering = false;
			}
 
 
			if (!isChildOrder && !string.IsNullOrEmpty(NewNumber))
			{
				NewNumber = FormatNextNumber(NewNumber, 0);
				sender.SetValue(e.Row, _FieldName, NewNumber);
			}
		}

		/// <summary>
		/// Gets the next production order id suffix
		/// </summary>
		/// <param name="orderType">Product Order Type</param>
		/// <param name="prodOrdID">Product Prod Order ID</param>
		/// <param name="prodItem">Creating Production Order</param>
		/// <returns>int</returns>
		public virtual int GetNextChildOrderNbr(string orderType, string prodOrdID, AMProdItem prodItem)
		{
			if (IS_SEPARATE_SCOPE)
			{
				using (new PXConnectionScope())
				{
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						PXTransactionScope.SetSuppressWorkflow(true);
						var NewNumber = GetNextChildOrderNbrInt(orderType, prodOrdID, prodItem);
						ts.Complete();
						return NewNumber;
					}
				}
			}
 
			return GetNextChildOrderNbrInt(orderType, prodOrdID, prodItem);
		}

		/// <summary>
		/// Gets the next production order id suffix. <br/>
		/// Inserts or Updates AMProdNumber record corresponding to the Product Production Order
		/// </summary>
		/// <param name="orderType">Product Order Type</param>
		/// <param name="prodOrdID">Product Prod Order ID</param>
		/// <param name="prodItem">Creating Production Order</param>
		/// <returns>int</returns>
		protected virtual int GetNextChildOrderNbrInt(string orderType, string prodOrdID, AMProdItem prodItem)
		{	
			var nextNumber = 1;
			var numbering = GetNumbering(orderType, prodOrdID);
			if (numbering == null)
			{
				PXDatabase.Insert<AMProdNumber>(
					new PXDataFieldAssign<AMProdNumber.orderType>(PXDbType.Char, 2, orderType),
					new PXDataFieldAssign<AMProdNumber.prodOrdID>(PXDbType.VarChar, 19, prodOrdID),
					new PXDataFieldAssign<AMProdNumber.childOrderCntr>(PXDbType.Int, 4, nextNumber),
					new PXDataFieldAssign<AMProdNumber.createdDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
					new PXDataFieldAssign<AMProdNumber.createdByScreenID>(PXDbType.Char, 8, prodItem?.CreatedByScreenID),
					new PXDataFieldAssign<AMProdNumber.createdByID>(PXDbType.UniqueIdentifier, prodItem?.CreatedByID),
					new PXDataFieldAssign<AMProdNumber.lastModifiedDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
					new PXDataFieldAssign<AMProdNumber.lastModifiedByScreenID>(PXDbType.Char, 8, prodItem?.LastModifiedByScreenID),
					new PXDataFieldAssign<AMProdNumber.lastModifiedByID>(PXDbType.UniqueIdentifier, prodItem?.LastModifiedByID)
					);
 
				return nextNumber;
			}
 
			nextNumber = numbering.ChildOrderCntr.GetValueOrDefault() + 1;
 
			PXDatabase.Update<AMProdNumber>(
				new PXDataFieldAssign<AMProdNumber.childOrderCntr>(nextNumber),
				new PXDataFieldRestrict<AMProdNumber.orderType>(orderType),
				new PXDataFieldRestrict<AMProdNumber.prodOrdID>(prodOrdID),
				new PXDataFieldAssign<AMProdNumber.createdDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
				new PXDataFieldAssign<AMProdNumber.createdByScreenID>(PXDbType.Char, 8, prodItem?.CreatedByScreenID),
				new PXDataFieldAssign<AMProdNumber.createdByID>(PXDbType.UniqueIdentifier, prodItem?.CreatedByID),
				new PXDataFieldAssign<AMProdNumber.lastModifiedDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
				new PXDataFieldAssign<AMProdNumber.lastModifiedByScreenID>(PXDbType.Char, 8, prodItem?.LastModifiedByScreenID),
				new PXDataFieldAssign<AMProdNumber.lastModifiedByID>(PXDbType.UniqueIdentifier, prodItem?.LastModifiedByID));
 
			return nextNumber;
		}

		/// <summary>
		/// Gets the correspinding AMProdNumber record of the product production order
		/// </summary>
		/// <param name="orderType">Product Order Type</param>
		/// <param name="prodOrdID">Product Production Order ID</param>
		/// <returns><see cref="AMProdNumber"/></returns>
		public static AMProdNumber GetNumbering(string orderType, string prodOrdID)
		{
			if (orderType == null || prodOrdID == null)
			{
				return null;
			}
			using (PXDataRecord record = PXDatabase.SelectSingle<AMProdNumber>(
				new PXDataField<AMProdNumber.childOrderCntr>(),
				new PXDataFieldValue<AMProdNumber.orderType>(PXDbType.Char, 2, orderType),
				new PXDataFieldValue<AMProdNumber.prodOrdID>(PXDbType.VarChar, 19, prodOrdID)
				))
			{
				if (record == null)
					return null;
 
				return new AMProdNumber
				{
					OrderType = orderType,
					ProdOrdID = prodOrdID,
					ChildOrderCntr = record.GetInt32(0) ?? 0
				};
			}
		}

		/// <summary>
		/// Format suffix with production order number
		/// ex: ProdNbr = AM000001, Suffix = 3  --> AM000001-003
		/// </summary>
		/// <param name="orderNumber">Production Order Nbr(Product)</param>
		/// <param name="number">Suffix</param>
		/// <returns>Formatted Production Order Nbr</returns>
		public virtual string FormatNextNumber(string orderNumber, int number) => string.Join(Separator, orderNumber, number.ToString().PadLeft(3, '0'));

		/// <summary>
		/// Gets the base order nbr. Usually the first portion of the product order Nbr(wthout the suffix)
		/// Ex: AM000001-000 --> AM000001
		/// </summary>
		/// <param name="orderNumber">Production Order Nbr</param>
		/// <returns>string - Base Prodution Order Nbr</returns>
		public virtual string GetBaseOrderNumber(string orderNumber)
		{
			if (string.IsNullOrWhiteSpace(orderNumber))
			{
				return string.Empty;
			}
 
			var separatorIndex = orderNumber.LastIndexOf(Separator);
			return separatorIndex >= 0 ? orderNumber.Substring(0, separatorIndex) : orderNumber;
		}
    }
}

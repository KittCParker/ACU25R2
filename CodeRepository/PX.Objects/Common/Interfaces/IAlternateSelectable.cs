namespace PX.Objects.Common.Interfaces
{
	public interface IAlternateSelectable
	{
		string AlternateID { get; set; }
		string AlternateType { get; set; }
		string AlternateDescr { get; set; }

		string BarCode { get; set; }
		string BarCodeType { get; set; }
		string BarCodeDescr { get; set; }

		string InventoryAlternateID { get; set; }
		string InventoryAlternateType { get; set; }
		string InventoryAlternateDescr { get; set; }

		int? InventoryID { get; set; }
	}
}

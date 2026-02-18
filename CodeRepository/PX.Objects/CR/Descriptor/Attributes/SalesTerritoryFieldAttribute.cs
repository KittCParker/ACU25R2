using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.CR
{
	/// <summary>
	/// The attribute used in FK of <see cref="SalesTerritory.salesTerritoryID"/> fields.
	/// </summary>
	[PXDBString(15, IsUnicode = true)]
	[PXUIField(DisplayName = "Sales Territory", FieldClass = FeaturesSet.salesTerritoryManagement.FieldClass)]
	[PXSelector(typeof(Search2<
				SalesTerritory.salesTerritoryID,
			LeftJoin<Country,
				On<Country.countryID, Equal<SalesTerritory.countryID>>>>),
		fieldList: new []
		{
			typeof(SalesTerritory.salesTerritoryID),
			typeof(SalesTerritory.name),
			typeof(SalesTerritory.salesTerritoryType),
			typeof(Country.countryID),
			typeof(Country.description)
		},
		DescriptionField = typeof(SalesTerritory.name))]
	[PXRestrictor(typeof(Where<SalesTerritory.isActive, Equal<True>>), CS.MessagesNoPrefix.SalesTerritoryInactive, ShowWarning = true)]
	public class SalesTerritoryFieldAttribute : AcctSubAttribute { }
}

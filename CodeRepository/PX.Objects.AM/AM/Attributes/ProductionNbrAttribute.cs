using PX.Data;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Standard Production Nbr field attribute
    /// </summary>
    [PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC")]
    [PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
    public class ProductionNbrAttribute : PXEntityAttribute
    {

    }
}

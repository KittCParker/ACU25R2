using PX.Data;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Manufacturing Shift field attribute
    /// </summary>
    [PXDBString(15, InputMask = "####", IsUnicode = true)]
    [PXUIField(DisplayName = "Shift")]
    public class ShiftCDFieldAttribute : PXEntityAttribute 
    {
    }
}

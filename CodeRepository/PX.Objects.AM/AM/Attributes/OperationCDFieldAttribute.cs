using System;
using PX.Data;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Manufacturing Operation CD field attribute
    /// </summary>
    [PXDBString(OperationFieldLength, IsUnicode = true, InputMask = "#####")]
    [PXUIField(DisplayName = "Operation ID")]
    public class OperationCDFieldAttribute : PXEntityAttribute, IPXFieldUpdatingSubscriber
    {
        /// <summary>
        /// Database field size
        /// </summary>
        public const int OperationFieldLength = 10;

        /// <summary>
        /// Operations are masked to 5 numbers "#####"
        /// </summary>
        internal const int OperationMaskLength = 5;

        public void FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Convert.ToString(e.NewValue)))
            {
                return;
            }
            // Prevent users from entering leading spaces...
            e.NewValue = Convert.ToString(e.NewValue).TrimStart();
        }
    }
}

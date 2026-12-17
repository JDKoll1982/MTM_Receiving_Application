namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The bar code symbologies the printer can draw.
/// </summary>
/// <remarks>
/// The label files store the symbology as an index inside a barcode record the parser does not
/// decode, so each label declares one explicitly. It must match the symbology the scanners expect;
/// Code 128 is the receiving label's default because its values are alphanumeric.
/// </remarks>
public enum Enum_LabelBarcodeSymbology
{
    /// <summary>Code 128, subset B: every printable ASCII character.</summary>
    Code128,

    /// <summary>Code 39: upper-case letters, digits and the standard punctuation set.</summary>
    Code39,
}

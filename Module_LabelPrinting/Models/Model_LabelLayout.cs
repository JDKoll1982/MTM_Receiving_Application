using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One label, ready to draw: the sheet it prints on and every control on it.
/// </summary>
/// <param name="Name">The label's name, used for the print job's title.</param>
/// <param name="Page">The sheet the label prints on.</param>
/// <param name="Elements">The controls, in the order they should be drawn.</param>
public sealed record Model_LabelLayout(
    string Name,
    Model_LabelPage Page,
    IReadOnlyList<Model_LabelElement> Elements
);

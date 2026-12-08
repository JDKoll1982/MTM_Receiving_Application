using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// How a label is placed inside the area a printer can actually mark: a scale that fits it there,
/// and the offset that centres it.
/// </summary>
/// <param name="Scale">The factor the label is drawn at; never above 1, so a label is not enlarged.</param>
/// <param name="OffsetXMillimeters">Where the scaled label starts, from the printable area's left edge.</param>
/// <param name="OffsetYMillimeters">Where the scaled label starts, from the printable area's top edge.</param>
public readonly record struct Model_LabelFit(
    float Scale,
    float OffsetXMillimeters,
    float OffsetYMillimeters
);

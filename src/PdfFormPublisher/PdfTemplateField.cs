namespace PdfFormPublisher;

/// <summary>
/// Describes one named field in a PDF template.
/// </summary>
public sealed class PdfTemplateField
{
    internal PdfTemplateField(string name, PdfTemplateFieldType fieldType, IReadOnlyList<string> exportValues)
    {
        Name = name;
        FieldType = fieldType;
        ExportValues = exportValues;
    }

    /// <summary>
    /// The fully qualified, case-sensitive field name, including any parent names.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The kind of control defined by the template.
    /// </summary>
    public PdfTemplateFieldType FieldType { get; }

    /// <summary>
    /// The export values for choices, checked boxes, or selected radio buttons.
    /// Empty when the template supplies no such values.
    /// </summary>
    public IReadOnlyList<string> ExportValues { get; }
}

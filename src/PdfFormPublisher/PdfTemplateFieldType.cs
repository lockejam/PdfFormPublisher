namespace PdfFormPublisher;

/// <summary>
/// The kind of AcroForm field found in a PDF template.
/// </summary>
public enum PdfTemplateFieldType
{
    /// <summary>The field type is missing or unrecognized.</summary>
    Unknown,

    /// <summary>A text input.</summary>
    Text,

    /// <summary>A checkbox.</summary>
    Checkbox,

    /// <summary>A group of radio buttons.</summary>
    RadioButton,

    /// <summary>A drop-down choice field.</summary>
    ComboBox,

    /// <summary>A list of choices.</summary>
    ListBox,

    /// <summary>A button that triggers an action.</summary>
    PushButton,

    /// <summary>A digital signature field.</summary>
    Signature
}

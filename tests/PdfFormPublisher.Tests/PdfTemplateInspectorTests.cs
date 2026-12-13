namespace PdfFormPublisher.Tests;

public sealed class PdfTemplateInspectorTests
{
    [Fact]
    public void Inspect_reads_exact_field_names_and_types_without_changing_the_file()
    {
        var path = TestPdfTemplates.CreateSimpleTemplate();
        var original = File.ReadAllBytes(path);

        var fields = PdfTemplateInspector.Inspect(path);

        Assert.Equal(original, File.ReadAllBytes(path));
        Assert.Equal(["Choice", "Date", "RENAMED", "Title"], fields.Keys.Order(StringComparer.Ordinal));
        Assert.False(fields.ContainsKey("renamed"));
        Assert.Equal("RENAMED", fields["RENAMED"].Name);
        Assert.Equal(PdfTemplateFieldType.Text, fields["Title"].FieldType);
        Assert.Empty(fields["Title"].ExportValues);
        Assert.Equal(PdfTemplateFieldType.ComboBox, fields["Choice"].FieldType);
        Assert.Equal(["Red", "Blue", "Green"], fields["Choice"].ExportValues);
    }

    [Fact]
    public void Inspect_reads_from_the_current_position_and_leaves_the_stream_open()
    {
        var template = File.ReadAllBytes(TestPdfTemplates.CreateCheckboxTemplate());
        using (var stream = new MemoryStream())
        {
            stream.Write(new byte[2048]);
            stream.Write(template);
            stream.Position = 2048;

            var fields = PdfTemplateInspector.Inspect(stream);

            Assert.True(stream.CanRead);
            Assert.Equal(stream.Length, stream.Position);
            Assert.Equal(PdfTemplateFieldType.Checkbox, fields["CustomChecked"].FieldType);
            Assert.Equal(["On"], fields["CustomChecked"].ExportValues);
            Assert.Equal(["Yes"], fields["DefaultUnchecked"].ExportValues);
        }
    }

    [Fact]
    public void Inspect_returns_qualified_names_and_export_values_after_the_stream_is_closed()
    {
        IReadOnlyDictionary<string, PdfTemplateField> fields;
        using (var stream = new MemoryStream(TestPdfTemplates.CreateInspectionTemplate(), writable: false))
        {
            fields = PdfTemplateInspector.Inspect(stream);
        }

        Assert.False(fields.ContainsKey("Request"));
        Assert.Equal("Request.Id", fields["Request.Id"].Name);
        Assert.Equal(PdfTemplateFieldType.Text, fields["Request.Id"].FieldType);
        Assert.Equal(PdfTemplateFieldType.ListBox, fields["Department"].FieldType);
        Assert.Equal(["ENG", "OPS"], fields["Department"].ExportValues);
        Assert.Equal(PdfTemplateFieldType.RadioButton, fields["Delivery"].FieldType);
        Assert.Equal(["Pickup", "Ship"], fields["Delivery"].ExportValues.Order(StringComparer.Ordinal));
        Assert.Equal(PdfTemplateFieldType.PushButton, fields["Submit"].FieldType);
        Assert.Empty(fields["Submit"].ExportValues);
        Assert.Equal(PdfTemplateFieldType.Signature, fields["Approval"].FieldType);
        Assert.Empty(fields["Approval"].ExportValues);
    }

    [Fact]
    public void Inspect_preserves_indexed_names_for_template_comparisons()
    {
        var first = TestPdfTemplates.CreateTabularTemplate("first", rowCount: 1, includeInitialFields: true);
        var continuation = TestPdfTemplates.CreateTabularTemplate("next", rowCount: 2, includeInitialFields: false);

        var firstFields = PdfTemplateInspector.Inspect(first);
        var continuationFields = PdfTemplateInspector.Inspect(continuation);

        Assert.Equal(["Title"], firstFields.Keys.Except(continuationFields.Keys));
        Assert.True(firstFields.ContainsKey("Cost.0"));
        Assert.True(continuationFields.ContainsKey("Cost.1"));
    }

    [Fact]
    public void Inspect_reports_invalid_paths_and_streams()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        Assert.Throws<ArgumentException>(() => PdfTemplateInspector.Inspect(" "));
        Assert.Throws<FileNotFoundException>(() => PdfTemplateInspector.Inspect(missingPath));
        Assert.Throws<ArgumentNullException>(() => PdfTemplateInspector.Inspect((Stream)null!));

        var closedStream = new MemoryStream();
        closedStream.Dispose();
        Assert.Throws<ArgumentException>(() => PdfTemplateInspector.Inspect(closedStream));
    }

    [Fact]
    public void Inspect_reports_a_pdf_without_an_acroform()
    {
        using (var stream = new MemoryStream(TestPdfTemplates.CreateFlatPdf()))
        {
            var exception = Assert.Throws<InvalidOperationException>(() => PdfTemplateInspector.Inspect(stream));

            Assert.Contains("does not contain an AcroForm", exception.Message);
            Assert.True(stream.CanRead);
        }
    }
}

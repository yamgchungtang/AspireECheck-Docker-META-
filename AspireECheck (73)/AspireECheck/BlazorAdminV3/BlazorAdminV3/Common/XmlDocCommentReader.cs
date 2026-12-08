using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

public class XmlDocCommentReader
{
    private readonly XDocument _xmlDoc;
    private readonly ConcurrentDictionary<string, XmlMemberComments> _cache = new();

    public XmlDocCommentReader(string xmlDocumentationFilePath)
    {
        if (!File.Exists(xmlDocumentationFilePath))
        {
            throw new FileNotFoundException("XML documentation file not found.", xmlDocumentationFilePath);
        }

        _xmlDoc = XDocument.Load(xmlDocumentationFilePath);
    }

    private XmlMemberComments GetComments(string memberName)
    {
        return _cache.GetOrAdd(memberName, key =>
        {
            var memberElement = _xmlDoc.Descendants("member")
                .FirstOrDefault(m => m.Attribute("name")?.Value == key);

            return new XmlMemberComments
            {
                Summary = memberElement?.Element("summary")?.Value.Trim(),
                Remarks = memberElement?.Element("remarks")?.Value.Trim(),
                Example = memberElement?.Element("example")?.Value.Trim(),
                Returns = memberElement?.Element("returns")?.Value.Trim()
            };
        });
    }

    public XmlMemberComments GetClassComments(Type type)
    {
        string memberName = $"T:{type.FullName}";
        return GetComments(memberName);
    }

    public XmlMemberComments GetPropertyComments(PropertyInfo property)
    {
        string memberName = $"P:{property.DeclaringType!.FullName}.{property.Name}";
        return GetComments(memberName);
    }

    public XmlMemberComments GetMethodComments(MethodInfo method)
    {
        string memberName = $"M:{method.DeclaringType!.FullName}.{method.Name}";
        return GetComments(memberName);
    }

    public XmlMemberComments GetFieldComments(FieldInfo field)
    {
        string memberName = $"F:{field.DeclaringType!.FullName}.{field.Name}";
        return GetComments(memberName);
    }
}

public class XmlMemberComments
{
    public string? Summary { get; set; }
    public string? Remarks { get; set; }
    public string? Example { get; set; }
    public string? Returns { get; set; }

    public override string ToString()
    {
        return $"Summary: {Summary}\nRemarks: {Remarks}\nExample: {Example}\nReturns: {Returns}";
    }
}

//var xmlPath = Path.Combine(AppContext.BaseDirectory, "YourAssemblyName.xml");
//var docReader = new XmlDocCommentReader(xmlPath);

//var (propertySummary, propertyRemarks) = docReader.GetPropertyComments(
//    typeof(__DispatchDtoQuery).GetProperty("Object")!);

//Console.WriteLine($"Summary: {propertySummary}");
//Console.WriteLine($"Remarks: {propertyRemarks}");


using System.IO;
using System.Xml.Linq;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz;

static class XHtmlConverter
{
    public static void ConvertToXHtml(List<Person> people, String outputFile)
    {
        XNamespace xhtml = "http://www.w3.org/1999/xhtml";
        var document = new XDocument(
            new XDocumentType("html", null, null, null),
            new XElement(
                xhtml + "html",
                new XElement(xhtml + "head", new XElement(xhtml + "title", "Converted XHTML")),
                new XElement(
                    xhtml + "body",
                    new XElement(xhtml + "h1", "Converted XHTML Document"),
                    new XElement(
                        xhtml + "table",
                        new XElement(
                            xhtml + "tr",
                            new XElement(xhtml + "th", "First Name"),
                            new XElement(xhtml + "th", "Last Name")
                        ),
                        from person in people
                        select new XElement(
                            xhtml + "tr",
                            new XElement(xhtml + "td", person.FirstName),
                            new XElement(xhtml + "td", person.LastName)
                        )
                    )
                )
            )
        );
        using (var fileWriter = new StreamWriter(outputFile))
        {
            document.Save(fileWriter);
        }
    }
}

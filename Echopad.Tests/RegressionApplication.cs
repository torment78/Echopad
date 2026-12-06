using System.Windows;
using System.Windows.Markup;
using System.Xml.Linq;

// Reuse the real WPF resources without starting audio, opening user settings,
// registering startup or signaling the user's running EchoPad instance.
sealed class RegressionApplication : Application
{
    public void InitializeComponent()
    {
        using var source = typeof(RegressionApplication).Assembly.GetManifestResourceStream("EchoPad.TestApp.xaml")!;
        var document = XDocument.Load(source);
        XNamespace presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var resources = document.Root!.Element(presentation + "Application.Resources")!.Elements().Single();
        resources.SetAttributeValue(XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml");
        Resources = (ResourceDictionary)XamlReader.Parse(resources.ToString(), new ParserContext
        {
            BaseUri = new Uri("pack://application:,,,/Echopad.App;component/App.xaml")
        });
    }
}

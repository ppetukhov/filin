using System.Globalization;
using System.Resources;

namespace Filin.CodeFixes;

static class Localization
{
    static readonly ResourceManager ResourceManager = new("Filin.CodeFixes.Resources", typeof(Localization).Assembly);

    internal static string AddDeciderAttributeTitle
    {
        get
        {
#pragma warning disable RS1035
            var culture = CultureInfo.CurrentUICulture;
#pragma warning restore RS1035

            return ResourceManager.GetString("AddDeciderAttributeTitle", culture) ?? "Add [Decider] attribute";
        }
    }
}

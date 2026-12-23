using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace TwoBAble.Web.Infrastructure;

public sealed class OfficePageRouteConvention : IPageRouteModelConvention
{
    private static readonly HashSet<string> Sections = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admissions", "Students", "ClassGroups", "Staff", "Expenses",
        "Maintenance", "Meetings", "Reports", "Settings"
    };

    public void Apply(PageRouteModel model)
    {
        var section = model.ViewEnginePath.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (section is null || !Sections.Contains(section)) return;

        foreach (var selector in model.Selectors)
        {
            if (selector.AttributeRouteModel is { } route)
                route.Template = AttributeRouteModel.CombineTemplates("office", route.Template);
        }
    }
}

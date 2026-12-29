using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Data;

public static partial class SnakeCaseNaming
{
    public static void UseSnakeCaseColumns(this ModelBuilder model)
    {
        var properties = model.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties());

        foreach (var property in properties)
        {
            property.SetColumnName(ToSnakeCase(property.Name));
        }
    }

    private static string ToSnakeCase(string name) => InnerCapitals().Replace(name, "_$1").ToLowerInvariant();

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex InnerCapitals();
}

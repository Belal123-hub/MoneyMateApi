// Create a new file: Api/Swagger/EnumSchemaFilter.cs
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;

namespace MoneyMateApi.Swagger
{
    public class EnumSchemaFilter : ISchemaFilter
    {
        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            if (context.Type.IsEnum)
            {
                schema.Type = "string";
                schema.Enum.Clear();

                foreach (var enumName in Enum.GetNames(context.Type))
                {
                    var member = context.Type.GetMember(enumName).First();
                    var jsonPropertyName = member.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name;
                    var enumValue = jsonPropertyName ?? enumName.ToLowerInvariant();

                    schema.Enum.Add(new OpenApiString(enumValue));
                }
            }
        }
    }
}
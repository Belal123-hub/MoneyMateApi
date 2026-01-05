using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace MoneyMateApi.Swagger
{
    /// <summary>
    /// Operation filter for handling file uploads in Swagger
    /// </summary>
    public class FileUploadOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var fileParameters = context.MethodInfo.GetParameters()
                .Where(p => p.ParameterType == typeof(IFormFile))
                .ToList();

            if (fileParameters.Any())
            {
                operation.RequestBody = new OpenApiRequestBody
                {
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["multipart/form-data"] = new OpenApiMediaType
                        {
                            Schema = new OpenApiSchema
                            {
                                Type = "object",
                                Properties = new Dictionary<string, OpenApiSchema>(),
                                Required = new HashSet<string>()
                            }
                        }
                    }
                };

                foreach (var param in fileParameters)
                {
                    // Get the parameter name from the FromForm attribute, or use parameter name
                    var fromFormAttr = param.GetCustomAttribute<FromFormAttribute>();
                    var paramName = fromFormAttr?.Name ?? param.Name ?? "file";

                    operation.RequestBody.Content["multipart/form-data"].Schema.Properties[paramName] = new OpenApiSchema
                    {
                        Type = "string",
                        Format = "binary",
                        Description = "File to upload"
                    };

                    operation.RequestBody.Content["multipart/form-data"].Schema.Required.Add(paramName);
                }
            }
        }
    }
}


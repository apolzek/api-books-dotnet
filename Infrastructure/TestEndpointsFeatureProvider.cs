using System.Reflection;
using BooksApi.Controllers;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace BooksApi.Infrastructure;

/// <summary>Registers <see cref="TestController"/> only when <c>BooksApi:EnableTestEndpoints</c> is true.</summary>
public class TestEndpointsFeatureProvider(bool enabled) : ControllerFeatureProvider
{
    protected override bool IsController(TypeInfo typeInfo) =>
        base.IsController(typeInfo) && (enabled || typeInfo.AsType() != typeof(TestController));
}

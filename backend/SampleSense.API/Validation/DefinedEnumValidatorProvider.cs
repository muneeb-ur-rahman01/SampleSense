using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SampleSense.API.Validation;

/// <summary>
/// Rejects enum values that are not defined (e.g. <c>?status=99</c>). Model binding would otherwise accept any
/// integer for an enum parameter or property.
/// </summary>
public sealed class DefinedEnumValidatorProvider : IModelValidatorProvider
{
    public void CreateValidators(ModelValidatorProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.ModelMetadata.ModelType) ?? context.ModelMetadata.ModelType;
        if (type.IsEnum)
        {
            context.Results.Add(new ValidatorItem { Validator = new DefinedEnumValidator(type), IsReusable = true });
        }
    }

    private sealed class DefinedEnumValidator(Type enumType) : IModelValidator
    {
        public IEnumerable<ModelValidationResult> Validate(ModelValidationContext context) =>
            context.Model is null || Enum.IsDefined(enumType, context.Model)
                ? []
                : [new ModelValidationResult(string.Empty, $"'{context.Model}' is not a valid {enumType.Name}.")];
    }
}

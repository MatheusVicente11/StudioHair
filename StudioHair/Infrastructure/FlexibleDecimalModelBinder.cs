using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StudioHair.Infrastructure;

/// <summary>
/// Model binder para decimal que aceita tanto "65.50" (campo numérico do navegador)
/// quanto "65,50" / "1.234,56" (digitação em pt-BR), evitando erros de cultura em valores monetários.
/// </summary>
public sealed class FlexibleDecimalModelBinder : IModelBinder
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var raw = valueResult.FirstValue?.Replace("R$", string.Empty).Replace(" ", string.Empty).Replace(" ", string.Empty).Trim();
        var displayName = bindingContext.ModelMetadata.GetDisplayName();

        if (string.IsNullOrEmpty(raw))
        {
            if (bindingContext.ModelMetadata.IsReferenceOrNullableType)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"Informe um valor para {displayName}.");
            }

            return Task.CompletedTask;
        }

        var culture = raw.Contains(',') ? PtBr : CultureInfo.InvariantCulture;
        if (decimal.TryParse(raw, NumberStyles.Number, culture, out var value))
        {
            bindingContext.Result = ModelBindingResult.Success(value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"O valor '{valueResult.FirstValue}' não é um número válido para {displayName}.");
        }

        return Task.CompletedTask;
    }
}

public sealed class FlexibleDecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type == typeof(decimal) ? new FlexibleDecimalModelBinder() : null;
    }
}

using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetKlinik.Infrastructure;

/// <summary>Türkçe virgül (,) ve HTML5 nokta (.) ondalık ayracı girişlerini birlikte kabul eder.</summary>
public class FlexibleDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
            return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);
        var raw = valueResult.FirstValue?.Trim();

        if (string.IsNullOrEmpty(raw))
            return Task.CompletedTask;

        // Yalnızca virgül içeriyorsa noktaya çevir (örn. "350,50" -> "350.50")
        var normalized = raw.Contains(',') && !raw.Contains('.')
            ? raw.Replace(',', '.')
            : raw;

        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                "Geçerli bir sayısal ücret değeri giriniz.");
        }

        return Task.CompletedTask;
    }
}

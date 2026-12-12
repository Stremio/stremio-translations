using System;

using Tizen.NUI.Xaml;

namespace Stremio.Translations
{
    [AcceptEmptyServiceProvider]
    public class TranslateExtension : IMarkupExtension<string>
    {
        public string Key { get; set; }

        public string ProvideValue(IServiceProvider serviceProvider) => Translator.Get(Key);

        object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
    }
}

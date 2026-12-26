using Microsoft.AspNetCore.Razor.TagHelpers;

namespace GymYanten.Servicios;

/// <summary>&lt;icono nombre="search" /&gt; dibuja un icono de img/iconos.svg. Es decorativo: el texto siempre va al lado.</summary>
[HtmlTargetElement("icono", TagStructure = TagStructure.WithoutEndTag)]
public class IconoTagHelper : TagHelper
{
    public string Nombre { get; set; } = "";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "icono");
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Content.SetHtmlContent($"<use href=\"/img/iconos.svg#{Nombre}\"/>");
    }
}

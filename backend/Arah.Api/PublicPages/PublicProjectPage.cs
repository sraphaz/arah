using System.Net;
using System.Text;
using Arah.Application.Services;
using Arah.Domain.Projects;

namespace Arah.Api.PublicPages;

/// <summary>
/// HTML da página pública de um projeto. Tudo o que vem de pessoas passa por <see cref="E"/>; a página
/// não tem script. As cores são as do app (arah_tokens.g.dart).
/// </summary>
public static class PublicProjectPage
{
    public const string ContentSecurityPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; img-src 'self' https:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    private const int DescriptionLength = 160;

    private const string Style = """
        :root{color-scheme:dark}*{box-sizing:border-box}
        body{margin:0;background:#0b0c0a;color:#f2f4ee;font:16px/1.55 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
        main{max-width:640px;margin:0 auto;padding:20px 20px 48px}
        .brand{color:#a6d6b9;font-weight:600;margin:0 0 16px}
        .cover{width:100%;max-height:360px;object-fit:cover;border-radius:16px;display:block;margin-bottom:20px}
        .meta{color:#a6ac9e;margin:0 0 4px}
        h1{font-size:28px;line-height:1.2;margin:0 0 12px;overflow-wrap:anywhere}
        h2{font-size:18px;margin:28px 0 10px}
        .goal{white-space:pre-line;overflow-wrap:anywhere;margin:0}
        ul{list-style:none;margin:0;padding:0}
        li{background:#191b17;border-radius:14px;padding:12px 14px;margin-bottom:8px;overflow-wrap:anywhere}
        li small{display:block;color:#a6ac9e;font-size:14px}
        progress{width:100%;height:8px;accent-color:#81c784;margin-top:8px}
        .go{display:block;background:#81c784;color:#0c1b10;text-align:center;text-decoration:none;font-weight:600;border-radius:14px;padding:14px;margin-top:28px}
        .note{color:#a6ac9e;font-size:14px;text-align:center;margin:10px 0 0}
        """;

    public static string Render(ProjectPublicView project, string? territoryName, string? coverUrl)
    {
        var place = string.IsNullOrWhiteSpace(territoryName) ? null : territoryName.Trim();
        var body = new StringBuilder();
        if (IsWebImage(coverUrl))
            body.Append($"<img class=\"cover\" src=\"{E(coverUrl!)}\" alt=\"\">");
        body.Append($"<p class=\"meta\">{E(string.Join(" · ", new[] { place, StatusLabel(project.Status) }.Where(x => x is not null)))}</p>");
        body.Append($"<h1>{E(project.Title)}</h1><p class=\"goal\">{E(project.Goal)}</p>");

        var missing = project.IsOpen ? project.Needs.Where(n => n.Committed < n.Need.Requested).ToList() : new List<ProjectNeedView>();
        if (missing.Count > 0)
        {
            body.Append("<h2>O que falta</h2><ul>");
            foreach (var need in missing)
            {
                body.Append($"<li>{E(need.Need.Title)}<small>{need.Committed} de {need.Need.Requested} {E(need.Need.Unit)}</small>")
                    .Append($"<progress max=\"{need.Need.Requested}\" value=\"{need.Committed}\"></progress></li>");
            }

            body.Append("</ul>");
        }

        if (project.Steps.Count > 0)
        {
            body.Append("<h2>Etapas</h2><ul>");
            foreach (var step in project.Steps)
                body.Append($"<li>{E(step.Title)}<small>{StepLabel(step.Status)}</small></li>");
            body.Append("</ul>");
        }

        var join = $"/join?territoryId={project.TerritoryId}&to={Uri.EscapeDataString($"/projects/{project.Id}")}";
        body.Append($"<a class=\"go\" href=\"{E(join)}\">{(project.IsOpen ? "Participar no Arah" : "Ver no Arah")}</a>")
            .Append("<p class=\"note\">Arah é o app do território: você cria a conta e acompanha o que os vizinhos estão fazendo.</p>");

        var title = place is null ? project.Title : $"{project.Title} · {place}";
        return Document(title, Shorten(project.Goal), IsWebImage(coverUrl) ? coverUrl : null, body.ToString());
    }

    public static string NotFound() => Document(
        "Projeto não encontrado",
        "Este link não abre mais.",
        null,
        "<h1>Este link não abre mais</h1><p class=\"goal\">O projeto pode ter deixado de ser público. Quem é do território continua vendo no app.</p><a class=\"go\" href=\"/\">Abrir o Arah</a>");

    private static string Document(string title, string description, string? image, string body)
    {
        var head = new StringBuilder()
            .Append("<!doctype html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\">")
            .Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">")
            .Append($"<title>{E(title)}</title><meta name=\"description\" content=\"{E(description)}\">")
            .Append("<meta name=\"robots\" content=\"noindex\"><meta property=\"og:type\" content=\"website\">")
            .Append($"<meta property=\"og:site_name\" content=\"Arah\"><meta property=\"og:title\" content=\"{E(title)}\">")
            .Append($"<meta property=\"og:description\" content=\"{E(description)}\">");
        if (image is not null)
            head.Append($"<meta property=\"og:image\" content=\"{E(image)}\">");
        return head.Append("<style>").Append(Style).Append("</style></head><body><main><p class=\"brand\">Arah</p>")
            .Append(body).Append("</main></body></html>").ToString();
    }

    private static string E(string text) => WebUtility.HtmlEncode(text);

    private static bool IsWebImage(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static string Shorten(string text)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= DescriptionLength ? line : line[..(DescriptionLength - 1)].TrimEnd() + "…";
    }

    private static string StatusLabel(ProjectStatus status) => status switch
    {
        ProjectStatus.Forming => "Em formação",
        ProjectStatus.Active => "Em andamento",
        ProjectStatus.Completed => "Concluído",
        _ => "Encerrado"
    };

    private static string StepLabel(ProjectStepStatus status) => status switch
    {
        ProjectStepStatus.Done => "Feita",
        ProjectStepStatus.Now => "Agora",
        _ => "Depois"
    };
}

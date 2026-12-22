using System.Net;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
var dataFile = Path.Combine(dataDir, "messages.json");
var fileLock = new object();

Directory.CreateDirectory(dataDir);

List<GuestMessage> LoadMessages()
{
    lock (fileLock)
    {
        if (!File.Exists(dataFile))
            return new List<GuestMessage>();

        var json = File.ReadAllText(dataFile);
        return JsonSerializer.Deserialize<List<GuestMessage>>(json) ?? new List<GuestMessage>();
    }
}

void SaveMessages(List<GuestMessage> messages)
{
    lock (fileLock)
    {
        Directory.CreateDirectory(dataDir);
        var json = JsonSerializer.Serialize(messages, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(dataFile, json);
    }
}

app.MapGet("/", () =>
{
    var messages = LoadMessages();
    var sb = new StringBuilder();

    sb.Append("""
        <!DOCTYPE html>
        <html lang="ru">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1" />
            <title>Гостевая книга</title>
            <style>
                body { font-family: system-ui, -apple-system, sans-serif; max-width: 680px; margin: 40px auto; padding: 0 16px; background: #f5f7fa; color: #222; }
                h1 { margin-bottom: 8px; }
                .card { background: #fff; padding: 20px; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); margin-bottom: 20px; }
                label { display: block; font-weight: 600; margin-bottom: 6px; }
                input, textarea { width: 100%; box-sizing: border-box; padding: 10px; margin-bottom: 12px; border: 1px solid #d0d7de; border-radius: 6px; font-size: 14px; }
                button { background: #2563eb; color: #fff; border: none; padding: 10px 18px; border-radius: 6px; font-size: 14px; cursor: pointer; }
                button:hover { background: #1d4ed8; }
                .msg { border-bottom: 1px solid #eee; padding: 12px 0; }
                .msg:last-child { border-bottom: none; }
                .meta { font-size: 12px; color: #666; margin-bottom: 4px; }
                .meta strong { color: #111; font-size: 14px; }
                .empty { color: #777; font-style: italic; }
            </style>
        </head>
        <body>
            <h1>Гостевая книга</h1>
            <div class="card">
                <form method="post" action="/add">
                    <label for="author">Имя</label>
                    <input id="author" name="author" type="text" placeholder="Ваше имя" required maxlength="100" />
                    <label for="text">Сообщение</label>
                    <textarea id="text" name="text" rows="3" placeholder="Напишите что-нибудь..." required maxlength="1000"></textarea>
                    <button type="submit">Отправить</button>
                </form>
            </div>
            <div class="card">
                <h2>Сообщения (
        """);

    sb.Append(messages.Count);
    sb.Append(")</h2>");

    if (messages.Count == 0)
    {
        sb.Append("<p class=\"empty\">Пока сообщений нет. Будьте первым!</p>");
    }
    else
    {
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            var m = messages[i];
            sb.Append("<div class=\"msg\">");
            sb.Append("<div class=\"meta\"><strong>");
            sb.Append(WebUtility.HtmlEncode(m.Author));
            sb.Append("</strong> &middot; ");
            sb.Append(WebUtility.HtmlEncode(m.CreatedAt));
            sb.Append("</div><div>");
            sb.Append(WebUtility.HtmlEncode(m.Text).Replace("\n", "<br />"));
            sb.Append("</div></div>");
        }
    }

    sb.Append("""
            </div>
        </body>
        </html>
        """);

    return Results.Content(sb.ToString(), "text/html; charset=utf-8");
});

app.MapPost("/add", async (HttpContext ctx) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var author = form["author"].ToString().Trim();
    var text = form["text"].ToString().Trim();

    if (!string.IsNullOrEmpty(author) && !string.IsNullOrEmpty(text))
    {
        var messages = LoadMessages();
        messages.Add(new GuestMessage(
            Author: author,
            Text: text,
            CreatedAt: DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss")
        ));
        SaveMessages(messages);
    }

    return Results.Redirect("/");
});

app.Run();

record GuestMessage(string Author, string Text, string CreatedAt);

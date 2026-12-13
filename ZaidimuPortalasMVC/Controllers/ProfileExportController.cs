using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Text;
using System.Net;
using System.Net.Sockets;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class ProfileExportController(PortalDb db) : Controller
{
    private static readonly string[] Palette =
    {
        "#32021F",
        "#77A0A9",
        "#6C596E",
        "#6F7D8C",
        "#4B2E39",
        "#B9A5A9"
    };

    private class FriendRow
    {
        public string Username { get; set; } = "";
        public string FirstName { get; set; } = "";
        public DateTime Since { get; set; }
    }

    private record ChartRow(string Name, long Value);

    public async Task<IActionResult> Index()
    {
        try
        {
            var account = db.One<User>(
                PortalDb.UserSql +
                " WHERE id_Naudotojas=@id",
                new { id = User.AccountId() });

            if (account == null)
                return Challenge();

            var entries = db.Entries(account.Id);

            var games = db.Games()
                .Where(g => entries.Any(e => e.GameId == g.Id))
                .OrderBy(
                    g => g.Pavadinimas,
                    StringComparer.Create(
                        new CultureInfo("lt-LT"), true))
                .ToList();

            var reviews = db.Query<Review>(
                PortalDb.ReviewSql +
                @" WHERE a.fk_Naudotojasid_Naudotojas=@uid
                   AND a.busena='aktyvus'
                   ORDER BY a.paskelbimoData DESC",
                new { uid = account.Id });

            var friends = db.Query<FriendRow>(
                @"SELECT
                    u.slapyvardis Username,
                    u.vardas FirstName,
                    d.sukurimoData Since
                  FROM Draugystes d
                  JOIN Naudotojai u
                    ON u.id_Naudotojas=CASE
                        WHEN d.fk_Naudotojasid_Naudotojas=@uid
                        THEN d.fk_Naudotojasid_Naudotojas1
                        ELSE d.fk_Naudotojasid_Naudotojas
                    END
                  WHERE d.fk_Naudotojasid_Naudotojas=@uid
                  OR d.fk_Naudotojasid_Naudotojas1=@uid
                  ORDER BY u.slapyvardis",
                new { uid = account.Id });

            var avatar = await LoadAvatar(account.AvatarUrl);

            var totalTime = entries.Sum(
                e => (long)Math.Max(0, e.PlayTime));

            var completed = entries.Count(
                e => e.StatusText == "pabaigtas");

            var genres = games
                .SelectMany(g => g.Zanrai
                    .Where(z =>
                        !string.IsNullOrWhiteSpace(z) &&
                        z != "-")
                    .Distinct())
                .GroupBy(z => z)
                .Select(g => new ChartRow(
                    g.Key, g.Count()))
                .OrderByDescending(g => g.Value)
                .ToList();

            var timeData = games
                .Select(g => new ChartRow(
                    g.Pavadinimas,
                    entries
                        .Where(e => e.GameId == g.Id)
                        .Sum(e => (long)Math.Max(0, e.PlayTime))))
                .Where(g => g.Value > 0)
                .OrderByDescending(g => g.Value)
                .ToList();

            if (timeData.Count > 6)
            {
                var other = timeData
                    .Skip(5)
                    .Sum(x => x.Value);

                timeData = timeData.Take(5).ToList();

                timeData.Add(new ChartRow(
                    "Kiti žaidimai", other));
            }

            QuestPDF.Settings.License =
                LicenseType.Community;

            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(32);

                    page.DefaultTextStyle(
                        x => x.FontSize(10)
                              .FontColor("#32021F"));

                    page.Header()
                        .Background("#32021F")
                        .Padding(18)
                        .Column(header =>
                        {
                            header.Item()
                                .Text("ŽAIDIMŲ PORTALAS")
                                .FontColor("#FFFFFF")
                                .FontSize(10);

                            header.Item()
                                .Text("Paskyros duomenų ataskaita")
                                .FontSize(21)
                                .Bold()
                                .FontColor("#FFFFFF");

                            header.Item()
                                .Text(
                                    $"Sugeneruota: {DateTime.Now:yyyy-MM-dd}")
                                .FontSize(9)
                                .FontColor("#D2C4CE");
                        });

                    page.Content()
                        .PaddingVertical(18)
                        .Column(col =>
                        {
                            col.Spacing(12);

                            // 01. Paskyros informacija

                            col.Item().Element(c =>
                                Section(c, "01. Paskyros informacija"));

                            col.Item().Row(row =>
                            {
                                row.ConstantItem(85)
                                    .Height(85)
                                    .Element(c =>
                                    {
                                        if (avatar != null)
                                        {
                                            c.Image(avatar)
                                                .FitArea();
                                        }
                                        else
                                        {
                                            c.Background("#6C596E")
                                                .AlignCenter()
                                                .AlignMiddle()
                                                .Text(
                                                    account.UserName.Length > 0
                                                        ? account.UserName[0]
                                                            .ToString()
                                                            .ToUpperInvariant()
                                                        : "?")
                                                .FontSize(32)
                                                .Bold()
                                                .FontColor("#FFFFFF");
                                        }
                                    });

                                row.RelativeItem()
                                    .PaddingLeft(16)
                                    .Column(info =>
                                    {
                                        info.Spacing(4);

                                        info.Item()
                                            .Text(account.UserName)
                                            .FontSize(20)
                                            .Bold();

                                        info.Item()
                                            .Text($"Vardas: {account.FirstName}");

                                        info.Item()
                                            .Text($"El. paštas: {account.Email}");

                                        info.Item()
                                            .Text(
                                                $"Registracijos data: " +
                                                $"{account.RegisteredAt:yyyy-MM-dd}");

                                        info.Item()
                                            .Text(
                                                account.IsPublic
                                                    ? "Matomumas: vieša paskyra"
                                                    : "Matomumas: privati paskyra");
                                    });
                            });

                            col.Item()
                                .Background("#F5F2F4")
                                .Padding(12)
                                .Column(description =>
                                {
                                    description.Item()
                                        .Text("Paskyros aprašymas")
                                        .Bold();

                                    description.Item()
                                        .Text(
                                            string.IsNullOrWhiteSpace(
                                                account.Description)
                                                ? "-"
                                                : account.Description);
                                });

                            // 02. Statistika

                            col.Item().Element(c =>
                                Section(c, "02. Žaidimų statistika"));

                            col.Item().Row(row =>
                            {
                                row.Spacing(8);

                                row.RelativeItem().Element(c =>
                                    Stat(c, "Žaidimai",
                                        games.Count.ToString()));

                                row.RelativeItem().Element(c =>
                                    Stat(c, "Žaidimo laikas",
                                        $"{totalTime} val."));

                                row.RelativeItem().Element(c =>
                                    Stat(c, "Pabaigti žaidimai",
                                        completed.ToString()));
                            });

                            col.Item()
                                .Text("Žaidimuose praleisto laiko pasiskirstymas")
                                .Bold();

                            if (timeData.Count == 0)
                            {
                                col.Item().Text(
                                    "Žaidimo laiko duomenų nėra.");
                            }
                            else
                            {
                                col.Item().Row(row =>
                                {
                                    row.ConstantItem(160)
                                        .Height(160)
                                        .Svg(Pie(timeData));

                                    row.RelativeItem()
                                        .PaddingLeft(15)
                                        .Column(legend =>
                                        {
                                            legend.Spacing(8);

                                            for (int i = 0;
                                                i < timeData.Count;
                                                i++)
                                            {
                                                var item = timeData[i];

                                                double percentage =
                                                    item.Value * 100.0 /
                                                    totalTime;

                                                legend.Item().Row(line =>
                                                {
                                                    line.ConstantItem(10)
                                                        .Height(10)
                                                        .Background(
                                                            Palette[i %
                                                            Palette.Length]);

                                                    line.RelativeItem()
                                                        .PaddingLeft(7)
                                                        .Text(
                                                            $"{item.Name}: " +
                                                            $"{item.Value} val. " +
                                                            $"({percentage:0.#} %)");
                                                });
                                            }
                                        });
                                });
                            }

                            col.Item()
                                .Text("Žaidimų pasiskirstymas pagal žanrus")
                                .Bold();

                            if (genres.Count == 0)
                            {
                                col.Item().Text(
                                    "Žanrų statistikos duomenų nėra.");
                            }
                            else
                            {
                                var max = genres.Max(g => g.Value);

                                foreach (var genre in genres)
                                {
                                    col.Item().Row(row =>
                                    {
                                        row.ConstantItem(105)
                                            .Text(genre.Name);

                                        row.RelativeItem()
                                            .AlignMiddle()
                                            .Height(12)
                                            .Background("#F5F2F4")
                                            .Row(bar =>
                                            {
                                                bar.RelativeItem(
                                                    (float)genre.Value)
                                                    .Background("#77A0A9");

                                                if (genre.Value < max)
                                                {
                                                    bar.RelativeItem(
                                                        (float)(max -
                                                        genre.Value));
                                                }
                                            });

                                        row.ConstantItem(30)
                                            .AlignRight()
                                            .Text(genre.Value.ToString());
                                    });
                                }
                            }

                            // 03. Asmeninis žaidimų sąrašas

                            col.Item().PageBreak();

                            col.Item().Element(c =>
                                Section(c,
                                    "03. Asmeninis žaidimų sąrašas"));

                            if (games.Count == 0)
                            {
                                col.Item().Text(
                                    "Asmeninis žaidimų sąrašas tuščias.");
                            }
                            else
                            {
                                col.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(3);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(2);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell().Element(HeaderCell)
                                            .Text("Žaidimas");

                                        header.Cell().Element(HeaderCell)
                                            .Text("Laikas");

                                        header.Cell().Element(HeaderCell)
                                            .Text("Būsena");
                                    });

                                    foreach (var game in games)
                                    {
                                        var entry = entries.First(
                                            e => e.GameId == game.Id);

                                        table.Cell().Element(Cell)
                                            .Text(game.Pavadinimas);

                                        table.Cell().Element(Cell)
                                            .Text($"{entry.PlayTime} val.");

                                        table.Cell().Element(Cell)
                                            .Text(entry.DisplayStatus);
                                    }
                                });
                            }

                            // 04. Atsiliepimai

                            col.Item().Element(c =>
                                Section(c, "04. Atsiliepimai"));

                            if (reviews.Count == 0)
                            {
                                col.Item().Text(
                                    "Paskelbtų atsiliepimų nėra.");
                            }
                            else
                            {
                                foreach (var review in reviews)
                                {
                                    col.Item()
                                        .Background("#F5F2F4")
                                        .Padding(12)
                                        .Column(block =>
                                        {
                                            block.Spacing(5);

                                            block.Item().Row(row =>
                                            {
                                                row.RelativeItem()
                                                    .Text(review.GameName)
                                                    .Bold();

                                                row.ConstantItem(45)
                                                    .AlignRight()
                                                    .Text(
                                                        $"{review.Rating}/10")
                                                    .Bold();
                                            });

                                            block.Item()
                                                .Text(review.Text);

                                            block.Item()
                                                .Text(
                                                    $"Paskelbta: " +
                                                    $"{review.CreatedAt:yyyy-MM-dd}")
                                                .FontSize(9)
                                                .FontColor("#6C596E");
                                        });
                                }
                            }

                            // 05. Draugų sąrašas

                            col.Item().Element(c =>
                                Section(c, "05. Draugų sąrašas"));

                            col.Item().Text(
                                $"Draugų skaičius: {friends.Count}");

                            if (friends.Count == 0)
                            {
                                col.Item().Text(
                                    "Draugų sąrašas tuščias.");
                            }
                            else
                            {
                                foreach (var friend in friends)
                                {
                                    col.Item()
                                        .BorderBottom(1)
                                        .BorderColor("#DED7DD")
                                        .PaddingVertical(7)
                                        .Row(row =>
                                        {
                                            row.RelativeItem()
                                                .Column(info =>
                                                {
                                                    info.Item()
                                                        .Text(friend.Username)
                                                        .Bold();

                                                    info.Item()
                                                        .Text(friend.FirstName)
                                                        .FontSize(9);
                                                });

                                            row.RelativeItem()
                                                .AlignRight()
                                                .Column(info =>
                                                {
                                                    info.Item()
                                                        .Text("Draugystės pradžia")
                                                        .FontSize(9);

                                                    info.Item()
                                                        .Text(
                                                            $"{friend.Since:yyyy-MM-dd}");
                                                });
                                        });
                                }
                            }
                        });

                    page.Footer()
                        .BorderTop(1)
                        .BorderColor("#DED7DD")
                        .PaddingTop(8)
                        .Row(row =>
                        {
                            row.RelativeItem()
                                .Text(
                                    $"Žaidimų portalas · {account.UserName}")
                                .FontSize(9)
                                .FontColor("#6C596E");

                            row.RelativeItem()
                                .AlignRight()
                                .Text(text =>
                                {
                                    text.CurrentPageNumber();
                                    text.Span(" / ");
                                    text.TotalPages();
                                });
                        });
                });
            }).GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                "paskyros_ataskaita.pdf");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"PDF eksporto klaida: {ex.Message}");

            TempData["Error"] =
                "Nepavyko eksportuoti paskyros duomenų į PDF.";

            return RedirectToAction("Index", "Profile");
        }
    }

    private static void Section(
        IContainer container, string title)
    {
        container
            .BorderBottom(1)
            .BorderColor("#DED7DD")
            .PaddingBottom(7)
            .Text(title)
            .FontSize(15)
            .Bold()
            .FontColor("#32021F");
    }

    private static void Stat(
        IContainer container,
        string label,
        string value)
    {
        container
            .Background("#F5F2F4")
            .Padding(12)
            .Column(col =>
            {
                col.Item().Text(label)
                    .FontSize(9)
                    .FontColor("#6C596E");

                col.Item().Text(value)
                    .FontSize(20)
                    .Bold();
            });
    }

    private static IContainer HeaderCell(IContainer c)
    {
        return c.Background("#32021F")
            .Padding(7)
            .DefaultTextStyle(x =>
                x.FontColor("#FFFFFF").Bold());
    }

    private static IContainer Cell(IContainer c)
    {
        return c.BorderBottom(1)
            .BorderColor("#DED7DD")
            .Padding(7);
    }

    private static string Pie(List<ChartRow> data)
    {
        var total = data.Sum(x => x.Value);

        double angle = -Math.PI / 2;

        var svg = new StringBuilder(
            "<svg xmlns='http://www.w3.org/2000/svg' " +
            "viewBox='0 0 160 160'>");

        string N(double n) =>
            n.ToString(
                "0.###",
                CultureInfo.InvariantCulture);

        for (int i = 0; i < data.Count; i++)
        {
            var next =
                angle + 2 * Math.PI * data[i].Value / total;

            var color = Palette[i % Palette.Length];

            if (data[i].Value == total)
            {
                svg.Append(
                    $"<circle cx='80' cy='80' r='75' fill='{color}'/>");
            }
            else
            {
                svg.Append(
                    $"<path fill='{color}' d='M 80 80 " +
                    $"L {N(80 + 75 * Math.Cos(angle))} " +
                    $"{N(80 + 75 * Math.Sin(angle))} " +
                    $"A 75 75 0 " +
                    $"{(next - angle > Math.PI ? 1 : 0)} 1 " +
                    $"{N(80 + 75 * Math.Cos(next))} " +
                    $"{N(80 + 75 * Math.Sin(next))} Z'/>");
            }

            angle = next;
        }

        svg.Append(
            "<circle cx='80' cy='80' r='32' fill='white'/>");

        return svg.Append("</svg>").ToString();
    }

    private static async Task<byte[]?> LoadAvatar(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != "https"
            || uri.Port != 443
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }

        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5));

            using var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,

                ConnectCallback = async (context, ct) =>
                {
                    var addresses =
                        await Dns.GetHostAddressesAsync(
                            context.DnsEndPoint.Host, ct);

                    foreach (var ip in addresses)
                    {
                        if (!PublicAddress(ip))
                            continue;

                        var socket = new Socket(
                            ip.AddressFamily,
                            SocketType.Stream,
                            ProtocolType.Tcp);

                        try
                        {
                            await socket.ConnectAsync(
                                new IPEndPoint(
                                    ip,
                                    context.DnsEndPoint.Port),
                                ct);

                            return new NetworkStream(
                                socket, ownsSocket: true);
                        }
                        catch
                        {
                            socket.Dispose();
                        }
                    }

                    throw new HttpRequestException(
                        "Nuotraukos adresas nepasiekiamas.");
                }
            };

            using var client = new HttpClient(handler);

            using var response = await client.GetAsync(
                uri,
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);

            if (!response.IsSuccessStatusCode)
                return null;

            var type =
                response.Content.Headers.ContentType?.MediaType;

            if (type != "image/jpeg" && type != "image/png")
                return null;

            const int maxSize = 2 * 1024 * 1024;

            if (response.Content.Headers.ContentLength > maxSize)
                return null;

            using var stream =
                await response.Content.ReadAsStreamAsync(
                    timeout.Token);

            using var memory = new MemoryStream();

            var buffer = new byte[8192];

            int read;

            while ((read = await stream.ReadAsync(
                buffer.AsMemory(),
                timeout.Token)) > 0)
            {
                if (memory.Length + read > maxSize)
                    return null;

                memory.Write(buffer, 0, read);
            }

            var bytes = memory.ToArray();

            // Patikrinama, ar biblioteka gali
            // nuskaityti nuotrauką.
            _ = QuestPDF.Infrastructure.Image.FromBinaryData(bytes);

            return bytes;
        }
        catch
        {
            return null;
        }
    }

    private static bool PublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address))
            return false;

        // Leidžiami tik vieši IPv4 adresai.
        if (address.AddressFamily != AddressFamily.InterNetwork)
            return false;

        var b = address.GetAddressBytes();

        return !(b[0] == 0 ||
                 b[0] == 10 ||
                 b[0] == 127 ||
                 b[0] >= 224 ||
                 (b[0] == 169 && b[1] == 254) ||
                 (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                 (b[0] == 192 && b[1] == 168) ||
                 (b[0] == 100 && b[1] >= 64 && b[1] <= 127) ||
                 (b[0] == 192 && b[1] == 0) ||
                 (b[0] == 198 && (b[1] == 18 || b[1] == 19)));
    }
}
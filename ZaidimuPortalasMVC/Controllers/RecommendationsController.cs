using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Text.Json;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class RecommendationsController(PortalDb db) : Controller
{
    public class Recommendation
    {
        public int GameId { get; set; }
        public List<string> SimilarGames { get; set; } = new();
        public List<string> CommonGenres { get; set; } = new();
        public List<string> CommonDevelopers { get; set; } = new();
        public List<string> CommonPublishers { get; set; } = new();
        public bool Standard { get; set; }
    }

    private static IEnumerable<string> Known(
        IEnumerable<string> names)
    {
        return names
            .Where(x => !string.IsNullOrWhiteSpace(x)
                        && x.Trim() != "-")
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static double StatusWeight(string? status)
    {
        return status switch
        {
            "pabaigtas" => 1.3,
            "zaidziamas" => 1.2,
            "pertrauka" => 0.7,
            "nebezaidziamas" => 0.2,
            _ => 1.0
        };
    }

    private static double Match(
        IEnumerable<string> names,
        Dictionary<string, double> values)
    {
        var keys = Known(names).ToArray();
        var max = values.Values.DefaultIfEmpty(0).Max();

        if (keys.Length == 0 || max <= 0)
            return 0;

        return keys.Average(
            x => values.GetValueOrDefault(x)) / max * 100;
    }

    private static double Similarity(
        IEnumerable<string> first,
        IEnumerable<string> second)
    {
        var a = Known(first)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var b = Known(second)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var union = a.Union(b, StringComparer.OrdinalIgnoreCase)
            .Count();

        if (union == 0)
            return 0;

        return a.Intersect(b, StringComparer.OrdinalIgnoreCase)
            .Count() / (double)union;
    }

    public static void Generate(
        PortalDb db,
        ISession session,
        int uid)
    {
        var games = db.Games();

        var entries = db.Entries(uid)
            .GroupBy(e => e.GameId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(e => e.Id).First());

        var owned = games
            .Where(g => entries.ContainsKey(g.Id))
            .ToList();

        var candidates = games
            .Where(g => !entries.ContainsKey(g.Id))
            .ToList();

        var genres = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        var developers = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        var publishers = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        var time = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        var ratings = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        var reviews = db.Query<Review>(
            PortalDb.ReviewSql +
            @" WHERE a.fk_Naudotojasid_Naudotojas=@uid
               AND a.busena='aktyvus'",
            new { uid })
            .GroupBy(r => r.GameId)
            .ToDictionary(
                g => g.Key,
                g => g.Average(r => r.Rating));

        void AddWeight(
            Dictionary<string, double> dictionary,
            IEnumerable<string> names,
            double value)
        {
            foreach (var name in Known(names))
            {
                dictionary[name] =
                    dictionary.GetValueOrDefault(name) + value;
            }
        }

        // Naudotojo pomėgių analizė.

        foreach (var game in owned)
        {
            var entry = entries[game.Id];
            var status = StatusWeight(entry.StatusText);

            AddWeight(genres, game.Zanrai, status);

            AddWeight(
                developers,
                game.KurejuPavadinimai,
                status);

            AddWeight(
                publishers,
                new[] { game.Leidejas },
                status);
        }

        // Žaidimuose praleisto laiko analizė.

        time = owned
            .Where(g => entries[g.Id].PlayTime > 0)
            .SelectMany(g => Known(g.Zanrai)
                .Select(z => new
                {
                    Genre = z,
                    Time = (double)entries[g.Id].PlayTime
                }))
            .GroupBy(
                x => x.Genre,
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Average(x => x.Time),
                StringComparer.OrdinalIgnoreCase);

        // Naudotojo įvertinimų analizė.

        ratings = games
            .Where(g => reviews.ContainsKey(g.Id))
            .SelectMany(g => Known(g.Zanrai)
                .Select(z => new
                {
                    Genre = z,
                    Rating = reviews[g.Id]
                }))
            .GroupBy(
                x => x.Genre,
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Average(x => x.Rating),
                StringComparer.OrdinalIgnoreCase);

        // Nenaudojamų kriterijų svoriai atmetami.

        var weight =
            (genres.Count > 0 ? 40 : 0) +
            (time.Count > 0 ? 25 : 0) +
            (developers.Count > 0 ? 15 : 0) +
            (publishers.Count > 0 ? 10 : 0) +
            (ratings.Count > 0 ? 10 : 0);

        // Galutinio rekomendacijos balo skaičiavimas.

        double Score(Game game)
        {
            var keys = Known(game.Zanrai).ToArray();

            var ratedGenres = keys
                .Where(z => ratings.ContainsKey(z))
                .ToArray();

            double ratingScore = ratedGenres.Length == 0
                ? 0
                : ratedGenres.Average(z => ratings[z]) * 10;

            if (weight == 0)
                return 0;

            return
                (
                    40 * Match(keys, genres) +
                    25 * Match(keys, time) +
                    15 * Match(
                        game.KurejuPavadinimai, developers) +
                    10 * Match(
                        new[] { game.Leidejas }, publishers) +
                    10 * ratingScore
                ) / weight;
        }

        // Dviejų žaidimų panašumo skaičiavimas.

        double GameSimilarity(Game candidate, Game previous)
        {
            var genreSimilarity = Similarity(
                candidate.Zanrai,
                previous.Zanrai);

            var developerSimilarity = Similarity(
                candidate.KurejuPavadinimai,
                previous.KurejuPavadinimai);

            var publisherSimilarity = Similarity(
                new[] { candidate.Leidejas },
                new[] { previous.Leidejas });

            return
                0.65 * genreSimilarity +
                0.25 * developerSimilarity +
                0.10 * publisherSimilarity;
        }

        var result = new List<Recommendation>();

        // Personalizuotos rekomendacijos.

        if (owned.Count > 0 && weight > 0)
        {
            var ranked = candidates
                .Select(g => new
                {
                    Game = g,
                    Score = Score(g)
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Game.Pavadinimas)
                .Take(20)
                .ToList();

            foreach (var item in ranked)
            {
                var game = item.Game;

                // Atrenkami daugiausia trys panašūs,
                // anksčiau žaisti žaidimai.

                var similar = owned
                    .Where(g =>
                        entries[g.Id].PlayTime > 0 ||
                        entries[g.Id].StatusText == "pabaigtas" ||
                        reviews.ContainsKey(g.Id))
                    .Select(g => new
                    {
                        Game = g,

                        Similarity = GameSimilarity(game, g),

                        Score = GameSimilarity(game, g)
                            * StatusWeight(entries[g.Id].StatusText)
                            * (1 + Math.Log(
                                1 + Math.Max(0, entries[g.Id].PlayTime)))
                    })
                    .Where(x => x.Similarity > 0)
                    .OrderByDescending(x => x.Score)
                    .ThenBy(x => x.Game.Pavadinimas)
                    .Take(3)
                    .Select(x => x.Game)
                    .ToList();

                result.Add(new Recommendation
                {
                    GameId = game.Id,

                    SimilarGames = similar
                        .Select(g => g.Pavadinimas)
                        .ToList(),

                    CommonGenres = Known(game.Zanrai)
                        .Where(z => genres.ContainsKey(z))
                        .ToList(),

                    CommonDevelopers =
                        Known(game.KurejuPavadinimai)
                            .Where(d => developers.ContainsKey(d))
                            .ToList(),

                    CommonPublishers =
                        Known(new[] { game.Leidejas })
                            .Where(p => publishers.ContainsKey(p))
                            .ToList(),

                    Standard = false
                });
            }
        }

        // Standartinės rekomendacijos,
        // jeigu nėra pakankamai asmeninių duomenų.

        if (result.Count == 0)
        {
            var popularity = db.Query<GamePopularity>(
                @"SELECT
                    fk_Zaidimasid_Zaidimas GameId,
                    COUNT(DISTINCT fk_Naudotojasid_Naudotojas) Popularity
                  FROM AsmeninioSarasoIrasai
                  GROUP BY fk_Zaidimasid_Zaidimas")
                .ToDictionary(x => x.GameId, x => x.Popularity);

            result = candidates
                .OrderByDescending(g =>
                    popularity.GetValueOrDefault(g.Id))
                .ThenBy(g => g.Pavadinimas)
                .Take(20)
                .Select(g => new Recommendation
                {
                    GameId = g.Id,
                    Standard = true
                })
                .ToList();
        }

        // Rekomendacijų išsaugojimas sesijoje.

        session.SetString(
            $"recommendations:{uid}",
            JsonSerializer.Serialize(result));
    }

    private sealed class GamePopularity
    {
        public int GameId { get; set; }
        public int Popularity { get; set; }
    }

    public IActionResult Index()
    {
        var uid = User.AccountId();
        var key = $"recommendations:{uid}";

        var saved = HttpContext.Session.GetString(key);

        if (saved == null)
        {
            Generate(db, HttpContext.Session, uid);
            saved = HttpContext.Session.GetString(key);
        }

        var recommendations =
            JsonSerializer.Deserialize<List<Recommendation>>(
                saved ?? "[]") ?? new();

        var games = db.Games().ToDictionary(g => g.Id);

        var owned = db.Entries(uid)
            .Select(e => e.GameId)
            .ToHashSet();

        recommendations = recommendations
            .Where(r =>
                games.ContainsKey(r.GameId) &&
                !owned.Contains(r.GameId))
            .ToList();

        ViewBag.Recommendations = recommendations;

        return View("~/Views/Games/Recommendations.cshtml",
            recommendations
                .Select(r => games[r.GameId])
                .ToList());
    }
}
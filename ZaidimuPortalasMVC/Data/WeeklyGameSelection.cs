using Dapper;
using ZaidimuPortalasMVC.Models;

namespace ZaidimuPortalasMVC.Data;

public class WeeklyGameSelection(PortalDb db)
{
	private static readonly TimeZoneInfo Zone =
		TimeZoneInfo.FindSystemTimeZoneById(
			OperatingSystem.IsWindows()
				? "FLE Standard Time"
				: "Europe/Vilnius");

	public static DateTime LocalNow =>
		TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

	private static DateTime WeekStart(DateTime now)
		=> now.Date.AddDays(-(int)now.DayOfWeek);

	private static int Length(string name)
		=> name.Count(c => !char.IsWhiteSpace(c));

	private sealed class Candidate
	{
		public int Id { get; set; }
		public string Name { get; set; } = "";
		public int GenreCount { get; set; }
		public int PlatformCount { get; set; }
		public int Popularity { get; set; }
	}

	public WeeklyGame? Current()
	{
		var start = WeekStart(LocalNow);
		var end = start.AddDays(6);

		using var c = db.Open();

		// Neleidžiama keliems procesams vienu metu
		// sukurti kelių savaitinių žaidimų.

		if (c.QuerySingle<int>(
			"SELECT GET_LOCK('zaidimudb_weekly_selection',10)") != 1)
		{
			throw new InvalidOperationException(
				"Savaitinio žaidimo atranka užimta.");
		}

		try
		{
			using var tx = c.BeginTransaction();

			const string select =
				@"SELECT
                    id_SavaitinisZaidimas Id,
                    fk_Zaidimasid_Zaidimas GameId,
                    savaitesPradzia WeekStart,
                    savaitesPabaiga WeekEnd,
                    uzuomina Hint
                  FROM SavaitiniaiZaidimai";

			// Patikrinama, ar šiai savaitei
			// jau išrinktas žaidimas.

			var existing = c.QueryFirstOrDefault<WeeklyGame>(
				select +
				@" WHERE savaitesPradzia=@start
                   ORDER BY id_SavaitinisZaidimas
                   LIMIT 1",
				new { start }, tx);

			if (existing != null)
			{
				tx.Commit();
				return existing;
			}

			// 2. Išimami netinkami žaidimai.

			var games = c.Query<Candidate>(
				@"SELECT
                    z.id_Zaidimas Id,
                    z.pavadinimas Name,

                    (
                        SELECT COUNT(*)
                        FROM ZaidimoZanrai j
                        JOIN Zanrai n
                        ON n.id_Zanras=j.fk_Zanrasid_Zanras
                        WHERE j.fk_Zaidimasid_Zaidimas=z.id_Zaidimas
                        AND n.pavadinimas<>'-'
                    ) GenreCount,

                    (
                        SELECT COUNT(*)
                        FROM ZaidimoPlatformos j
                        JOIN Platformos p
                        ON p.id_Platforma=j.fk_Platformaid_Platforma
                        WHERE j.fk_Zaidimasid_Zaidimas=z.id_Zaidimas
                        AND p.pavadinimas<>'-'
                    ) PlatformCount,

                    (
                        SELECT COUNT(
                            DISTINCT a.fk_Naudotojasid_Naudotojas
                        )
                        FROM AsmeninioSarasoIrasai a
                        WHERE a.fk_Zaidimasid_Zaidimas=z.id_Zaidimas
                    ) Popularity

                  FROM Zaidimai z
                  ORDER BY z.id_Zaidimas",
				transaction: tx)

				.Where(g =>
					!string.IsNullOrWhiteSpace(g.Name)
					&& g.Name.Trim() != "-"
					&& Length(g.Name) is >= 3 and <= 24
					&& g.Name.Any(char.IsLetter)
					&& g.GenreCount > 0
					&& g.PlatformCount > 0)

				.ToList();

			// 3. Išimami neseniai panaudoti žaidimai.
			// Tikrinamos paskutinės keturios savaitės.

			var cutoff = start.AddDays(-28);

			var recent = c.Query<int>(
				@"SELECT fk_Zaidimasid_Zaidimas
                  FROM SavaitiniaiZaidimai
                  WHERE savaitesPradzia>=@cutoff
                  AND savaitesPradzia<@start",
				new { cutoff, start }, tx)
				.ToHashSet();

			games = games
				.Where(g => !recent.Contains(g.Id))
				.ToList();

			if (games.Count == 0)
			{
				tx.Commit();
				return null;
			}

			// 4. Išrenkamas savaitės sunkumas.
			// Seed sudaromas pagal savaitės pradžios datą.

			var seed =
				start.Year * 10000 +
				start.Month * 100 +
				start.Day;

			var random = new Random(seed);

			// 0 - lengvas
			// 1 - vidutinis
			// 2 - sunkus

			var difficulty = random.Next(3);

			var target = new[] { 6, 12, 19 }[difficulty];

			var maxPopularity =
				Math.Max(1, games.Max(g => g.Popularity));

			// 5. Žaidimams suteikiami svertiniai įverčiai.

			var scored = games.Select(g =>
			{
				var lengthScore = Math.Max(
					0,
					1 - Math.Abs(
						Length(g.Name) - target
					) / 24.0);

				var popularity =
					g.Popularity / (double)maxPopularity;

				var popularityScore =
					difficulty == 0
						? popularity
						: difficulty == 2
							? 1 - popularity
							: 1 - Math.Abs(popularity - 0.5) * 2;

				var hints = Math.Min(
					1,
					(g.GenreCount + g.PlatformCount) / 6.0);

				var weight =
					1 + 100 *
					(
						0.60 * lengthScore +
						0.25 * popularityScore +
						0.15 * hints
					);

				return (Game: g, Weight: weight);

			}).ToList();

			// 6. Žaidimas parenkamas naudojant
			// seeded atsitiktinių skaičių generatorių.

			var totalWeight = scored.Sum(x => x.Weight);

			var draw = random.NextDouble() * totalWeight;

			var chosen = scored[^1].Game;

			foreach (var item in scored)
			{
				draw -= item.Weight;

				if (draw < 0)
				{
					chosen = item.Game;
					break;
				}
			}

			// 7. Parinktas žaidimas išsaugomas DB.

			var hint = "Sunkumas: " +
				new[]
				{
					"lengvas",
					"vidutinis",
					"sunkus"
				}[difficulty];

			c.Execute(
				@"INSERT INTO SavaitiniaiZaidimai
                (
                    savaitesPradzia,
                    savaitesPabaiga,
                    uzuomina,
                    fk_Zaidimasid_Zaidimas
                )
                VALUES
                (
                    @start,
                    @end,
                    @hint,
                    @gameId
                )",
				new
				{
					start,
					end,
					hint,
					gameId = chosen.Id
				}, tx);

			var result = c.QuerySingle<WeeklyGame>(
				select +
				" WHERE id_SavaitinisZaidimas=LAST_INSERT_ID()",
				transaction: tx);

			tx.Commit();

			return result;
		}
		finally
		{
			c.Execute(
				"SELECT RELEASE_LOCK('zaidimudb_weekly_selection')");
		}
	}
}

// Automatinis savaitinio žaidimo atrankos procesas.

public class WeeklyGameScheduler(
	IServiceScopeFactory scopes,
	ILogger<WeeklyGameScheduler> logger)
	: BackgroundService
{
	protected override async Task ExecuteAsync(
		CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				using var scope = scopes.CreateScope();

				scope.ServiceProvider
					.GetRequiredService<WeeklyGameSelection>()
					.Current();
			}
			catch (Exception ex)
			{
				logger.LogError(
					ex,
					"Nepavyko patikrinti savaitinio žaidimo.");
			}

			await Task.Delay(
				TimeSpan.FromSeconds(15),
				stoppingToken);
		}
	}
}
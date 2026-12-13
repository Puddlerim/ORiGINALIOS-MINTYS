-- Vykdyti tik PO MariaDB migracijų, kai sukurtos lentelės.
-- ID sutampa su esamu SampleData.Games prototipu.
INSERT INTO Games (Id, Pavadinimas, Aprasymas, IsleidimoData, Kurejas, Leidejas, AmziausReitingas, VirselioUrl, ZaidejuSkaicius)
VALUES
(1, 'The Witcher 3: Wild Hunt', 'Atviro pasaulio RPG.', '2015-05-19', 'CD Projekt Red', 'CD Projekt', 'PEGI 18', NULL, 0),
(2, 'Elden Ring', 'Veiksmo RPG.', '2022-02-25', 'FromSoftware', 'Bandai Namco', 'PEGI 16', NULL, 0),
(3, 'Counter-Strike 2', 'Daugelio žaidėjų šaudyklė.', '2023-09-27', 'Valve', 'Valve', 'PEGI 18', NULL, 0),
(4, 'League of Legends', 'Komandinis strateginis žaidimas.', '2009-10-27', 'Riot Games', 'Riot Games', 'PEGI 12', NULL, 0)
ON DUPLICATE KEY UPDATE Id = VALUES(Id);

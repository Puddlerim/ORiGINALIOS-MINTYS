-- Tik demonstraciniai katalogo duomenys. Vykdyti vieną kartą tuščioje DB.
START TRANSACTION;
INSERT INTO Leidejai(pavadinimas) VALUES('Valve');
SET @publisher=LAST_INSERT_ID();
INSERT INTO Kurejai(vardas,pavarde) VALUES('Valve','Corporation');
SET @developer=LAST_INSERT_ID();
INSERT INTO Zanrai(pavadinimas) VALUES('Puzzle');
SET @genre=LAST_INSERT_ID();
INSERT INTO Platformos(pavadinimas,gamintojas,isleidimoData) VALUES('PC','IBM','1981-08-12');
SET @platform=LAST_INSERT_ID();
INSERT INTO Zaidimai(pavadinimas,aprasymas,isleidimoData,amziausReitingas,virselioURL,zaidejuSkaicius,fk_Leidejasid_Leidejas) VALUES('Portal 2','Galvosūkių žaidimas','2011-04-19','10+','',1,@publisher);
SET @game=LAST_INSERT_ID();
INSERT INTO Zaidimo_Kurejai VALUES(@game,@developer);
INSERT INTO Zaidimo_Zanrai VALUES(@game,@genre);
INSERT INTO Zaidimo_Platformos VALUES(@game,@platform);
COMMIT;
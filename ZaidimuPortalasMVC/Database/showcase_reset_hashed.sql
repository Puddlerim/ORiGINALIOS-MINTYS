-- MySQL / MariaDB. DĖMESIO: ištrinamos visos 16 projekto lentelių ir jų duomenys.
-- Pasirinkite tinkamą DB prieš importuodami.
-- Demonstraciniai slaptazodziai laikomi atviru tekstu; ne produkcijai.
SET NAMES utf8mb4;

-- Pašalinamos senos lentelės, pradedant priklausomomis lentelėmis.
DROP TABLE IF EXISTS `Skundas`;
DROP TABLE IF EXISTS `SavaitinioZaidimoRezultatai`;
DROP TABLE IF EXISTS `ZaidimoZanrai`;
DROP TABLE IF EXISTS `ZaidimoPlatformos`;
DROP TABLE IF EXISTS `ZaidimoKurejai`;
DROP TABLE IF EXISTS `SavaitiniaiZaidimai`;
DROP TABLE IF EXISTS `Atsiliepimai`;
DROP TABLE IF EXISTS `AsmeninioSarasoIrasai`;
DROP TABLE IF EXISTS `Zaidimai`;
DROP TABLE IF EXISTS `Draugystes`;
DROP TABLE IF EXISTS `DraugoKvietimas`;
DROP TABLE IF EXISTS `Zanrai`;
DROP TABLE IF EXISTS `Platformos`;
DROP TABLE IF EXISTS `Naudotojai`;
DROP TABLE IF EXISTS `Leidejai`;
DROP TABLE IF EXISTS `Kurejai`;

-- Atkuriama struktūra ir demonstraciniai duomenys.
CREATE TABLE Kurejai (vardas varchar(255) NOT NULL,pavarde varchar(255) NOT NULL,gimimoData date NULL,id_Kurejas integer NOT NULL AUTO_INCREMENT PRIMARY KEY) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Leidejai (pavadinimas varchar(255) NOT NULL,ikurimoData date NULL,id_Leidejas integer NOT NULL AUTO_INCREMENT PRIMARY KEY) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Naudotojai (registracijosData date NOT NULL,slapyvardis varchar(255) NOT NULL UNIQUE,vardas varchar(255) NOT NULL,elPastas varchar(255) NOT NULL UNIQUE,slaptazodis varchar(255) NOT NULL,paskutinioPrisijungimoData date NULL,paskyrosAprasymas varchar(255) NULL,paskyrosNuotraukosURL varchar(255) NULL,matomumas boolean NOT NULL,id_Naudotojas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,role varchar(17) NOT NULL,CHECK(role in ('naudotojas','administratorius','redaktorius'))) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Platformos (pavadinimas varchar(255) NOT NULL,gamintojas varchar(255) NOT NULL,isleidimoData date NOT NULL,id_Platforma integer NOT NULL AUTO_INCREMENT PRIMARY KEY) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Zanrai (pavadinimas varchar(255) NOT NULL,aprasymas varchar(255) NULL,id_Zanras integer NOT NULL AUTO_INCREMENT PRIMARY KEY) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE DraugoKvietimas (zinute varchar(255) NOT NULL,issiuntimoData date NOT NULL,atsakymoData date NULL,busena varchar(12) NOT NULL,id_DraugoKvietimas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Naudotojasid_Naudotojas integer NOT NULL,fk_Naudotojasid_Naudotojas1 integer NOT NULL,CHECK(busena in ('issiustas','atmestas','patvirtintas')),CONSTRAINT Gauna FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas),CONSTRAINT Siuncia FOREIGN KEY(fk_Naudotojasid_Naudotojas1) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Draugystes (sukurimoData date NOT NULL,id_Draugyste integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Naudotojasid_Naudotojas integer NOT NULL,fk_Naudotojasid_Naudotojas1 integer NOT NULL,CONSTRAINT AntrasDraugas FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas),CONSTRAINT PirmasDraugas FOREIGN KEY(fk_Naudotojasid_Naudotojas1) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Zaidimai (pavadinimas varchar(255) NOT NULL,aprasymas varchar(255) NULL,isleidimoData date NOT NULL,amziausReitingas varchar(255) NOT NULL,virselioURL varchar(255) NOT NULL,atnaujinimoData date NULL,oficialiSvetaine varchar(255) NULL,zaidejuSkaicius integer NOT NULL,id_Zaidimas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Leidejasid_Leidejas integer NOT NULL,FOREIGN KEY(fk_Leidejasid_Leidejas) REFERENCES Leidejai(id_Leidejas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE AsmeninioSarasoIrasai (pridejimoData date NOT NULL,zaidimoLaikas integer NULL,busena varchar(14) NULL,id_AsmeninioSarasoIrasas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Zaidimasid_Zaidimas integer NOT NULL,fk_Naudotojasid_Naudotojas integer NOT NULL,CHECK(busena in ('zaidziamas','pabaigtas','pertrauka','nebezaidziamas')),CONSTRAINT Itraukiamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas),CONSTRAINT Sukuria FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Atsiliepimai (tekstas varchar(255) NOT NULL,ivertinimas integer NOT NULL,paskelbimoData date NOT NULL,turiSpoileriu boolean NULL,busena varchar(255) NOT NULL,id_Atsiliepimas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Zaidimasid_Zaidimas integer NOT NULL,fk_Naudotojasid_Naudotojas integer NOT NULL,CONSTRAINT Vertinamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas),CONSTRAINT Raso FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE SavaitiniaiZaidimai (savaitesPradzia date NOT NULL,savaitesPabaiga date NOT NULL,uzuomina varchar(255) NULL,id_SavaitinisZaidimas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Zaidimasid_Zaidimas integer NOT NULL,CONSTRAINT Parenkamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE ZaidimoKurejai (fk_Zaidimasid_Zaidimas integer NOT NULL,fk_Kurejasid_Kurejas integer NOT NULL,PRIMARY KEY(fk_Kurejasid_Kurejas,fk_Zaidimasid_Zaidimas),FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas),FOREIGN KEY(fk_Kurejasid_Kurejas) REFERENCES Kurejai(id_Kurejas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE ZaidimoPlatformos (fk_Zaidimasid_Zaidimas integer NOT NULL,fk_Platformaid_Platforma integer NOT NULL,PRIMARY KEY(fk_Zaidimasid_Zaidimas,fk_Platformaid_Platforma),CONSTRAINT Pasiekiamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas),FOREIGN KEY(fk_Platformaid_Platforma) REFERENCES Platformos(id_Platforma)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE ZaidimoZanrai (fk_Zaidimasid_Zaidimas integer NOT NULL,fk_Zanrasid_Zanras integer NOT NULL,PRIMARY KEY(fk_Zaidimasid_Zaidimas,fk_Zanrasid_Zanras),CONSTRAINT FK_Zaidimo_Zanrai_Zaidimai FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai(id_Zaidimas),FOREIGN KEY(fk_Zanrasid_Zanras) REFERENCES Zanrai(id_Zanras)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE SavaitinioZaidimoRezultatai (bandymuSkaicius integer NOT NULL,laimeta boolean DEFAULT false NOT NULL,uzbaigimoData date NULL,id_SavaitinioZaidimoRezultatas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_SavaitinisZaidimasid_SavaitinisZaidimas integer NOT NULL,fk_Naudotojasid_Naudotojas integer NOT NULL,CONSTRAINT FK_Rezultatai_SavaitiniaiZaidimai FOREIGN KEY(fk_SavaitinisZaidimasid_SavaitinisZaidimas) REFERENCES SavaitiniaiZaidimai(id_SavaitinisZaidimas),CONSTRAINT Pasiekia FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Skundas (priezastis varchar(255) NOT NULL,aprasymas varchar(255) NOT NULL,pateikimoData date NOT NULL,sprendimoData date NULL,sprendimoKomentaras varchar(255) NULL,busena varchar(12) NOT NULL,id_Skundas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,fk_Atsiliepimasid_Atsiliepimas integer NOT NULL,fk_Administratoriusid_Naudotojas integer NULL,fk_Naudotojasid_Naudotojas integer NOT NULL,CHECK(busena in ('priimtas','atmestas','patvirtintas')),CONSTRAINT Apskundziamas FOREIGN KEY(fk_Atsiliepimasid_Atsiliepimas) REFERENCES Atsiliepimai(id_Atsiliepimas),CONSTRAINT Pateikia FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas),CONSTRAINT Nagrineja FOREIGN KEY(fk_Administratoriusid_Naudotojas) REFERENCES Naudotojai(id_Naudotojas)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
START TRANSACTION;
INSERT INTO Kurejai VALUES ('Eric','Barone',NULL,1),('Gabe','Newell',NULL,2),('Hidetaka','Miyazaki',NULL,3),('Lucas','Pope',NULL,4),('Toby','Fox',NULL,5),('Greg','Kasavin',NULL,6),('Markus','Persson',NULL,7),('Matt','Thorson',NULL,8);
INSERT INTO Leidejai VALUES ('ConcernedApe',NULL,1),('Valve',NULL,2),('Bandai Namco Entertainment',NULL,3),('3909',NULL,4),('Toby Fox',NULL,5),('Supergiant Games',NULL,6),('Mojang Studios',NULL,7),('Maddy Makes Games',NULL,8);
INSERT INTO Naudotojai VALUES
('2026-09-01','admin','Administratorius','admin@example.test','AQAAAAIAAYagAAAAEB7tzbC8YVEuNjqRlpya2hfPEBJY3sbVgfDH6BhE+FIpqTi2ZBCTJc443H2XeGfmGw==','2026-12-14','Sistemos administratorius.',NULL,1,1,'administratorius'),
('2026-09-02','redaktorius','Gabija','editor@example.test','AQAAAAIAAYagAAAAEP4IdCn4CqjoZVnDxAM9I/MjG42oVNboVe2ddAEF+6UghweFuijyst8DFQCKJAUwvA==','2026-12-14','Žaidimų katalogo redaktorė.',NULL,1,2,'redaktorius'),
('2026-09-03','matas','Matas','matas@example.test','AQAAAAIAAYagAAAAEPdnt1Q/qi6+UWGGlgorD0yPZzLAga4lTgabpnqbGXEFTc+buN1qNWlLsGPSrfht9A==','2026-12-14','Mėgstu RPG ir nuotykius.',NULL,1,3,'naudotojas'),
('2026-09-04','ieva','Ieva','ieva@example.test','AQAAAAIAAYagAAAAENki5jaSsjSkPw9n8/14JbF8/h2H8VTeFE7KqKQrA0qvkjlrR4e56ulBHsgJXtUMJw==','2026-12-13','Jaukūs žaidimai ir galvosūkiai.',NULL,1,4,'naudotojas'),
('2026-09-05','rokas','Rokas','rokas@example.test','AQAAAAIAAYagAAAAEFbyyPkgIs1D9Hv+ciw631Qn12JX3XU9nVRtNtbXFQa0herMa7K9hC2GO8FV5C39sQ==','2026-12-12','Veiksmo žaidimų gerbėjas.',NULL,1,5,'naudotojas'),
('2026-09-06','ugne','Ugnė','ugne@example.test','AQAAAAIAAYagAAAAEMvxvkHKERcTsX6akQzEXO9NjUqxwct2q56vp4MjHCCi41VOt+12PmDMlLtKB4Zjww==',NULL,NULL,NULL,0,6,'naudotojas');
INSERT INTO Platformos VALUES ('Windows','Microsoft','1985-11-20',1),('PlayStation 4','Sony','2013-11-15',2),('Nintendo Switch','Nintendo','2017-03-03',3),('Xbox One','Microsoft','2013-11-22',4),('PlayStation 5','Sony','2020-11-12',5);
INSERT INTO Zanrai VALUES ('RPG','Vaidmenų žaidimai',1),('Veiksmo','Greita kova ir iššūkiai',2),('Simuliacija','Virtualaus gyvenimo modeliavimas',3),('Galvosūkiai','Loginės užduotys',4),('Nuotykių','Tyrinėjimas ir istorija',5),('Platformeriai','Šuoliai ir kliūtys',6),('Roguelike','Pakartotiniai bandymai',7),('Sandbox','Atviras kūrybinis pasaulis',8);
INSERT INTO Zaidimai VALUES
('Stardew Valley','Ūkininkavimas, draugystė ir gyvenimas kaime.','2016-02-26','PEGI 12','https://cdn.akamai.steamstatic.com/steam/apps/413150/header.jpg',NULL,'https://store.steampowered.com/app/413150/',4,1,1),
('Portal 2','Loginiai galvosūkiai ir portalai.','2011-04-19','PEGI 12','https://cdn.akamai.steamstatic.com/steam/apps/620/header.jpg',NULL,'https://store.steampowered.com/app/620/',2,2,2),
('Elden Ring','Atviro pasaulio vaidmenų žaidimas.','2022-02-25','PEGI 16','https://cdn.akamai.steamstatic.com/steam/apps/1245620/header.jpg',NULL,'https://store.steampowered.com/app/1245620/',4,3,3),
('Papers, Please','Pasienio kontrolės inspektoriaus istorija.','2013-08-08','PEGI 16','https://cdn.akamai.steamstatic.com/steam/apps/239030/header.jpg',NULL,'https://store.steampowered.com/app/239030/',1,4,4),
('Undertale','Neįprastas vaidmenų žaidimas su pasirinkimais.','2015-09-15','PEGI 12','https://cdn.akamai.steamstatic.com/steam/apps/391540/header.jpg',NULL,'https://store.steampowered.com/app/391540/',1,5,5),
('Hades','Kova ištrūkti iš požemio pasaulio.','2020-09-17','PEGI 12','https://cdn.akamai.steamstatic.com/steam/apps/1145360/header.jpg',NULL,'https://store.steampowered.com/app/1145360/',1,6,6),
('Minecraft','Statyk ir tyrinėk pasaulį iš blokų.','2011-11-18','PEGI 7','https://www.minecraft.net/favicon.ico',NULL,'https://www.minecraft.net/',8,7,7),
('Celeste','Kelionė į kalno viršūnę.','2018-01-25','PEGI 7','https://cdn.akamai.steamstatic.com/steam/apps/504230/header.jpg',NULL,'https://store.steampowered.com/app/504230/',1,8,8);
INSERT INTO ZaidimoKurejai VALUES
(1,1),
(2,2),
(3,3),
(4,4),
(5,5),
(6,6),
(7,7),
(8,8);
INSERT INTO ZaidimoZanrai VALUES
(1,1),
(1,3),
(1,5),
(2,4),
(2,5),
(3,1),
(3,2),
(3,5),
(4,3),
(4,4),
(5,1),
(5,5),
(6,2),
(6,7),
(7,3),
(7,5),
(7,8),
(8,5),
(8,6);
INSERT INTO ZaidimoPlatformos VALUES
(1,1),
(1,2),
(1,3),
(1,4),
(2,1),
(2,3),
(3,1),
(3,2),
(3,4),
(3,5),
(4,1),
(5,1),
(5,2),
(5,3),
(5,4),
(6,1),
(6,2),
(6,3),
(6,4),
(6,5),
(7,1),
(7,2),
(7,3),
(7,4),
(7,5),
(8,1),
(8,2),
(8,3),
(8,4);
INSERT INTO DraugoKvietimas VALUES
('Pažaiskime kartu!','2026-11-01','2026-11-02','patvirtintas',1,4,3),
('Labas!','2026-11-03','2026-11-04','patvirtintas',2,5,3),
('Gal susidraugaujame?','2026-12-12',NULL,'issiustas',3,6,4),
('Sveiki!','2026-11-05','2026-11-06','atmestas',4,4,5);
INSERT INTO Draugystes VALUES
('2026-11-02',1,4,3),
('2026-11-04',2,5,3);
INSERT INTO AsmeninioSarasoIrasai VALUES
('2026-11-10',120,'pabaigtas',1,3,3),
('2026-11-10',45,'zaidziamas',2,6,3),
('2026-11-10',3,'pertrauka',3,2,3),
('2026-11-10',2,'nebezaidziamas',4,4,3),
('2026-11-10',80,'zaidziamas',5,1,4),
('2026-11-10',12,'pabaigtas',6,8,4),
('2026-11-10',25,'pabaigtas',7,5,4),
('2026-11-10',100,'zaidziamas',8,7,5),
('2026-11-10',30,'pabaigtas',9,6,5),
('2026-11-10',NULL,NULL,10,2,6);
INSERT INTO Atsiliepimai VALUES
('Puiki atmosfera ir daug veiklos.',5,'2026-12-01',0,'patvirtintas',1,1,4),
('Išradingi galvosūkiai.',5,'2026-12-01',0,'patvirtintas',2,2,3),
('Sudėtinga, bet verta laiko.',5,'2026-12-01',0,'patvirtintas',3,3,3),
('Įdomi istorija, bet lėtas tempas.',4,'2026-12-01',0,'patvirtintas',4,4,5),
('Pabaiga nustebino: pasirinkimai keičia istoriją.',5,'2026-12-01',1,'patvirtintas',5,5,4),
('Puiki kovos sistema.',4,'2026-12-01',0,'patvirtintas',6,6,5),
('Ateikite į mano reklamos kanalą.',1,'2026-12-01',0,'patvirtintas',7,7,6),
('Visi kiti žaidėjai nieko nesupranta.',2,'2026-12-01',0,'atmestas',8,3,5),
('Labai smagus platformeris.',5,'2026-12-01',0,'laukiantis',9,8,4);
INSERT INTO SavaitiniaiZaidimai VALUES
('2026-11-30','2026-12-06','Portalai padeda išspręsti galvosūkius.',1,2),
('2026-12-07','2026-12-13','Pabėgimas iš požemio.',2,6),
('2026-12-14','2026-12-20','Paveldėtas ūkis ir mažas miestelis.',3,1);
INSERT INTO SavaitinioZaidimoRezultatai VALUES
(2,1,'2026-12-01',1,1,3),
(4,1,'2026-12-03',2,1,4),
(6,0,'2026-12-05',3,1,5),
(1,1,'2026-12-08',4,2,3),
(3,1,'2026-12-09',5,2,5),
(2,0,NULL,6,3,4),
(1,1,'2026-12-14',7,3,3);
INSERT INTO Skundas VALUES
('Reklama','Atsiliepime reklamuojamas kanalas.','2026-12-02',NULL,NULL,'priimtas',1,7,NULL,4),
('Įžeidimai','Nepagarbus komentaras apie žaidėjus.','2026-12-02','2026-12-03','Skundas pagrįstas.','patvirtintas',2,8,1,3),
('Spoileriai','Manau, kad atskleidžiama istorija.','2026-12-02','2026-12-03','Spoileris jau pažymėtas.','atmestas',3,5,1,5);
COMMIT;

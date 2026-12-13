-- Tik naujai tuščiai DB. Esamos DB keisti nereikia.
CREATE TABLE IF NOT EXISTS Kurejai
(
    vardas varchar (255) NOT NULL,
    pavarde varchar (255) NOT NULL,
    gimimoData date NULL,
    id_Kurejas integer NOT NULL AUTO_INCREMENT,
    PRIMARY KEY(id_Kurejas)
);

CREATE TABLE IF NOT EXISTS Leidejai
(
    pavadinimas varchar (255) NOT NULL,
    ikurimoData date NULL,
    id_Leidejas integer NOT NULL AUTO_INCREMENT,
    PRIMARY KEY(id_Leidejas)
);

CREATE TABLE IF NOT EXISTS Naudotojai
(
    registracijosData date NOT NULL,
    slapyvardis varchar (255) NOT NULL UNIQUE,
    vardas varchar (255) NOT NULL,
    elPastas varchar (255) NOT NULL UNIQUE,
    slaptazodis varchar (255) NOT NULL,
    paskutinioPrisijungimoData date NULL,
    paskyrosAprasymas varchar (255) NULL,
    paskyrosNuotraukosURL varchar (255) NULL,
    matomumas boolean NOT NULL,
    id_Naudotojas integer NOT NULL AUTO_INCREMENT,
    role varchar (17) NOT NULL,
    PRIMARY KEY(id_Naudotojas),
    CHECK(role in ('naudotojas', 'administratorius', 'redaktorius'))
);

CREATE TABLE IF NOT EXISTS Platformos
(
    pavadinimas varchar (255) NOT NULL,
    gamintojas varchar (255) NOT NULL,
    isleidimoData date NOT NULL,
    id_Platforma integer NOT NULL AUTO_INCREMENT,
    PRIMARY KEY(id_Platforma)
);

CREATE TABLE IF NOT EXISTS Zanrai
(
    pavadinimas varchar (255) NOT NULL,
    aprasymas varchar (255) NULL,
    id_Zanras integer NOT NULL AUTO_INCREMENT,
    PRIMARY KEY(id_Zanras)
);

CREATE TABLE IF NOT EXISTS DraugoKvietimas
(
    zinute varchar (255) NOT NULL,
    issiuntimoData date NOT NULL,
    atsakymoData date NULL,
    busena varchar (12) NOT NULL,
    id_DraugoKvietimas integer NOT NULL AUTO_INCREMENT,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    fk_Naudotojasid_Naudotojas1 integer NOT NULL,
    CHECK(busena in ('issiustas', 'atmestas', 'patvirtintas')),
    PRIMARY KEY(id_DraugoKvietimas),
    CONSTRAINT Gauna FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas),
    CONSTRAINT Siuncia FOREIGN KEY(fk_Naudotojasid_Naudotojas1) REFERENCES Naudotojai (id_Naudotojas)
);

CREATE TABLE IF NOT EXISTS Draugystes
(
    sukurimoData date NOT NULL,
    id_Draugyste integer NOT NULL AUTO_INCREMENT,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    fk_Naudotojasid_Naudotojas1 integer NOT NULL,
    PRIMARY KEY(id_Draugyste),
    CONSTRAINT AntrasDraugas FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas),
    CONSTRAINT PirmasDraugas FOREIGN KEY(fk_Naudotojasid_Naudotojas1) REFERENCES Naudotojai (id_Naudotojas)
);

CREATE TABLE IF NOT EXISTS Zaidimai
(
    pavadinimas varchar (255) NOT NULL,
    aprasymas varchar (255) NULL,
    isleidimoData date NOT NULL,
    amziausReitingas varchar (255) NOT NULL,
    virselioURL varchar (255) NOT NULL,
    atnaujinimoData date NULL,
    oficialiSvetaine varchar (255) NULL,
    zaidejuSkaicius integer NOT NULL,
    id_Zaidimas integer NOT NULL AUTO_INCREMENT,
    fk_Leidejasid_Leidejas integer NOT NULL,
    PRIMARY KEY(id_Zaidimas),
    FOREIGN KEY(fk_Leidejasid_Leidejas) REFERENCES Leidejai (id_Leidejas)
);

CREATE TABLE IF NOT EXISTS AsmeninioSarasoIrasai
(
    pridejimoData date NOT NULL,
    zaidimoLaikas integer NULL,
    busena varchar (14) NULL,
    id_AsmeninioSarasoIrasas integer NOT NULL AUTO_INCREMENT,
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    CHECK(busena in ('zaidziamas', 'pabaigtas', 'pertrauka', 'nebezaidziamas')),
    PRIMARY KEY(id_AsmeninioSarasoIrasas),
    CONSTRAINT Itraukiamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai (id_Zaidimas),
    CONSTRAINT Sukuria FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas)
);

CREATE TABLE IF NOT EXISTS Atsiliepimai
(
    tekstas varchar (255) NOT NULL,
    ivertinimas integer NOT NULL,
    paskelbimoData date NOT NULL,
    turiSpoileriu boolean NULL,
    busena varchar (255) NOT NULL,
    id_Atsiliepimas integer NOT NULL AUTO_INCREMENT,
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    PRIMARY KEY(id_Atsiliepimas),
    CONSTRAINT Vertinamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai (id_Zaidimas),
    CONSTRAINT Raso FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas)
);

CREATE TABLE IF NOT EXISTS SavaitiniaiZaidimai
(
    savaitesPradzia date NOT NULL,
    savaitesPabaiga date NOT NULL,
    uzuomina varchar (255) NULL,
    id_SavaitinisZaidimas integer NOT NULL AUTO_INCREMENT,
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    PRIMARY KEY(id_SavaitinisZaidimas),
    CONSTRAINT Parenkamas FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai (id_Zaidimas)
);

CREATE TABLE IF NOT EXISTS ZaidimoKurejai
(
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    fk_Kurejasid_Kurejas integer NOT NULL,
    PRIMARY KEY(fk_Kurejasid_Kurejas, fk_Zaidimasid_Zaidimas),
    FOREIGN KEY(fk_Zaidimasid_Zaidimas) REFERENCES Zaidimai (id_Zaidimas),
    FOREIGN KEY(fk_Kurejasid_Kurejas) REFERENCES Kurejai (id_Kurejas)
);

CREATE TABLE IF NOT EXISTS ZaidimoPlatformos
(
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    fk_Platformaid_Platforma integer NOT NULL,
    PRIMARY KEY(fk_Zaidimasid_Zaidimas, fk_Platformaid_Platforma),
    CONSTRAINT Pasiekiamas FOREIGN KEY(fk_Zaidimasid_Zaidimas)
        REFERENCES Zaidimai (id_Zaidimas),
    FOREIGN KEY(fk_Platformaid_Platforma)
        REFERENCES Platformos (id_Platforma)
);

CREATE TABLE IF NOT EXISTS ZaidimoZanrai
(
    fk_Zaidimasid_Zaidimas integer NOT NULL,
    fk_Zanrasid_Zanras integer NOT NULL,
    PRIMARY KEY(fk_Zaidimasid_Zaidimas, fk_Zanrasid_Zanras),
    CONSTRAINT FK_Zaidimo_Zanrai_Zaidimai
        FOREIGN KEY(fk_Zaidimasid_Zaidimas)
        REFERENCES Zaidimai (id_Zaidimas),
    FOREIGN KEY(fk_Zanrasid_Zanras)
        REFERENCES Zanrai (id_Zanras)
);

CREATE TABLE IF NOT EXISTS SavaitinioZaidimoRezultatai
(
    bandymuSkaicius integer NOT NULL,
    laimeta boolean DEFAULT false NOT NULL,
    uzbaigimoData date NULL,
    id_SavaitinioZaidimoRezultatas integer NOT NULL AUTO_INCREMENT PRIMARY KEY,
    fk_SavaitinisZaidimasid_SavaitinisZaidimas integer NOT NULL,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    CONSTRAINT FK_Rezultatai_SavaitiniaiZaidimai
        FOREIGN KEY(fk_SavaitinisZaidimasid_SavaitinisZaidimas)
        REFERENCES SavaitiniaiZaidimai (id_SavaitinisZaidimas),
    CONSTRAINT Pasiekia FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas)
);

CREATE TABLE IF NOT EXISTS Skundas
(
    priezastis varchar (255) NOT NULL,
    aprasymas varchar (255) NOT NULL,
    pateikimoData date NOT NULL,
    sprendimoData date NULL,
    sprendimoKomentaras varchar (255) NULL,
    busena varchar (12) NOT NULL,
    id_Skundas integer NOT NULL AUTO_INCREMENT,
    fk_Atsiliepimasid_Atsiliepimas integer NOT NULL,
    fk_Administratoriusid_Naudotojas integer NULL,
    fk_Naudotojasid_Naudotojas integer NOT NULL,
    CHECK(busena in ('priimtas', 'atmestas', 'patvirtintas')),
    PRIMARY KEY(id_Skundas),
    CONSTRAINT Apskundziamas FOREIGN KEY(fk_Atsiliepimasid_Atsiliepimas) REFERENCES Atsiliepimai (id_Atsiliepimas),
    CONSTRAINT Pateikia FOREIGN KEY(fk_Naudotojasid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas),
    CONSTRAINT Nagrineja FOREIGN KEY(fk_Administratoriusid_Naudotojas) REFERENCES Naudotojai (id_Naudotojas)
);
using Dapper;
using MySqlConnector;
using ZaidimuPortalasMVC.Models;
namespace ZaidimuPortalasMVC.Data;
public class PortalDb(IConfiguration config)
{
    public MySqlConnection Open() { var c = new MySqlConnection(config.GetConnectionString("DefaultConnection")); c.Open(); return c; }
    public List<T> Query<T>(string sql, object? args = null) { using var c=Open(); return c.Query<T>(sql,args).ToList(); }
    public T? One<T>(string sql, object? args = null) { using var c=Open(); return c.QueryFirstOrDefault<T>(sql,args); }
    public int Execute(string sql, object? args = null) { using var c=Open(); return c.Execute(sql,args); }
    public List<Game> Games() {
        using var c=Open();
        var games=c.Query<Game>("SELECT z.id_Zaidimas Id,z.pavadinimas,z.aprasymas,z.isleidimoData,z.amziausReitingas,z.virselioURL,z.atnaujinimoData,z.oficialiSvetaine,z.zaidejuSkaicius,z.fk_Leidejasid_Leidejas PublisherId,l.pavadinimas Leidejas FROM Zaidimai z JOIN Leidejai l ON l.id_Leidejas=z.fk_Leidejasid_Leidejas").ToList();
        var genres=c.Query<(int GameId,string Name)>("SELECT j.fk_Zaidimasid_Zaidimas,n.pavadinimas FROM Zanrai n JOIN ZaidimoZanrai j ON j.fk_Zanrasid_Zanras=n.id_Zanras").ToLookup(x=>x.GameId,x=>x.Name);
        var platforms=c.Query<(int GameId,string Name)>("SELECT j.fk_Zaidimasid_Zaidimas,n.pavadinimas FROM Platformos n JOIN ZaidimoPlatformos j ON j.fk_Platformaid_Platforma=n.id_Platforma").ToLookup(x=>x.GameId,x=>x.Name);
        var developers=c.Query<(int GameId,string Name)>("SELECT j.fk_Zaidimasid_Zaidimas,TRIM(CONCAT(n.vardas,' ',n.pavarde)) FROM Kurejai n JOIN ZaidimoKurejai j ON j.fk_Kurejasid_Kurejas=n.id_Kurejas").ToLookup(x=>x.GameId,x=>x.Name);
        foreach(var g in games){g.Zanrai=genres[g.Id].ToList();g.Platformos=platforms[g.Id].ToList();g.KurejuPavadinimai=developers[g.Id].ToList();g.Kurejas=string.Join(", ",g.KurejuPavadinimai);}return games;
    }
    public const string ReviewSql="SELECT a.id_Atsiliepimas Id,a.fk_Zaidimasid_Zaidimas GameId,a.fk_Naudotojasid_Naudotojas UserId,a.tekstas Text,a.ivertinimas Rating,a.paskelbimoData CreatedAt,COALESCE(a.turiSpoileriu,0) HasSpoilers,a.busena Status,u.slapyvardis Username,z.pavadinimas GameName FROM Atsiliepimai a JOIN Naudotojai u ON u.id_Naudotojas=a.fk_Naudotojasid_Naudotojas JOIN Zaidimai z ON z.id_Zaidimas=a.fk_Zaidimasid_Zaidimas";
    public const string UserSql="SELECT id_Naudotojas Id,slapyvardis UserName,vardas FirstName,elPastas Email,slaptazodis PasswordHash,registracijosData RegisteredAt,paskutinioPrisijungimoData LastLoginAt,paskyrosAprasymas Description,paskyrosNuotraukosURL AvatarUrl,matomumas IsPublic,role Role FROM Naudotojai";
    public const string EntrySql="SELECT id_AsmeninioSarasoIrasas Id,fk_Naudotojasid_Naudotojas UserId,fk_Zaidimasid_Zaidimas GameId,pridejimoData AddedAt,COALESCE(zaidimoLaikas,0) PlayTime,busena StatusText FROM AsmeninioSarasoIrasai";
    public List<PersonalGameEntry> Entries(int uid)=>Query<PersonalGameEntry>(EntrySql+" WHERE fk_Naudotojasid_Naudotojas=@uid",new{uid});
}

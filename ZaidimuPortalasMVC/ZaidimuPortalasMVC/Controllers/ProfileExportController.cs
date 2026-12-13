using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class ProfileExportController:Controller {public IActionResult Index()=>StatusCode(501,"PDF eksportas dar neįgyvendintas.");}
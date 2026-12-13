using System.Security.Claims;
namespace ZaidimuPortalasMVC.Data;
public static class CurrentAccount { public static int AccountId(this ClaimsPrincipal user)=>int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0; }

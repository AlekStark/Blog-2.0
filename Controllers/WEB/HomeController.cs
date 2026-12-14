using Blog.Models;
using Blog.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Blog.Controllers.WEB;

//[Route("[controller]/[action]")]
public class HomeController : Controller
{
    private readonly IArticleFeedRepository _feedRepo;

    public HomeController(IArticleFeedRepository feedRepo)
    {
        _feedRepo = feedRepo;
    }

    //[AllowAnonymous]
    [HttpGet]
/*    [HttpGet("")]
    [HttpGet("/")]
    [HttpGet("Index")]*/
    public async Task<IActionResult> Index()
    {
        var articles = await _feedRepo.GetAllArticlesAsync();
        return View(articles);
        //return View(articles ?? new List<Article>());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // GET: /Home/About - О проекте
    [HttpGet]
    public IActionResult About()
    {
        ViewData["Title"] = "О проекте";
        return View();
    }

    // GET: /Home/Contacts - Контакты
    [HttpGet]
    public IActionResult Contacts()
    {
        ViewData["Title"] = "Контакты";
        return View();
    }

}
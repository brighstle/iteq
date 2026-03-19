using Microsoft.AspNetCore.Mvc;
using ITEQ.Shared;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CompanyInfoController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            var info = new
            {
                CompanyInfo.Name,
                CompanyInfo.BusinessPark,
                CompanyInfo.Address,
                CompanyInfo.Phone1,
                CompanyInfo.Phone2,
                CompanyInfo.Email,
                CompanyInfo.Website,
                CompanyInfo.Mission,
                LogoUrl = Url.Content($"~/assets/logo.png"),
                CompanyInfo.BrandColor
            };
            return Ok(info);
        }
    }
}

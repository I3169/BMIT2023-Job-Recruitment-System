using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System;

public static class Extensions
{
    public static bool IsAjax(this HttpRequest request)
    {
        return request.Headers.XRequestedWith == "XMLHttpRequest";
    }
}

using CRbooru.Services;
using Microsoft.AspNetCore.Mvc;

namespace CRbooru.Extensions;

public static class ControllerExtensions
{
    public static void SetResultMessage(this Controller controller, ServiceResult result)
    {
        if (result.Message == null) {
            return;
        }

        if (result.Success) {
            controller.TempData["Information"] = result.Message;
            return;
        }

        controller.TempData["Error"] = result.Message;
    }
}
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Uploads.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maskhur.Api.Modules.Uploads.Controllers;

public class UploadsController : BaseApiController
{
    private readonly ImageStorage _storage;
    private readonly CurrentUser _user;
    private readonly IHttpContextAccessor _http;

    public UploadsController(ImageStorage storage, CurrentUser user, IHttpContextAccessor http)
    {
        _storage = storage; _user = user; _http = http;
    }

    public class UploadResultDto
    {
        public string Url { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
    }

    /// <summary>POST /api/v1/admin/uploads/image (multipart form field "file"). Staff who can manage offers, banners or businesses.</summary>
    [HttpPost("admin/uploads/image")]
    [Authorize(Policy = Policies.Staff)]
    [RequestSizeLimit(ImageStorage.MaxBytes + 512 * 1024)]
    public async Task<ActionResult<ApiResponse<UploadResultDto>>> UploadImage(IFormFile? file, CancellationToken ct)
    {
        if (!(_user.HasPermission(Permissions.OffersCreate) || _user.HasPermission(Permissions.OffersUpdate) ||
              _user.HasPermission(Permissions.BannersManage) || _user.HasPermission(Permissions.BusinessesCreate) ||
              _user.HasPermission(Permissions.BusinessesUpdate)))
            throw new ForbiddenException();
        var path = await _storage.SaveAsync(file, ct);
        return CreatedResult(new UploadResultDto { Path = path, Url = PublicUrl.Absolute(_http, path)! });
    }
}

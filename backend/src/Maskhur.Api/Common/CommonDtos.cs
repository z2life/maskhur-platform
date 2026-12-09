using System.ComponentModel.DataAnnotations;

namespace Maskhur.Api.Common;

public class SetStatusDto
{
    public bool IsActive { get; set; }
}

public class FileResultDto
{
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}

